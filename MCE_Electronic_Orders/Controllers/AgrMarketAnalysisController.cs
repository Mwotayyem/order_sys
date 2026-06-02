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
    public class AgrMarketAnalysisController : Controller
    {
        private readonly string _conn;
        public AgrMarketAnalysisController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public async Task<IActionResult> Index()
        {
            var vm = new AgrMarketAnalysisViewModel();
            vm.Agreements = await LoadAgreementsAsync();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrMarketAnalysisViewModel vm)
        {
            vm.Agreements = await LoadAgreementsAsync();
            if (string.IsNullOrEmpty(vm.FilterAgrNo)) return View(vm);

            try
            {
                vm.HeaderInfo = await GetHeaderInfoAsync(vm.FilterAgrNo);
                vm.SummaryRows = await GetSummaryAsync(vm.FilterAgrNo, vm.FilterYear);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> GetTierData(string agrNo, int finalTier)
        {
            try
            {
                var rows = await GetTierXAsync(agrNo, finalTier);
                return Json(new { success = true, rows });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        private async Task<AgrMarketHeaderRow> GetHeaderInfoAsync(string agrNo)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGR_MARKET_HEADER_INFO", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            if (await rdr.ReadAsync())
                return new AgrMarketHeaderRow
                {
                    AgrNo = S(rdr, "AGRMNT_NO"),
                    StartDate = DT(rdr, "AGRMNT_START_DATE"),
                    EndDate = DT(rdr, "AGRMNT_END_DATE"),
                    CompName = S(rdr, "AGRMNT_COMP_NAME"),
                    AgrItems = I(rdr, "AGR_ITEMS"),
                    TotAgrSales = D(rdr, "TOT_AGR_SALES"),
                    MinDateFrom = DT(rdr, "MIN_DATE_FROM"),
                    MaxDateTo = DT(rdr, "MAX_DATE_TO"),
                    MceTotSales = D(rdr, "MCE_TOT_SALES"),
                    MceTotSales1 = D(rdr, "MCE_TOT_SALES1"),
                    AgrMcePercent = S(rdr, "AGR_MCE_PERCENT"),
                    AgrMcePercent1 = S(rdr, "AGR_MCE_PERCENT1")
                };
            return null;
        }

        private async Task<List<AgrMarketSummaryRow>> GetSummaryAsync(string agrNo, int year)
        {
            var list = new List<AgrMarketSummaryRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGR_MARKET_ANALYSIS_SUMMARY", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_year", OracleDbType.Int32).Value = year;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrMarketSummaryRow
                {
                    FinalTier = I(rdr, "FINAL_TIER"),
                    ItemsCount = I(rdr, "ITEMS_COUNT"),
                    ItemsPercent = S(rdr, "ITEMS_PERCENT"),
                    TotSales = D(rdr, "TOT_SALES"),
                    SalesPercent = S(rdr, "SALES_PERCENT")
                });
            return list;
        }

        private async Task<List<AgrMarketTierXRow>> GetTierXAsync(string agrNo, int finalTier)
        {
            var list = new List<AgrMarketTierXRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGR_MARKET_TIERX", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("p_final_tier", OracleDbType.Int32).Value = finalTier;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new AgrMarketTierXRow
                {
                    FinalTier = I(rdr, "FINAL_TIER"),
                    MarketId = I(rdr, "MARKET_ID"),
                    MarketName = S(rdr, "MARKET_NAME"),
                    DateFrom = DT(rdr, "DATE_FROM"),
                    DateTo = DT(rdr, "DATE_TO"),
                    DaysCount = I(rdr, "DAYS_COUNT"),
                    TotQty = D(rdr, "TOT_QTY"),
                    QtyDay = D(rdr, "QTY_DAY"),
                    TotPrice = D(rdr, "TOT_PRICE"),
                    JdDay = D(rdr, "JD_DAY")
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
            while (await rdr.ReadAsync())
                list.Add(new SelectListItem(rdr.GetValue(0)?.ToString() + " - " + rdr.GetValue(1)?.ToString(), rdr.GetValue(0)?.ToString()));
            return list;
        }

        private string S(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? "" : r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private int I(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }
        private DateTime? DT(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? (DateTime?)null : Convert.ToDateTime(r.GetValue(o)); } catch { return null; } }
    }
}
