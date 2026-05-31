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
    public class ItemMarketSummaryAnalysisController : Controller
    {
        private readonly string _conn;
        public ItemMarketSummaryAnalysisController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new ItemMarketSummaryAnalysisViewModel();
            await PopulateAsync(vm);
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ItemMarketSummaryAnalysisViewModel vm)
        {
            await PopulateAsync(vm);
            if (string.IsNullOrEmpty(vm.FilterAgrNo)) return View(vm);

            try
            {
                vm.Totals   = await GetTotalsAsync(vm);
                vm.TierRows = await GetSummaryAsync(vm);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> GetTierData(string agrNo, int year, int? marketId, int? catId, int finalTier)
        {
            try
            {
                var rows = await GetDetailsAsync(agrNo, year, marketId, catId, finalTier);
                return Json(new { success = true, rows });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        private async Task<ItemMarketSummaryAnalysisTotals> GetTotalsAsync(ItemMarketSummaryAnalysisViewModel vm)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_ANALYSIS_TOTALS", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_market_id",OracleDbType.Int32).Value    = vm.FilterMarketId.HasValue ? (object)vm.FilterMarketId.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_year",  OracleDbType.Int32).Value    = vm.FilterYear;
            cmd.Parameters.Add("p_agr_no",   OracleDbType.Varchar2).Value = string.IsNullOrEmpty(vm.FilterAgrNo) ? DBNull.Value : (object)vm.FilterAgrNo;

            // OUT parameters
            cmd.Parameters.Add("p_food_cnt", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_food_sales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_non_food_cnt", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_non_food_sales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_invest_cnt", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_invest_sales", OracleDbType.Decimal).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_tot_cnt", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_tot_sales", OracleDbType.Decimal).Direction = ParameterDirection.Output;

            cmd.Parameters.Add("p_food_cnt_percent", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_non_food_cnt_percent", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_invest_cnt_percent", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_food_sales_percent", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_non_food_sales_percent", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_invest_sales_percent", OracleDbType.Varchar2, 100).Direction = ParameterDirection.Output;

            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            await cmd.ExecuteNonQueryAsync();

            int GetInt(string pName) => cmd.Parameters[pName].Value == DBNull.Value ? 0 : Convert.ToInt32(cmd.Parameters[pName].Value.ToString());
            decimal GetDec(string pName) => cmd.Parameters[pName].Value == DBNull.Value ? 0m : Convert.ToDecimal(cmd.Parameters[pName].Value.ToString());
            string GetStr(string pName) => cmd.Parameters[pName].Value == DBNull.Value ? "" : cmd.Parameters[pName].Value.ToString();

            return new ItemMarketSummaryAnalysisTotals
            {
                FoodCnt      = GetInt("p_food_cnt"),
                FoodSales    = GetDec("p_food_sales"),
                NonFoodCnt   = GetInt("p_non_food_cnt"),
                NonFoodSales = GetDec("p_non_food_sales"),
                InvestCnt    = GetInt("p_invest_cnt"),
                InvestSales  = GetDec("p_invest_sales"),
                TotCnt       = GetInt("p_tot_cnt"),
                TotSales     = GetDec("p_tot_sales"),
                
                FoodCntPercent      = GetStr("p_food_cnt_percent"),
                NonFoodCntPercent   = GetStr("p_non_food_cnt_percent"),
                InvestCntPercent    = GetStr("p_invest_cnt_percent"),
                FoodSalesPercent    = GetStr("p_food_sales_percent"),
                NonFoodSalesPercent = GetStr("p_non_food_sales_percent"),
                InvestSalesPercent  = GetStr("p_invest_sales_percent")
            };
        }

        private async Task<List<ItemMarketSummaryAnalysisTierRow>> GetSummaryAsync(ItemMarketSummaryAnalysisViewModel vm)
        {
            var list = new List<ItemMarketSummaryAnalysisTierRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_ANALYSIS_SUMMARY", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_market_id",OracleDbType.Int32).Value    = vm.FilterMarketId.HasValue ? (object)vm.FilterMarketId.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_year",  OracleDbType.Int32).Value    = vm.FilterYear;
            cmd.Parameters.Add("p_item_cat", OracleDbType.Int32).Value    = vm.FilterCategoryType.HasValue ? (object)vm.FilterCategoryType.Value : DBNull.Value;
            cmd.Parameters.Add("p_agr_no",   OracleDbType.Varchar2).Value = string.IsNullOrEmpty(vm.FilterAgrNo) ? DBNull.Value : (object)vm.FilterAgrNo;

            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new ItemMarketSummaryAnalysisTierRow
                {
                    FinalTier    = I(rdr,"FINAL_TIER"),
                    ItemsCount   = I(rdr,"ITEMS_COUNT"),
                    ItemsPercent = S(rdr,"ITEMS_PERCENT"),
                    TotSales     = D(rdr,"TOT_SALES"),
                    SalesPercent = S(rdr,"SALES_PERCENT")
                });
            return list;
        }

        private async Task<List<ItemMarketSummaryAnalysisDetailRow>> GetDetailsAsync(string agrNo, int year, int? marketId, int? catId, int finalTier)
        {
            var list = new List<ItemMarketSummaryAnalysisDetailRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_ANALYSIS_DETAILS", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_market_id",OracleDbType.Int32).Value    = marketId.HasValue ? (object)marketId.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_year",  OracleDbType.Int32).Value    = year;
            cmd.Parameters.Add("p_item_cat", OracleDbType.Int32).Value    = catId.HasValue ? (object)catId.Value : DBNull.Value;
            cmd.Parameters.Add("p_agr_no",   OracleDbType.Varchar2).Value = string.IsNullOrEmpty(agrNo) ? DBNull.Value : (object)agrNo;

            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                var rowFinalTier = I(rdr, "FINAL_TIER");
                if (rowFinalTier == finalTier)
                {
                    list.Add(new ItemMarketSummaryAnalysisDetailRow
                    {
                        FinalTier = rowFinalTier,
                        ItemNo    = S(rdr,"ITEMNO"),
                        ItemDesc  = S(rdr,"ITEM_DESC"),
                        MarketId  = I(rdr,"MARKET_ID"),
                        DateFrom  = DT(rdr,"DATE_FROM"),
                        DateTo    = DT(rdr,"DATE_TO"),
                        DaysCount = I(rdr,"DAYS_COUNT"),
                        TotQty    = D(rdr,"TOT_QTY"),
                        QtyDay    = D(rdr,"QTY_DAY"),
                        TotPrice  = D(rdr,"TOT_PRICE"),
                        JdDay     = D(rdr,"JD_DAY")
                    });
                }
            }
            return list;
        }

        private async Task PopulateAsync(ItemMarketSummaryAnalysisViewModel vm)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            
            // Agreements
            using var cmdA = new OracleCommand("COMMDIV.SP_GET_AGREEMENTS_LOOKUP", con) { CommandType = CommandType.StoredProcedure };
            cmdA.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdrA = await cmdA.ExecuteReaderAsync();
            while (await rdrA.ReadAsync()) vm.Agreements.Add(new SelectListItem(rdrA.GetValue(0)?.ToString() + " - " + rdrA.GetValue(1)?.ToString(), rdrA.GetValue(0)?.ToString()));
            
            // Markets
            using var cmdM = new OracleCommand("COMMDIV.GET_ALL_MARKETS", con) { CommandType = CommandType.StoredProcedure };
            cmdM.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdrM = await cmdM.ExecuteReaderAsync();
            while (await rdrM.ReadAsync())
            {
                var id = rdrM.GetValue(0)?.ToString();
                var name = rdrM.GetValue(1)?.ToString();
                var text = !string.IsNullOrEmpty(id) ? $"{id} - {name}" : name;
                vm.Markets.Add(new SelectListItem(text, id));
            }

            // Categories
            vm.Categories.Add(new SelectListItem("مأكولات", "1"));
            vm.Categories.Add(new SelectListItem("غير مأكولات", "2"));
        }

        private string    S(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?"":r.GetValue(o)?.ToString();}catch{return "";} }
        private decimal   D(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToDecimal(r.GetValue(o));}catch{return 0;} }
        private int       I(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?0:Convert.ToInt32(r.GetValue(o));}catch{return 0;} }
        private DateTime? DT(DbDataReader r, string c) { try{int o=r.GetOrdinal(c);return r.IsDBNull(o)?null:Convert.ToDateTime(r.GetValue(o));}catch{return null;} }
    }
}
