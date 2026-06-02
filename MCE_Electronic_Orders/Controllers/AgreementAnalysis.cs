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
    public class AgreementAnalysisController : Controller
    {
        private readonly string _conn;

        public AgreementAnalysisController(IConfiguration cfg)
        {
            _conn = cfg.GetConnectionString("DefaultConnection");
        }

        public async Task<IActionResult> Index()
        {
            var vm = new AgreementAnalysisBossViewModel
            {
                Agreements = await LoadAgreementsAsync()
            };
            return View(vm);
        }

        public IActionResult AGG_Analysis()
        {
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AgreementAnalysisBossViewModel vm)
        {
            vm.Agreements = await LoadAgreementsAsync();

            if (string.IsNullOrWhiteSpace(vm.FilterAgrNo))
                return View(vm);

            try
            {
                using var con = new OracleConnection(_conn);
                await con.OpenAsync();
                vm.SummaryRows = await GetSummaryAsync(con, vm.FilterAgrNo);
                vm.Totals = await GetTotalsAsync(con, vm.FilterAgrNo);
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
            }

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> GetTierData(string agrNo, int finalTier)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(agrNo))
                    return Json(new { success = false, message = "يرجى اختيار الاتفاقية أولاً" });

                using var con = new OracleConnection(_conn);
                await con.OpenAsync();
                await GetSummaryAsync(con, agrNo);
                var rows = await GetDetailsAsync(con, finalTier);
                return Json(new { success = true, rows });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<AgreementAnalysisSummaryRow>> GetSummaryAsync(OracleConnection con, string agrNo)
        {
            var list = new List<AgreementAnalysisSummaryRow>();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_ANALYSIS_SUMMARY", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };

            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                {
                    list.Add(new AgreementAnalysisSummaryRow
                    {
                        FinalTier = I(rdr, "FINAL_TIER"),
                        ItemsCount = I(rdr, "ITEMS_COUNT"),
                        ItemsPercent = S(rdr, "ITEMS_PERCENT"),
                        TotSales = D(rdr, "TOT_SALES"),
                        SalesPercent = S(rdr, "SALES_PERCENT")
                    });
                }
            }

            CheckOracleResult(cmd, "GET_AGREEMENT_ANALYSIS_SUMMARY");
            return list;
        }

        private async Task<AgreementAnalysisTotals> GetTotalsAsync(OracleConnection con, string agrNo)
        {
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_ANALYSIS_TOTALS", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };

            cmd.Parameters.Add("p_agr_no", OracleDbType.Varchar2).Value = agrNo;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            AgreementAnalysisTotals totals = null;
            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                if (await rdr.ReadAsync())
                {
                    totals = new AgreementAnalysisTotals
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
                        GrandItems = I(rdr, "GRAND_ITEMS"),
                        GrandSales = D(rdr, "GRAND_SALES")
                    };
                }
            }

            CheckOracleResult(cmd, "GET_AGREEMENT_ANALYSIS_TOTALS");
            return totals;
        }

        private async Task<List<AgreementAnalysisDetailRow>> GetDetailsAsync(OracleConnection con, int finalTier)
        {
            var list = new List<AgreementAnalysisDetailRow>();
            using var cmd = new OracleCommand("COMMDIV.GET_AGREEMENT_ANALYSIS_DETAILS", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };

            cmd.Parameters.Add("p_final_tier", OracleDbType.Int32).Value = finalTier;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                {
                    list.Add(new AgreementAnalysisDetailRow
                    {
                        AgrNo = S(rdr, "AGR_NO"),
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
                }
            }

            CheckOracleResult(cmd, "GET_AGREEMENT_ANALYSIS_DETAILS");
            return list;
        }

        private async Task<List<SelectListItem>> LoadAgreementsAsync()
        {
            var list = new List<SelectListItem>();
            using var con = new OracleConnection(_conn);
            await con.OpenAsync();
            using var cmd = new OracleCommand("COMMDIV.SP_GET_AGREEMENTS_LOOKUP", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                var agrNo = rdr.GetValue(0)?.ToString();
                var text = rdr.FieldCount > 1 ? rdr.GetValue(1)?.ToString() : "";
                list.Add(new SelectListItem($"{agrNo} - {text}", agrNo));
            }

            return list;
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

        private string S(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? "" : r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? 0 : Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private int I(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }
        private DateTime? DT(DbDataReader r, string col) { try { int o = r.GetOrdinal(col); return r.IsDBNull(o) ? (DateTime?)null : Convert.ToDateTime(r.GetValue(o)); } catch { return null; } }
    }
}
