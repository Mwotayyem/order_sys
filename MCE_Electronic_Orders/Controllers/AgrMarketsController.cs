using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models.BossScreens;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "boss_screens,admin")]
    public class AgrMarketsController : Controller
    {
        private readonly string _conn;
        public AgrMarketsController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public class MarketItemsRequest
        {
            public string AgrNo { get; set; }
            public int Year { get; set; }
            public int MarketId { get; set; }
        }

        public async Task<IActionResult> Index()
        {
            var vm = new AgrMarketsViewModel();
            vm.Agreements = await LoadAgreementsAsync();
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrMarketsViewModel vm)
        {
            vm.Agreements = await LoadAgreementsAsync();
            if(string.IsNullOrEmpty(vm.FilterAgrNo)) return View(vm);

            try
            {
                vm.MarketRows = await GetMarketsAsync(vm.FilterAgrNo, vm.FilterYear);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> GetMarketItems([FromBody] MarketItemsRequest req)
        {
            try
            {
                if (req == null || string.IsNullOrWhiteSpace(req.AgrNo) || req.MarketId <= 0)
                    return Json(new { success = false, message = "طلب المواد غير صالح" });

                var rows = await GetItemsForMarketAsync(req.AgrNo, req.Year, req.MarketId);
                return Json(new { success = true, rows });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        private async Task<List<AgrMarketRow>> GetMarketsAsync(string agrNo, int year)
        {
            var list = new List<AgrMarketRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_MARKETS_SCREEN2", con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_item_no", OracleDbType.Int32).Value = DBNull.Value;
            cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrMarketRow
                {
                    MarketId = I(rdr, "MARKET_ID"),
                    MarketDesc = S(rdr, "MARKET_NAME"),
                    TotQty = D(rdr, "TOT_QTY"),
                    TotSales = D(rdr, "TOT_PRICE"),
                    TotDiscount = D(rdr, "TOT_DISCOUNT")
                });
            return list;
        }

        private async Task<List<AgrItemRow>> GetItemsForMarketAsync(string agrNo, int year, int marketId)
        {
            var list = new List<AgrItemRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_ITEMS_SCREEN2", con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
            cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrItemRow
                {
                    ItemNo = S(rdr, "ITEM_CODE"),
                    ItemDesc = S(rdr, "ITEM_DESC"),
                    TotQty = D(rdr, "TOT_QTY"),
                    TotPrice = D(rdr, "TOT_PRICE"),
                    TotDiscount = D(rdr, "TOT_DISCOUNT")
                });
            return list;
        }

        private async Task<List<SelectListItem>> LoadAgreementsAsync()
        {
            var list = new List<SelectListItem>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.SP_GET_AGREEMENTS_LOOKUP", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync()) list.Add(new SelectListItem(rdr.GetValue(0)?.ToString() + " - " + rdr.GetValue(1)?.ToString(), rdr.GetValue(0)?.ToString()));
            return list;
        }

        private string  S(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?"":r.GetValue(o)?.ToString();}catch{return "";} }
        private decimal D(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToDecimal(r.GetValue(o));}catch{return 0;} }
        private int I(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToInt32(r.GetValue(o));}catch{return 0;} }
    }
}
