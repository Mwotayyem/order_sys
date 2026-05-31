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
    public class ShowDiscountDataController : Controller
    {
        private readonly string _conn;
        public ShowDiscountDataController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public class MarketDiscountCompareRequest
        {
            public int MarketId { get; set; }
            public int Year { get; set; }
            public int? Month { get; set; }
            public DateTime? Day { get; set; }
            public string RegionName { get; set; }
        }

        public IActionResult Index()
        {
            var vm = new ShowDiscountDataViewModel();
            Populate(vm);
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ShowDiscountDataViewModel vm)
        {
            Populate(vm);
            try { vm.MarketRows = await GetDiscountTotalsAsync(vm); }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> GetMarketCompare([FromBody] MarketDiscountCompareRequest req)
        {
            try
            {
                if (req == null || req.MarketId <= 0 || req.Year <= 0)
                    return Json(new { success = false, message = "طلب المقارنة غير صالح" });

                var row = await GetDiscountCompareAsync(req.MarketId, req.Year, req.Month, req.Day);
                return Json(new { success = true, row });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> GetMarketsCompare([FromBody] MarketDiscountCompareRequest req)
        {
            try
            {
                if (req == null || req.Year <= 0)
                    return Json(new { success = false, message = "طلب المقارنة غير صالح" });

                var vm = new ShowDiscountDataViewModel
                {
                    FilterYear = req.Year,
                    FilterMonth = req.Month,
                    FilterDay = req.Day,
                    FilterRegion = req.RegionName
                };

                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                var markets = await GetDiscountTotalsAsync(con, vm);
                var rows = new List<object>();

                foreach (var market in markets)
                {
                    var compare = await GetDiscountCompareAsync(con, market.MarketId, req.Year, req.Month, req.Day);
                    rows.Add(new
                    {
                        market.MarketId,
                        market.MarketDesc,
                        Cia = compare?.Cia ?? 0,
                        Css = compare?.Css ?? 0,
                        Jopost = compare?.Jopost ?? 0,
                        TotDiscount = compare?.TotDiscount ?? 0,
                        Cia1 = compare?.Cia1 ?? 0,
                        Css1 = compare?.Css1 ?? 0,
                        Jopost1 = compare?.Jopost1 ?? 0,
                        TotDiscount1 = compare?.TotDiscount1 ?? 0,
                        Cia2 = compare?.Cia2 ?? 0,
                        Css2 = compare?.Css2 ?? 0,
                        Jopost2 = compare?.Jopost2 ?? 0,
                        TotDiscount2 = compare?.TotDiscount2 ?? 0
                    });
                }

                return Json(new
                {
                    success = true,
                    rows,
                    year = req.Year,
                    pastYear = req.Year - 1,
                    twoYears = req.Year - 2
                });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        private async Task<List<MarketDiscountRow>> GetDiscountTotalsAsync(ShowDiscountDataViewModel vm)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            return await GetDiscountTotalsAsync(con, vm);
        }

        private async Task<List<MarketDiscountRow>> GetDiscountTotalsAsync(OracleConnection con, ShowDiscountDataViewModel vm)
        {
            var list = new List<MarketDiscountRow>();
            using var cmd = new OracleCommand("COMMDIV.GET_MEPS_DISCOUNT_TOTALS", con)
                { CommandType = CommandType.StoredProcedure, CommandTimeout = 60 };

            cmd.Parameters.Add("p_of_year",   OracleDbType.Int32).Value   = vm.FilterYear;
            cmd.Parameters.Add("p_of_month",  OracleDbType.Int32).Value   = vm.FilterMonth.HasValue ? (object)vm.FilterMonth.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_day",    OracleDbType.Date).Value    = vm.FilterDay.HasValue ? (object)vm.FilterDay.Value : DBNull.Value;
            cmd.Parameters.Add("p_region_id", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(vm.FilterRegion) ? (object)DBNull.Value : vm.FilterRegion;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                    list.Add(new MarketDiscountRow
                    {
                        MarketId = I(rdr, "MARKET_ID"),
                        MarketDesc = S(rdr, "MARKET_DESC"),
                        Cia = D(rdr, "CIA"),
                        Css = D(rdr, "CSS"),
                        Jopost = D(rdr, "JOPOST"),
                        TotDiscount = D(rdr, "TOT_DISCOUNT"),
                        CurrYear = I(rdr, "CURR_YEAR"),
                        PastYear = I(rdr, "PAST_YEAR"),
                        TwoYears = I(rdr, "TWO_YEARS")
                    });
            }

            CheckOracleResult(cmd, "GET_MEPS_DISCOUNT_TOTALS");
            return list;
        }

        private async Task<MarketDiscountCompareRow> GetDiscountCompareAsync(int marketId, int year, int? month, DateTime? day)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            return await GetDiscountCompareAsync(con, marketId, year, month, day);
        }

        private async Task<MarketDiscountCompareRow> GetDiscountCompareAsync(OracleConnection con, int marketId, int year, int? month, DateTime? day)
        {
            using var cmd = new OracleCommand("COMMDIV.GET_MEPS_MARKET_COMPARE", con)
                { CommandType = CommandType.StoredProcedure };

            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
            cmd.Parameters.Add("p_of_year", OracleDbType.Int32).Value = year;
            cmd.Parameters.Add("p_of_month", OracleDbType.Int32).Value = month.HasValue ? (object)month.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_day", OracleDbType.Date).Value = day.HasValue ? (object)day.Value : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            MarketDiscountCompareRow row = null;
            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                if (await rdr.ReadAsync())
                    row = new MarketDiscountCompareRow
                    {
                        Cia = D(rdr, "CIA"),
                        Css = D(rdr, "CSS"),
                        Jopost = D(rdr, "JOPOST"),
                        TotDiscount = D(rdr, "TOT_DISCOUNT"),
                        Cia1 = D(rdr, "CIA_1"),
                        Css1 = D(rdr, "CSS_1"),
                        Jopost1 = D(rdr, "JOPOST_1"),
                        TotDiscount1 = D(rdr, "TOT_DISCOUNT_1"),
                        Cia2 = D(rdr, "CIA_2"),
                        Css2 = D(rdr, "CSS_2"),
                        Jopost2 = D(rdr, "JOPOST_2"),
                        TotDiscount2 = D(rdr, "TOT_DISCOUNT_2")
                    };
            }

            CheckOracleResult(cmd, "GET_MEPS_MARKET_COMPARE");
            return row;
        }

        private void Populate(ShowDiscountDataViewModel vm)
        {
            vm.Months = new List<SelectListItem>
            {
                new("يناير","1"), new("فبراير","2"), new("مارس","3"), new("أبريل","4"),
                new("مايو","5"), new("يونيو","6"), new("يوليو","7"), new("أغسطس","8"),
                new("سبتمبر","9"), new("أكتوبر","10"), new("نوفمبر","11"), new("ديسمبر","12")
            };

            vm.Regions = new List<SelectListItem>
            {
                new("اقليم الوسط", "اقليم الوسط"),
                new("اقليم الشمال", "اقليم الشمال"),
                new("اقليم الجنوب", "اقليم الجنوب")
            };
        }

        private void CheckOracleResult(OracleCommand cmd, string procName)
        {
            var pResult = cmd.Parameters["p_result"].Value;
            if (pResult == null || pResult == DBNull.Value) return;

            var code = Convert.ToInt32(pResult.ToString());
            if (code == -1)
            {
                var msg = cmd.Parameters["p_msg"].Value?.ToString() ?? $"خطأ غير معروف في {procName}";
                throw new Exception($"[{procName}] {msg}");
            }
        }

        private string S(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? "" : r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private int I(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }
    }
}
