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
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "boss_screens,admin")]
    public class ReceiptVoucherBossController : Controller
    {
        private readonly string _conn;
        public ReceiptVoucherBossController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new ReceiptVoucherBossViewModel
            {
                FilterYear = DateTime.Now.Year
            };
            await PopulateAsync(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ReceiptVoucherBossViewModel vm)
        {
            await PopulateAsync(vm);
            try
            {
                vm.Rows = await GetReceiptsTotalsAsync(vm);
                vm.Totals = new ReceiptMarketTotals
                {
                    GrandReceipts = vm.Rows.Sum(r => r.TotReceipts),
                    GrandDiscount = 0,
                    GrandNet = vm.Rows.Sum(r => r.TotNet),
                    GrandCount = vm.Rows.Sum(r => r.ReceiptCount)
                };
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        private async Task<List<ReceiptMarketRow>> GetReceiptsTotalsAsync(ReceiptVoucherBossViewModel vm)
        {
            var list = new List<ReceiptMarketRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();

            using var cmd = new OracleCommand("COMMDIV.GET_RECEIPTS_MARKETS_TOTALS", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };

            var effectiveYear = vm.FilterYear ?? vm.FilterDateFrom?.Year;
            var effectiveMonth = vm.FilterDateFrom.HasValue
                ? (vm.FilterMonth ?? vm.FilterDateFrom.Value.Month)
                : vm.FilterMonth;

            var dayFrom = vm.FilterDateFrom?.Date;
            var dayTo = vm.FilterDateTo?.Date.AddDays(1).AddSeconds(-1)
                       ?? dayFrom?.AddDays(1).AddSeconds(-1);

            cmd.Parameters.Add("p_of_year", OracleDbType.Int32).Value =
                effectiveYear.HasValue ? (object)effectiveYear.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_month", OracleDbType.Int32).Value =
                effectiveMonth.HasValue ? (object)effectiveMonth.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_day", OracleDbType.Date).Value =
                dayFrom.HasValue ? (object)dayFrom.Value : DBNull.Value;
            cmd.Parameters.Add("p_of_day1", OracleDbType.Date).Value =
                dayTo.HasValue ? (object)dayTo.Value : DBNull.Value;
            cmd.Parameters.Add("p_region_id", OracleDbType.Varchar2).Value =
                string.IsNullOrWhiteSpace(vm.FilterRegion) ? (object)DBNull.Value : vm.FilterRegion;
            cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value =
                vm.FilterMarket.HasValue ? (object)vm.FilterMarket.Value : DBNull.Value;

            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                {
                    var receiptTotal = D(rdr, "RECEIPT_TOT");
                    list.Add(new ReceiptMarketRow
                    {
                        MarketId = I(rdr, "MARKET_ID"),
                        MarketDesc = S(rdr, "MARKET_DESC"),
                        ReceiptCount = I(rdr, "RECEIPT_CNT"),
                        TotReceipts = receiptTotal,
                        TotDiscount = 0,
                        TotNet = receiptTotal
                    });
                }
            }

            CheckOracleResult(cmd, "GET_RECEIPTS_MARKETS_TOTALS");
            return list;
        }

        private async Task PopulateAsync(ReceiptVoucherBossViewModel vm)
        {
            vm.Markets = await LoadMarketsAsync();
            vm.Months = new List<SelectListItem>
            {
                new("يناير", "1"), new("فبراير", "2"), new("مارس", "3"), new("أبريل", "4"),
                new("مايو", "5"), new("يونيو", "6"), new("يوليو", "7"), new("أغسطس", "8"),
                new("سبتمبر", "9"), new("أكتوبر", "10"), new("نوفمبر", "11"), new("ديسمبر", "12")
            };

            vm.Regions = new List<SelectListItem>
            {
                new("اقليم الوسط", "اقليم الوسط"),
                new("اقليم الشمال", "اقليم الشمال"),
                new("اقليم الجنوب", "اقليم الجنوب")
            };
        }

        private async Task<List<SelectListItem>> LoadMarketsAsync()
        {
            var mh = new MarketHelper(_conn, Microsoft.Extensions.Logging.Abstractions.NullLogger<ReceiptVoucherBossController>.Instance);
            return await mh.GetMarketsAsync();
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
