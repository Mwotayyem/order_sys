using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MCE_Electronic_Orders.Models.Analysis;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "boss_screens,admin")]
    public class ItemMarketSummaryAnaCatController : Controller
    {
        private readonly string _conn;
        private readonly ILogger<ItemMarketSummaryAnaCatController> _logger;

        public ItemMarketSummaryAnaCatController(IConfiguration cfg, ILogger<ItemMarketSummaryAnaCatController> logger)
        {
            _conn = cfg.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Model used by the AJAX GetTierData endpoint
        // ─────────────────────────────────────────────────────────────────────
        public class TierDataRequest
        {
            public int? MarketId { get; set; }
            public int Year { get; set; }
            public string AgrNo { get; set; }
            public int? ItemCat { get; set; }
            public int? MainCat { get; set; }
            public int? SubCat { get; set; }
            public int FinalTier { get; set; }
        }

        // ─────────────────────────────────────────────────────────────────────
        // GET  /ItemMarketSummaryAnaCat
        // ─────────────────────────────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            var vm = new ItemMarketSummaryAnaCatViewModel();
            await PopulateAsync(vm);
            return View(vm);
        }

        // ─────────────────────────────────────────────────────────────────────
        // POST /ItemMarketSummaryAnaCat  (form submit)
        // ─────────────────────────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ItemMarketSummaryAnaCatViewModel vm)
        {
            await PopulateAsync(vm);

            // ── Procedure 1: GET_ANALYSIS_CAT_TOTALS (CNT_BLOCK) ──────────────
            try
            {
                vm.Totals = await GetTotalsAsync(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetTotalsAsync failed");
                ViewBag.TotalsError = "خطأ في جلب الإجماليات: " + ex.Message;
            }

            // ── Procedure 2: GET_ANALYSIS_CAT_SUMMARY (TIER_BLOCK) ────────────
            try
            {
                vm.CategoryRows = await GetSummaryAsync(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetSummaryAsync failed");
                ViewBag.SummaryError = "خطأ في جلب ملخص الفئات: " + ex.Message;
            }

            return View(vm);
        }

        // ─────────────────────────────────────────────────────────────────────
        // POST /ItemMarketSummaryAnaCat/GetTierData  (AJAX – JSON body)
        // ─────────────────────────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetTierData([FromBody] TierDataRequest req)
        {
            if (req == null)
                return Json(new { success = false, message = "طلب غير صالح" });
            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                if (req.Year > 0)
                {
                    await GetSummaryAsync(con, new ItemMarketSummaryAnaCatViewModel
                    {
                        FilterMarketId = req.MarketId,
                        FilterYear = req.Year,
                        FilterAgrNo = req.AgrNo,
                        FilterItemCat = req.ItemCat ?? 4,
                        FilterMainCat = req.MainCat,
                        FilterSubCat = req.SubCat
                    });
                }

                var rows = await GetTierXAsync(con, req.MarketId, req.FinalTier);
                return Json(new { success = true, rows });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetTierXAsync failed");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // PRIVATE  –  Oracle helpers
        // ═════════════════════════════════════════════════════════════════════

        // ── GET_ANALYSIS_CAT_TOTALS ───────────────────────────────────────────
        private async Task<ItemMarketSummaryAnaCatTotals> GetTotalsAsync(ItemMarketSummaryAnaCatViewModel vm)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();

            using var cmd = new OracleCommand("COMMDIV.GET_ANALYSIS_CAT_TOTALS", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.CommandTimeout = 120;

            // IN parameters
            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value =
                vm.FilterMarketId.HasValue ? (object)vm.FilterMarketId.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_year", OracleDbType.Int32).Value = vm.FilterYear;
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value =
                string.IsNullOrEmpty(vm.FilterAgrNo) ? (object)DBNull.Value : vm.FilterAgrNo;
            cmd.Parameters.Add("p_main_cat", OracleDbType.Varchar2).Value =
                vm.FilterMainCat.HasValue ? (object)vm.FilterMainCat.Value.ToString() : DBNull.Value;
            cmd.Parameters.Add("p_sub_cat", OracleDbType.Varchar2).Value =
                vm.FilterSubCat.HasValue ? (object)vm.FilterSubCat.Value.ToString() : DBNull.Value;

            // OUT parameters
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            ItemMarketSummaryAnaCatTotals totals = null;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                if (await rdr.ReadAsync())
                {
                    totals = new ItemMarketSummaryAnaCatTotals
                    {
                        FoodCnt = I(rdr, "FOOD_CNT"),
                        FoodSales = D(rdr, "FOOD_SALES"),
                        NonFoodCnt = I(rdr, "NON_FOOD_CNT"),
                        NonFoodSales = D(rdr, "NON_FOOD_SALES"),
                        InvestCnt = I(rdr, "INVEST_CNT"),
                        InvestSales = D(rdr, "INVEST_SALES"),
                        AqsatCnt = I(rdr, "AQSAT_CNT"),
                        AqsatSales = D(rdr, "AQSAT_SALES"),
                        TotCnt = I(rdr, "TOT_CNT"),
                        TotSales = D(rdr, "TOT_SALES"),

                        FoodCntPercent = S(rdr, "FOOD_CNT_PERCENT"),
                        NonFoodCntPercent = S(rdr, "NON_FOOD_CNT_PERCENT"),
                        InvestCntPercent = S(rdr, "INVEST_CNT_PERCENT"),
                        AqsatCntPercent = S(rdr, "AQSAT_CNT_PERCENT"),

                        FoodSalesPercent = S(rdr, "FOOD_SALES_PERCENT"),
                        NonFoodSalesPercent = S(rdr, "NON_FOOD_SALES_PERCENT"),
                        InvestSalesPercent = S(rdr, "INVEST_SALES_PERCENT"),
                        AqsatSalesPercent = S(rdr, "AQSAT_SALES_PERCENT")
                    };
                }
            }

            // Check Oracle result code
            CheckOracleResult(cmd, "GET_ANALYSIS_CAT_TOTALS");

            return totals;
        }

        // ── GET_ANALYSIS_CAT_SUMMARY ──────────────────────────────────────────
        private async Task<List<ItemMarketSummaryAnaCatRow>> GetSummaryAsync(ItemMarketSummaryAnaCatViewModel vm)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            return await GetSummaryAsync(con, vm);
        }

        private async Task<List<ItemMarketSummaryAnaCatRow>> GetSummaryAsync(OracleConnection con, ItemMarketSummaryAnaCatViewModel vm)
        {
            var list = new List<ItemMarketSummaryAnaCatRow>();
            using var cmd = new OracleCommand("COMMDIV.GET_ANALYSIS_CAT_SUMMARY", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.CommandTimeout = 120;

            // IN parameters
            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value =
                vm.FilterMarketId.HasValue ? (object)vm.FilterMarketId.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_year", OracleDbType.Int32).Value = vm.FilterYear;
            cmd.Parameters.Add("p_item_cat", OracleDbType.Int32).Value =
                vm.FilterItemCat.HasValue ? (object)vm.FilterItemCat.Value : DBNull.Value;
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value =
                string.IsNullOrEmpty(vm.FilterAgrNo) ? (object)DBNull.Value : vm.FilterAgrNo;
            cmd.Parameters.Add("p_main_cat", OracleDbType.Int32).Value =
                vm.FilterMainCat.HasValue ? (object)vm.FilterMainCat.Value : DBNull.Value;
            cmd.Parameters.Add("p_sub_cat", OracleDbType.Int32).Value =
                vm.FilterSubCat.HasValue ? (object)vm.FilterSubCat.Value : DBNull.Value;

            // OUT parameters
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                    list.Add(new ItemMarketSummaryAnaCatRow
                    {
                        FinalTier = I(rdr, "FINAL_TIER"),
                        ItemsCount = I(rdr, "ITEMS_COUNT"),
                        ItemsPercent = S(rdr, "ITEMS_PERCENT"),
                        TotSales = D(rdr, "TOT_SALES"),
                        SalesPercent = S(rdr, "SALES_PERCENT")
                    });
            }

            // Check Oracle result code
            CheckOracleResult(cmd, "GET_ANALYSIS_CAT_SUMMARY");

            return list;
        }

        // ── GET_TIERX_DATA ────────────────────────────────────────────────────
        private async Task<List<ItemMarketSummaryAnaCatTierXRow>> GetTierXAsync(int? marketId, int tier)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            return await GetTierXAsync(con, marketId, tier);
        }

        private async Task<List<ItemMarketSummaryAnaCatTierXRow>> GetTierXAsync(OracleConnection con, int? marketId, int tier)
        {
            var list = new List<ItemMarketSummaryAnaCatTierXRow>();
            using var cmd = new OracleCommand("COMMDIV.GET_TIERX_DATA", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.CommandTimeout = 120;

            // IN parameters
            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value =
                marketId.HasValue ? (object)marketId.Value : DBNull.Value;
            cmd.Parameters.Add("p_final_tier", OracleDbType.Int32).Value = tier;

            // OUT parameters
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                    list.Add(new ItemMarketSummaryAnaCatTierXRow
                    {
                        FinalTier = I(rdr, "FINAL_TIER"),
                        ItemNo = S(rdr, "ITEMNO"),
                        ItemDesc = S(rdr, "ITEM_DESC"),
                        MarketId = I(rdr, "MARKET_ID"),
                        DateFrom = DT(rdr, "DATE_FROM"),
                        DateTo = DT(rdr, "DATE_TO"),
                        DaysCount = I(rdr, "DAYS_COUNT"),
                        TotQty = D(rdr, "TOT_QTY"),
                        QtyDay = D(rdr, "QTY_DAY"),
                        TotPrice = D(rdr, "TOT_PRICE"),
                        JdDay = D(rdr, "JD_DAY")
                    });
            }

            // Check Oracle result code
            CheckOracleResult(cmd, "GET_TIERX_DATA");

            return list;
        }

        // ── PopulateAsync  (dropdowns) ────────────────────────────────────────
        private async Task PopulateAsync(ItemMarketSummaryAnaCatViewModel vm)
        {
            vm.FilterItemCat ??= 4;

            using var con = new OracleConnection(_conn);
            await con.OpenAsync();

            // Agreements
            using var cmdA = new OracleCommand("COMMDIV.SP_GET_AGREEMENTS_LOOKUP", con)
            { CommandType = CommandType.StoredProcedure };
            cmdA.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdrA = await cmdA.ExecuteReaderAsync();
            while (await rdrA.ReadAsync())
                vm.Agreements.Add(new SelectListItem(
                    rdrA.GetValue(0)?.ToString() + " - " + rdrA.GetValue(1)?.ToString(),
                    rdrA.GetValue(0)?.ToString()));

            // Markets
            var mh = new MarketHelper(_conn, _logger);
            vm.Markets = await mh.GetMarketsAsync();

            using var cmdMainCat = new OracleCommand("COMMDIV.SP_GET_ITEM_CATS", con)
            { CommandType = CommandType.StoredProcedure };
            cmdMainCat.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            using var rdrMainCat = await cmdMainCat.ExecuteReaderAsync();
            while (await rdrMainCat.ReadAsync())
                vm.MainCats.Add(new SelectListItem(
                    rdrMainCat.GetValue(1)?.ToString(),
                    rdrMainCat.GetValue(0)?.ToString()));

            // Item Categories (فئة المادة)
            vm.ItemCats.Add(new SelectListItem("الغذائية", "1"));
            vm.ItemCats.Add(new SelectListItem("غير غذائية", "2"));
            vm.ItemCats.Add(new SelectListItem("الاستثمار", "3"));
            vm.ItemCats.Add(new SelectListItem("الكل", "4"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // Helper: check Oracle p_result / p_msg
        // ═════════════════════════════════════════════════════════════════════
        private void CheckOracleResult(OracleCommand cmd, string procName)
        {
            try
            {
                var pResult = cmd.Parameters["p_result"].Value;
                if (pResult == null || pResult == DBNull.Value) return;
                int code = Convert.ToInt32(pResult.ToString());
                if (code == -1)
                {
                    var msg = cmd.Parameters["p_msg"].Value?.ToString()
                              ?? $"خطأ غير معروف في {procName}";
                    throw new Exception($"[{procName}] {msg}");
                }
            }
            catch (Exception ex) when (!ex.Message.StartsWith("["))
            {
                // Ignore errors reading p_result itself (e.g. param not accessible)
                _logger.LogWarning("Could not read p_result from {proc}: {err}", procName, ex.Message);
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // DataReader helpers
        // ═════════════════════════════════════════════════════════════════════
        private string S(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? "" : r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private int I(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }
        private DateTime? DT(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? null : Convert.ToDateTime(r.GetValue(o)); } catch { return null; } }
    }
}
