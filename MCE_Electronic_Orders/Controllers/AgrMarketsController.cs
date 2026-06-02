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

        public class AgreementMarketsRequest
        {
            public string AgrNo { get; set; }
            public long? ItemNo { get; set; }
            public int Year { get; set; }
        }

        public async Task<IActionResult> Index()
        {
            var vm = new AgrMarketsViewModel();
            vm.Agreements = await LoadAgreementsAsync();
            vm.Companies = await LoadCompaniesAsync();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrMarketsViewModel vm)
        {
            vm.Agreements = await LoadAgreementsAsync();
            vm.Companies = await LoadCompaniesAsync();
            vm.FilterAgrNo = vm.FilterAgrNo?.Trim();

            if (string.IsNullOrWhiteSpace(vm.FilterAgrNo) && !vm.FilterItemNo.HasValue && !vm.FilterCompCode.HasValue)
            {
                ViewBag.Error = "يجب إدخال رقم الاتفاقية أو رقم المادة أو اختيار الشركة";
                return View(vm);
            }

            try
            {
                vm.AgreementRows = await GetAgreementsScreen2Async(vm);
                if (!string.IsNullOrWhiteSpace(vm.FilterAgrNo) && vm.AgreementRows.Count > 0)
                    vm.MarketRows = await GetMarketsAsync(vm.FilterAgrNo, vm.FilterItemNo, vm.FilterYear);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> GetAgreementMarkets([FromBody] AgreementMarketsRequest req)
        {
            try
            {
                if (req == null || string.IsNullOrWhiteSpace(req.AgrNo))
                    return Json(new { success = false, message = "رقم الاتفاقية غير صالح" });

                var rows = await GetMarketsAsync(req.AgrNo.Trim(), req.ItemNo, req.Year);
                return Json(new { success = true, rows });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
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

        private async Task<List<AgrAgreementFullRow>> GetAgreementsScreen2Async(AgrMarketsViewModel vm)
        {
            var list = new List<AgrAgreementFullRow>();
            var requestedAgrNo = vm.FilterAgrNo?.Trim();

            using var con = new OracleConnection(_conn);
            await con.OpenAsync();

            var procCompCode = vm.FilterCompCode;
            if (!string.IsNullOrWhiteSpace(requestedAgrNo) && !vm.FilterItemNo.HasValue && !procCompCode.HasValue)
                procCompCode = await GetAgreementCompanyCodeAsync(con, requestedAgrNo);

            if (!vm.FilterItemNo.HasValue && !procCompCode.HasValue)
                return list;

            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_SCREEN2", con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_item_no", OracleDbType.Int64).Value =
                vm.FilterItemNo.HasValue ? (object)vm.FilterItemNo.Value : DBNull.Value;
            cmd.Parameters.Add("p_comp_code", OracleDbType.Int32).Value =
                procCompCode.HasValue ? (object)procCompCode.Value : DBNull.Value;
            cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = vm.FilterYear > 0 ? (object)vm.FilterYear : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrAgreementFullRow
                {
                    AgrNo = S(rdr, "AGR_NO"),
                    CompCode = I(rdr, "AGRMNT_COMP_CODE"),
                    Target = D(rdr, "AGRMNT_TARGET"),
                    StartDate = DT(rdr, "AGRMNT_START_DATE"),
                    EndDate = DT(rdr, "AGRMNT_END_DATE"),
                    ValidTo = DT(rdr, "VALID_TO"),
                    ItemCount = I(rdr, "ITEM_CNT"),
                    TotQty = D(rdr, "TOT_QTY"),
                    TotPrice = D(rdr, "TOT_PRICE"),
                    TotDiscount = D(rdr, "TOT_DISCOUNT"),
                    Period = S(rdr, "PERIOD")
                });
            rdr.Close();
            CheckOracleResult(cmd, "COMMDIV.GET_AGREEMENTS_SCREEN2");

            if (!string.IsNullOrWhiteSpace(requestedAgrNo))
                list = list.FindAll(r => string.Equals(r.AgrNo?.Trim(), requestedAgrNo, StringComparison.OrdinalIgnoreCase));

            return list;
        }

        private async Task<List<AgrMarketSalesRow>> GetMarketsAsync(string agrNo, long? itemNo, int year)
        {
            var list = new List<AgrMarketSalesRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_MARKETS_SCREEN2", con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_item_no", OracleDbType.Int64).Value = itemNo.HasValue ? (object)itemNo.Value : DBNull.Value;
            cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year > 0 ? (object)year : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrMarketSalesRow
                {
                    MarketId = I(rdr, "MARKET_ID"),
                    MarketName = S(rdr, "MARKET_NAME"),
                    TotQtyBtw = D(rdr, "TOT_QTY_BTW"),
                    TotPriceBtw = D(rdr, "TOT_PRICE_BTW"),
                    TotDiscountBtw = D(rdr, "TOT_DISCOUNT_BTW"),
                    TotQtyAfter = D(rdr, "TOT_QTY_AFTER"),
                    TotPriceAfter = D(rdr, "TOT_PRICE_AFTER"),
                    TotDiscountAfter = D(rdr, "TOT_DISCOUNT_AFTER"),
                    TotQty = D(rdr, "TOT_QTY"),
                    TotPrice = D(rdr, "TOT_PRICE"),
                    TotDiscount = D(rdr, "TOT_DISCOUNT")
                });
            rdr.Close();
            CheckOracleResult(cmd, "COMMDIV.GET_MARKETS_SCREEN2");
            return list;
        }

        private async Task<List<AgrAgreementMarketItemRow>> GetItemsForMarketAsync(string agrNo, int year, int marketId)
        {
            var list = new List<AgrAgreementMarketItemRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_ITEMS_SCREEN2", con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
            cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year > 0 ? (object)year : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrAgreementMarketItemRow
                {
                    ItemCode = S(rdr, "ITEM_CODE"),
                    ItemDesc = S(rdr, "ITEM_DESC"),
                    TotQtyBtw = D(rdr, "TOT_QTY_BTW"),
                    TotPriceBtw = D(rdr, "TOT_PRICE_BTW"),
                    TotDiscountBtw = D(rdr, "TOT_DISCOUNT_BTW"),
                    TotQtyAfter = D(rdr, "TOT_QTY_AFTER"),
                    TotPriceAfter = D(rdr, "TOT_PRICE_AFTER"),
                    TotDiscountAfter = D(rdr, "TOT_DISCOUNT_AFTER"),
                    TotQty = D(rdr, "TOT_QTY"),
                    TotPrice = D(rdr, "TOT_PRICE"),
                    TotDiscount = D(rdr, "TOT_DISCOUNT")
                });
            rdr.Close();
            CheckOracleResult(cmd, "COMMDIV.GET_AGREEMENT_ITEMS_SCREEN2");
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

        private async Task<List<SelectListItem>> LoadCompaniesAsync()
        {
            var list = new List<SelectListItem>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.SP_GET_COMPANIES_LOOKUP", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new SelectListItem(rdr.GetValue(0)?.ToString(), rdr.GetValue(1)?.ToString()));
            return list;
        }

        private async Task<int?> GetAgreementCompanyCodeAsync(OracleConnection con, string agrNo)
        {
            using var cmd = new OracleCommand(@"
                SELECT AGRMNT_COMP_CODE
                FROM COMMDIV.AGREEMENTS
                WHERE TO_CHAR(AGRMNT_NO) = :p_agr_no", con)
            {
                BindByName = true
            };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;

            var value = await cmd.ExecuteScalarAsync();
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt32(value);
        }

        private (int? result, string message) GetOracleResult(OracleCommand cmd)
        {
            int? result = null;
            string message = null;

            try
            {
                var value = cmd.Parameters["p_result"]?.Value;
                if (value != null && value != DBNull.Value)
                    result = Convert.ToInt32(value.ToString());
            }
            catch { }

            try
            {
                var value = cmd.Parameters["p_msg"]?.Value;
                if (value != null && value != DBNull.Value)
                    message = value.ToString();
            }
            catch { }

            return (result, message);
        }

        private void CheckOracleResult(OracleCommand cmd, string procName)
        {
            var procResult = GetOracleResult(cmd);
            if (procResult.result.HasValue && procResult.result.Value <= 0)
                throw new Exception(procResult.message ?? $"Error executing {procName}");
        }

        private string S(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? "" : r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private int I(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }
        private DateTime? DT(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? (DateTime?)null : Convert.ToDateTime(r.GetValue(o)); } catch { return null; } }
    }
}
