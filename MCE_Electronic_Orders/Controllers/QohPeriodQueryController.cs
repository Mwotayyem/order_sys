using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models.BossScreens;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "boss_screens,admin")]
    public class QohPeriodQueryController : Controller
    {
        private readonly string _conn;
        public QohPeriodQueryController(IConfiguration cfg) => _conn = cfg.GetConnectionString("DefaultConnection");

        public class QohDetailsRequest
        {
            public int QohNo { get; set; }
            public int QohYear { get; set; }
        }

        public IActionResult Index()
        {
            return View(new QohPeriodQueryViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(QohPeriodQueryViewModel vm)
        {
            try
            {
                vm.MasterRows = await GetQohMasterAsync(vm.FilterQohNo, vm.FilterQohYear);

                if (vm.FilterQohNo.HasValue && vm.FilterQohYear.HasValue)
                    vm.DetailRows = await GetQohInitiationAsync(vm.FilterQohNo.Value, vm.FilterQohYear.Value);
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetQohInitiation([FromBody] QohDetailsRequest req)
        {
            try
            {
                if (req == null || req.QohNo <= 0 || req.QohYear <= 0)
                    return Json(new { success = false, message = "طلب التفاصيل غير صالح" });

                var rows = await GetQohInitiationAsync(req.QohNo, req.QohYear);
                return Json(new { success = true, rows });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        private async Task<List<QohMasterRow>> GetQohMasterAsync(int? qohNo, int? qohYear)
        {
            var list = new List<QohMasterRow>();

            using var con = new OracleConnection(_conn);
            await con.OpenAsync();

            using var cmd = new OracleCommand("COMMDIV.GET_QOH_MASTER", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };

            cmd.Parameters.Add("p_qoh_no", OracleDbType.Int32).Value = qohNo.HasValue ? (object)qohNo.Value : DBNull.Value;
            cmd.Parameters.Add("p_qoh_year", OracleDbType.Int32).Value = qohYear.HasValue ? (object)qohYear.Value : DBNull.Value;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                {
                    var activeDate = S(rdr, "QOH_ACTIVE_DATE");
                    var initiationDate = S(rdr, "QOH_INITATION_DATE");
                    var rawPeriod = D(rdr, "QOH_PERIOD");

                    list.Add(new QohMasterRow
                    {
                        QohNo = I(rdr, "QOH_NO"),
                        QohYear = I(rdr, "QOH_YEAR"),
                        QohFlag = I(rdr, "QOH_FLAG"),
                        QohType = I(rdr, "QOH_TYPE"),
                        StatusDesc = S(rdr, "STATUS_DESC"),
                        QohDesc = S(rdr, "QOH_DESC"),
                        QohActiveDate = activeDate,
                        QohInitiationDate = initiationDate,
                        QohItemCnt = I(rdr, "QOH_ITEM_CNT"),
                        QohPeriod = CalculateQohPeriodMonths(activeDate, initiationDate, rawPeriod),
                        FollowUp = S(rdr, "FOLLOW_UP")
                    });
                }
            }

            CheckOracleResult(cmd, "GET_QOH_MASTER");
            return list;
        }

        private async Task<List<QohInitiationRow>> GetQohInitiationAsync(int qohNo, int qohYear)
        {
            var list = new List<QohInitiationRow>();

            using var con = new OracleConnection(_conn);
            await con.OpenAsync();

            using var cmd = new OracleCommand("COMMDIV.GET_QOH_INITATION", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };

            cmd.Parameters.Add("p_qoh_no", OracleDbType.Int32).Value = qohNo;
            cmd.Parameters.Add("p_qoh_year", OracleDbType.Int32).Value = qohYear;
            cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_result", OracleDbType.Int32).Direction = ParameterDirection.Output;
            cmd.Parameters.Add("p_msg", OracleDbType.Varchar2, 4000).Direction = ParameterDirection.Output;

            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                while (await rdr.ReadAsync())
                {
                    list.Add(new QohInitiationRow
                    {
                        QohNo = I(rdr, "QOH_NO"),
                        QohYear = I(rdr, "QOH_YEAR"),
                        QohItemNo = S(rdr, "QOH_ITEM_NO"),
                        ItemName = S(rdr, "ITEM_NAME"),
                        QohItemPrice = D(rdr, "QOH_ITEM_PRICE"),
                        ItemCurrPrice = D(rdr, "ITEM_CURR_PRICE"),
                        QohItemQty = D(rdr, "QOH_ITEM_QTY"),
                        QohCompany = I(rdr, "QOH_COMPANY"),
                        CompName = S(rdr, "COMP_NAME"),
                        PriceDiff = D(rdr, "PRICE_DIFF")
                    });
                }
            }

            CheckOracleResult(cmd, "GET_QOH_INITATION");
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

        private string S(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? "" : r.GetValue(o)?.ToString(); } catch { return ""; } }
        private decimal D(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToDecimal(r.GetValue(o)); } catch { return 0; } }
        private int I(DbDataReader r, string c) { try { int o = r.GetOrdinal(c); return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o)); } catch { return 0; } }

        private decimal CalculateQohPeriodMonths(string activeDateText, string initiationDateText, decimal rawPeriodDays)
        {
            var activeDate = ParseQohDate(activeDateText);
            var initiationDate = ParseQohDate(initiationDateText);

            if (activeDate.HasValue && initiationDate.HasValue)
            {
                var days = (decimal)(initiationDate.Value - activeDate.Value).TotalDays;
                return days <= 0 ? 0 : Math.Round(days / 30m, 2);
            }

            return rawPeriodDays <= 0 ? 0 : Math.Round(rawPeriodDays / 30m, 2);
        }

        private DateTime? ParseQohDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            string[] formats =
            {
                "dd/MM/yyyy HH:mm",
                "dd/MM/yyyy H:mm",
                "dd/MM/yyyy",
                "yyyy/MM/dd HH:mm",
                "yyyy/MM/dd H:mm",
                "yyyy/MM/dd"
            };

            if (DateTime.TryParseExact(value.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exactDate))
                return exactDate;

            if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                return parsedDate;

            return null;
        }
    }
}
