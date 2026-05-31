using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models.BossScreens;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "boss_screens,admin")]
    public class AgrSummaryAnalysisController : Controller
    {
        private readonly string _conn;

        public AgrSummaryAnalysisController(IConfiguration cfg)
        {
            _conn = cfg.GetConnectionString("DefaultConnection");
        }

        // GET: /AgrSummaryAnalysis/Index
        public async Task<IActionResult> Index()
        {
            var vm = new AgrSummaryAnalysisViewModel();
            vm.Companies = await LoadCompaniesAsync();
            vm.Years = BuildYearList();
            return View(vm);
        }

        // POST: /AgrSummaryAnalysis/Index
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgrSummaryAnalysisViewModel vm)
        {
            vm.Companies = await LoadCompaniesAsync();
            vm.Years = BuildYearList();

            try
            {
                vm.AgreementRows = await GetAgreementsSummaryAsync(vm);
                vm.InvestRows = await GetInvestSummaryAsync(vm.FilterYear);
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            return View(vm);
        }

        // AJAX: تفاصيل اتفاقية واحدة (معلومات + مجموعات تحليل + تفاصيل TIER)
        [HttpPost]
        public async Task<IActionResult> GetAgreementDetail(string agrNo)
        {
            try
            {
                var detail = await GetAgreementDetailsAsync(agrNo);
                var summary = await GetAnalysisSummaryAsync(agrNo);
                return Json(new { success = true, detail, summary });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // AJAX: بيانات TIER تفصيلية
        [HttpPost]
        public async Task<IActionResult> GetTierData(string agrNo, int finalTier)
        {
            try
            {
                var rows = await GetTierXAsync(agrNo, finalTier);
                return Json(new { success = true, rows });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ─────────────────────────── Data Methods ────────────────────────────

        private async Task<List<AgreementSummaryRow>> GetAgreementsSummaryAsync(AgrSummaryAnalysisViewModel vm)
        {
            var list = new List<AgreementSummaryRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_SUMMARY", con)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("p_of_year", OracleDbType.Int32).Value =
                vm.FilterYear.HasValue ? (object)vm.FilterYear.Value : DBNull.Value;
            cmd.Parameters.Add("p_comp_code", OracleDbType.Int32).Value =
                vm.FilterCompCode.HasValue ? (object)vm.FilterCompCode.Value : DBNull.Value;
            cmd.Parameters.Add("p_show_hide", OracleDbType.Int32).Value = vm.ShowHide;
            cmd.Parameters.Add("p_expiers_in_ck", OracleDbType.Int32).Value = vm.ExpiersInCk;
            cmd.Parameters.Add("p_ends_in", OracleDbType.Int32).Value =
                vm.EndsIn.HasValue ? (object)vm.EndsIn.Value : DBNull.Value;
            cmd.Parameters.Add("p_sort_by", OracleDbType.Varchar2).Value =
                string.IsNullOrWhiteSpace(vm.SortBy) ? (object)DBNull.Value : vm.SortBy;
            cmd.Parameters.Add("p_asc_desc", OracleDbType.Varchar2).Value =
                string.IsNullOrWhiteSpace(vm.AscDesc) ? (object)DBNull.Value : vm.AscDesc;

            var cur = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
            cur.Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(MapAgreementRow(rdr));

            return list;
        }

        private async Task<List<InvestSummaryRow>> GetInvestSummaryAsync(int? year)
        {
            var list = new List<InvestSummaryRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENTS_INVEST_SUMMARY", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_of_year", OracleDbType.Int32).Value =
                year.HasValue ? (object)year.Value : DBNull.Value;
            var cur = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
            cur.Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new InvestSummaryRow
                {
                    GroupDesc = S(rdr, "GROUP_DESC"),
                    GrandQty = D(rdr, "GRAND_QTY"),
                    GrandPrice = D(rdr, "GRAND_PRICE"),
                    GrandDiscount = D(rdr, "GRAND_DISCOUNT")
                });
            return list;
        }

        private async Task<AgreementDetailRow> GetAgreementDetailsAsync(string agrNo)
        {
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_DETAILS", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            var cur = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
            cur.Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            if (await rdr.ReadAsync())
                return new AgreementDetailRow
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

        private async Task<List<TierSummaryRow>> GetAnalysisSummaryAsync(string agrNo)
        {
            var list = new List<TierSummaryRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_ANALYSIS_SUMMARY", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };
            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            var cur = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
            cur.Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new TierSummaryRow
                {
                    FinalTier = I(rdr, "FINAL_TIER"),
                    ItemsCount = I(rdr, "ITEMS_COUNT"),
                    ItemsPercent = S(rdr, "ITEMS_PERCENT"),
                    TotSales = D(rdr, "TOT_SALES"),
                    SalesPercent = S(rdr, "SALES_PERCENT")
                });
            return list;
        }

        private async Task<List<TierXRow>> GetTierXAsync(string agrNo, int finalTier)
        {
            var list = new List<TierXRow>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_ANALYSIS_TIERX", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("p_final_tier", OracleDbType.Int32).Value = finalTier;
            var cur = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
            cur.Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                list.Add(new TierXRow
                {
                    FinalTier = I(rdr, "FINAL_TIER"),
                    ItemNo = S(rdr, "ITEMNO"),
                    ItemDesc = S(rdr, "ITEM_DESC"),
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

        // ─────────────────────────── Helpers ─────────────────────────────────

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

        private List<SelectListItem> BuildYearList()
        {
            var list = new List<SelectListItem>();
            int cur = DateTime.Now.Year;
            for (int y = cur; y >= 2021; y--)
                list.Add(new SelectListItem(y.ToString(), y.ToString()));
            return list;
        }

        private AgreementSummaryRow MapAgreementRow(DbDataReader r) => new AgreementSummaryRow
        {
            AgrNo = S(r, "AGRMNT_NO"),
            StartDate = DT(r, "AGRMNT_START_DATE"),
            EndDate = DT(r, "AGRMNT_END_DATE"),
            ExpiersIn = NI(r, "EXPIERS_IN"),
            GrandQty = D(r, "GRAND_QTY"),
            GrandPrice = D(r, "GRAND_PRICE"),
            GrandDiscount = D(r, "GRAND_DISCOUNT"),
            AgrAge = S(r, "AGR_AGE"),
            AgrTarget = S(r, "AGR_TARGET"),
            TargetStatus = S(r, "TARGET_STATUS"),
            AgrmnTarget = ND(r, "AGRMNT_TARGET"),
            SupposedSales = ND(r, "SUPPOSED_SALES")
        };

        private string S(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? "" : r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? 0 : Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private decimal? ND(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? (decimal?)null : Convert.ToDecimal(r.GetValue(o)); } catch { return null; } }
        private int I(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }
        private int? NI(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? (int?)null : Convert.ToInt32(r.GetValue(o)); } catch { return null; } }
        private DateTime? DT(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? (DateTime?)null : Convert.ToDateTime(r.GetValue(o)); } catch { return null; } }
    }
}
