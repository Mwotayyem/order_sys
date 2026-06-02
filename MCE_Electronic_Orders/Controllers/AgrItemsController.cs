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
    public class AgrItemsController : Controller
    {
        private readonly string _conn;
        public AgrItemsController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new AgrItemsViewModel();
            vm.Companies = await LoadCompaniesAsync();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrItemsViewModel vm)
        {
            vm.Companies = await LoadCompaniesAsync();
            vm.FilterAgrNo = vm.FilterAgrNo?.Trim();
            if (string.IsNullOrWhiteSpace(vm.FilterAgrNo) && !vm.FilterItemNo.HasValue && !vm.FilterCompCode.HasValue)
            {
                ViewBag.Error = "يجب إدخال رقم الاتفاقية أو رقم المادة أو اختيار الشركة";
                return View(vm);
            }

            try
            {
                vm.AgreementRows = await GetAgreementsFullAsync(vm);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        private async Task<List<AgrAgreementFullRow>> GetAgreementsFullAsync(AgrItemsViewModel vm)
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

            using var cmd = new OracleCommand("ADMIN_MCE.GET_AGREEMENTS_FULL", con)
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
                    AgrNo = S(rdr, "AGRMNT_NO"),
                    CompCode = I(rdr, "AGRMNT_COMP_CODE"),
                    StartDate = DT(rdr, "AGRMNT_START_DATE"),
                    EndDate = DT(rdr, "AGRMNT_END_DATE"),
                    Target = D(rdr, "AGRMNT_TARGET"),
                    ItemCount = I(rdr, "ITEM_CNT"),
                    TotQty = D(rdr, "TOT_QTY"),
                    TotPrice = D(rdr, "TOT_PRICE"),
                    TotDiscount = D(rdr, "TOT_DISCOUNT"),
                    Period = S(rdr, "PERIOD")
                });
            rdr.Close();
            CheckOracleResult(cmd, "ADMIN_MCE.GET_AGREEMENTS_FULL");

            if (!string.IsNullOrWhiteSpace(requestedAgrNo))
                list = list.FindAll(r => string.Equals(r.AgrNo?.Trim(), requestedAgrNo, StringComparison.OrdinalIgnoreCase));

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

        [HttpPost]
        public async Task<IActionResult> GetItemsTotals(string agrNo, string itemNo, int? year)
        {
            var list = new List<AgrItemTotalsRow>();
            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();
                using var cmd = new OracleCommand("COMMDIV.GET_ITEMS_TOTALS", con) { CommandType = CommandType.StoredProcedure, BindByName = true };
                cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(agrNo) ? DBNull.Value : agrNo;
                cmd.Parameters.Add("p_item_no", OracleDbType.Int64).Value = string.IsNullOrEmpty(itemNo) ? DBNull.Value : Convert.ToInt64(itemNo);
                cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year.HasValue ? (object)year.Value : DBNull.Value;
                cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    list.Add(new AgrItemTotalsRow
                    {
                        ItemCode = S(rdr, "ITEM_CODE"),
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
                }
                return Json(new { success = true, data = list });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost]
        public async Task<IActionResult> GetItemsPriceTotals(string agrNo, string itemNo, int? year)
        {
            var list = new List<AgrItemPriceTotalsRow>();
            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();
                using var cmd = new OracleCommand("COMMDIV.GET_ITEMS_PRICE_TOTALS", con) { CommandType = CommandType.StoredProcedure, BindByName = true };
                cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(agrNo) ? DBNull.Value : agrNo;
                cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(itemNo) ? DBNull.Value : itemNo;
                cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year.HasValue ? (object)year.Value : DBNull.Value;
                cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;
                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    list.Add(new AgrItemPriceTotalsRow
                    {
                        AgrNo = S(rdr, "AGR_NO"),
                        ItemNo = S(rdr, "ITEMNO"),
                        ItemPrice = D(rdr, "ITEMPRICE"),
                        TotQtyBtw = D(rdr, "TOT_QTY_BTW"),
                        TotPriceBtw = D(rdr, "TOT_PRICE_BTW"),
                        TotDiscountBtw = D(rdr, "TOT_DISCOUNT_BTW"),
                        TotQtyAfter = D(rdr, "TOT_QTY_AFTER"),
                        TotPriceAfter = D(rdr, "TOT_PRICE_AFTER"),
                        TotDiscountAfter = D(rdr, "TOT_DISCOUNT_AFTER"),
                        TotQty = D(rdr, "TOT_QTY"),
                        TotPrice = D(rdr, "TOT_PRICE"),
                        TotDiscount = D(rdr, "TOT_DISCOUNT"),
                        OfYear = I(rdr, "OF_YEAR")
                    });
                }
                rdr.Close();
                var procResult = GetOracleResult(cmd);
                if (procResult.result.HasValue && procResult.result.Value <= 0)
                    return Json(new { success = false, message = procResult.message });
                return Json(new { success = true, data = list });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost]
        public async Task<IActionResult> GetMarketsWithoutSales(string agrNo, string itemNo, int? year)
        {
            var list = new List<AgrMarketSalesRow>();
            try
            {
                if (string.IsNullOrEmpty(itemNo)) return Json(new { success = false, message = "يجب إدخال رقم المادة (من الفلتر) لاستعراض هذه البيانات" });
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();
                using var cmd = new OracleCommand("COMMDIV.GET_MARKETS_WITHOUT_SALES", con) { CommandType = CommandType.StoredProcedure, BindByName = true };
                cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(agrNo) ? DBNull.Value : agrNo;
                cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(itemNo) ? DBNull.Value : itemNo;
                cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year.HasValue ? (object)year.Value : DBNull.Value;
                cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_markets_cnt", OracleDbType.Int32).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;
                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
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
                }
                rdr.Close();
                var procResult = GetOracleResult(cmd);
                if (procResult.result.HasValue && procResult.result.Value <= 0)
                    return Json(new { success = false, message = procResult.message });

                var marketsCount = GetOracleInt(cmd, "p_markets_cnt") ?? list.Count;
                return Json(new { success = true, data = list, marketsCount, message = procResult.message });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost]
        public async Task<IActionResult> GetMarketsWithSales(string agrNo, string itemNo, int? year)
        {
            var list = new List<AgrMarketSalesRow>();
            try
            {
                if (string.IsNullOrEmpty(itemNo)) return Json(new { success = false, message = "يجب إدخال رقم المادة (من الفلتر) لاستعراض هذه البيانات" });
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();
                using var cmd = new OracleCommand("COMMDIV.GET_MARKETS_WITH_SALES", con) { CommandType = CommandType.StoredProcedure, BindByName = true };
                cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(agrNo) ? DBNull.Value : agrNo;
                cmd.Parameters.Add("p_item_no", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(itemNo) ? DBNull.Value : itemNo;
                cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year.HasValue ? (object)year.Value : DBNull.Value;
                cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_markets_cnt", OracleDbType.Int32).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;
                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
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
                }
                rdr.Close();
                var procResult = GetOracleResult(cmd);
                if (procResult.result.HasValue && procResult.result.Value <= 0)
                    return Json(new { success = false, message = procResult.message });

                var marketsCount = GetOracleInt(cmd, "p_markets_cnt") ?? list.Count;
                return Json(new { success = true, data = list, marketsCount, message = procResult.message });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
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

        private int? GetOracleInt(OracleCommand cmd, string parameterName)
        {
            try
            {
                var value = cmd.Parameters[parameterName]?.Value;
                if (value == null || value == DBNull.Value) return null;
                return Convert.ToInt32(value.ToString());
            }
            catch { return null; }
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
