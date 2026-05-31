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
    public class ShowSalesDataController : Controller
    {
        private readonly string _conn;
        public ShowSalesDataController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public class MarketCompareRequest
        {
            public int MarketId { get; set; }
            public int Year { get; set; }
            public int? Month { get; set; }
            public DateTime? Day { get; set; }
            public int? RegionId { get; set; }
        }

        public IActionResult Index()
        {
            var vm = BuildVm();
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ShowSalesDataViewModel vm)
        {
            Populate(vm);
            try { vm.MarketRows = await GetMarketTotalsAsync(vm); }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> GetMarketCompare([FromBody] MarketCompareRequest req)
        {
            try
            {
                if (req == null || req.MarketId <= 0 || req.Year <= 0)
                    return Json(new { success = false, message = "طلب المقارنة غير صالح" });

                var row = await GetYearsCompareAsync(req.MarketId, req.Year, req.Month, req.Day);
                return Json(new { success = true, row });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> GetMarketsCompare([FromBody] MarketCompareRequest req)
        {
            try
            {
                if (req == null || req.Year <= 0)
                    return Json(new { success = false, message = "طلب المقارنة غير صالح" });

                var vm = new ShowSalesDataViewModel
                {
                    FilterYear = req.Year,
                    FilterMonth = req.Month,
                    FilterDay = req.Day,
                    FilterRegion = req.RegionId
                };

                using var con = new OracleConnection(_conn);
                await con.OpenAsync();

                var markets = await GetMarketTotalsAsync(con, vm);
                var rows = new List<object>();

                foreach (var market in markets)
                {
                    var compare = await GetYearsCompareAsync(con, market.MarketId, req.Year, req.Month, req.Day);
                    rows.Add(new
                    {
                        market.MarketId,
                        market.MarketDesc,
                        Sales = compare?.Sales ?? 0,
                        Discount = compare?.Discount ?? 0,
                        Net = compare?.Net ?? 0,
                        Sales1 = compare?.Sales1 ?? 0,
                        Discount1 = compare?.Discount1 ?? 0,
                        Net1 = compare?.Net1 ?? 0,
                        Sales2 = compare?.Sales2 ?? 0,
                        Discount2 = compare?.Discount2 ?? 0,
                        Net2 = compare?.Net2 ?? 0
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

        // ── Data ─────────────────────────────────────────────────────────────

        private async Task<List<MarketSalesRow>> GetMarketTotalsAsync(ShowSalesDataViewModel vm)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            return await GetMarketTotalsAsync(con, vm);
        }

        private async Task<List<MarketSalesRow>> GetMarketTotalsAsync(OracleConnection con, ShowSalesDataViewModel vm)
        {
            var list = new List<MarketSalesRow>();
            using var cmd = new OracleCommand("COMMDIV.GET_MARKETS_TOTALS", con)
                { CommandType = CommandType.StoredProcedure, CommandTimeout = 60 };

            cmd.Parameters.Add("p_of_year",   OracleDbType.Int32).Value  = vm.FilterYear;
            cmd.Parameters.Add("p_of_month",  OracleDbType.Int32).Value  = vm.FilterMonth.HasValue ? (object)vm.FilterMonth.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_day",    OracleDbType.Date).Value   = vm.FilterDay.HasValue ? (object)vm.FilterDay.Value : DBNull.Value;
            cmd.Parameters.Add("p_region_id", OracleDbType.Int32).Value  = vm.FilterRegion.HasValue ? (object)vm.FilterRegion.Value : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                    list.Add(new MarketSalesRow
                    {
                        MarketId   = I(rdr,"MARKET_ID"),
                        MarketDesc = S(rdr,"MARKET_DESC"),
                        Sales      = D(rdr,"SALES"),
                        Discount   = D(rdr,"DISCOUNT"),
                        Net        = D(rdr,"NET"),
                        CurrYear   = I(rdr,"CURR_YEAR"),
                        PastYear   = I(rdr,"PAST_YEAR"),
                        TwoYears   = I(rdr,"TWO_YEARS")
                    });
            }

            CheckOracleResult(cmd, "GET_MARKETS_TOTALS");
            return list;
        }

        private async Task<MarketYearsCompareRow> GetYearsCompareAsync(int marketId, int year, int? month, DateTime? day)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            return await GetYearsCompareAsync(con, marketId, year, month, day);
        }

        private async Task<MarketYearsCompareRow> GetYearsCompareAsync(OracleConnection con, int marketId, int year, int? month, DateTime? day)
        {
            using var cmd = new OracleCommand("COMMDIV.GET_MARKET_YEARS_COMPARE", con)
                { CommandType = CommandType.StoredProcedure };

            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
            cmd.Parameters.Add("p_of_year",   OracleDbType.Int32).Value = year;
            cmd.Parameters.Add("p_of_month",  OracleDbType.Int32).Value = month.HasValue ? (object)month.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_day",    OracleDbType.Date).Value  = day.HasValue ? (object)day.Value : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg",    OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            MarketYearsCompareRow row = null;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                if (await rdr.ReadAsync())
                {
                    row = new MarketYearsCompareRow
                    {
                        Sales=D(rdr,"SALES"), Discount=D(rdr,"DISCOUNT"), Net=D(rdr,"NET"),
                        Sales1=D(rdr,"SALES_1"), Discount1=D(rdr,"DISCOUNT_1"), Net1=D(rdr,"NET_1"),
                        Sales2=D(rdr,"SALES_2"), Discount2=D(rdr,"DISCOUNT_2"), Net2=D(rdr,"NET_2")
                    };
                }
            }

            CheckOracleResult(cmd, "GET_MARKET_YEARS_COMPARE");
            return row;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private ShowSalesDataViewModel BuildVm() { var vm = new ShowSalesDataViewModel(); Populate(vm); return vm; }
        private void Populate(ShowSalesDataViewModel vm)
        {
            vm.Months = new List<SelectListItem>
            {
                new("يناير","1"),new("فبراير","2"),new("مارس","3"),new("أبريل","4"),
                new("مايو","5"),new("يونيو","6"),new("يوليو","7"),new("أغسطس","8"),
                new("سبتمبر","9"),new("أكتوبر","10"),new("نوفمبر","11"),new("ديسمبر","12")
            };
            vm.Regions = new List<SelectListItem>
            {
                new("اقليم الوسط", "1"),
                new("اقليم الشمال", "2"),
                new("اقليم الجنوب", "3")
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

        private string S(DbDataReader r, string col) { try { int o=r.GetOrdinal(col); return r.IsDBNull(o)?"":r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string col) { try { int o=r.GetOrdinal(col); return r.IsDBNull(o)?0:Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private int I(DbDataReader r, string col) { try { int o=r.GetOrdinal(col); return r.IsDBNull(o)?0:Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }
    }
}
