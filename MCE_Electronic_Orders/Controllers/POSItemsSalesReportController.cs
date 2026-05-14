using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Microsoft.Extensions.Logging;
using MCE_Electronic_Orders.Auth;

namespace MCE_Electronic_Orders.Controllers
{
    public class POSItemsSalesReportController : MCEController
    {
        private readonly string _connectionString;
        private readonly ILogger<POSItemsSalesReportController> _logger;
        private readonly MarketHelper _marketHelper;

        public POSItemsSalesReportController(IConfiguration configuration, ILogger<POSItemsSalesReportController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
            _marketHelper = new MarketHelper(_connectionString, logger);
        }

        public async Task<IActionResult> Index()
        {
            var markets = await _marketHelper.GetMarketsAsync();
            ViewBag.Markets = markets;
            ViewBag.FromDate = DateTime.Now.AddDays(-30).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> GetPOSItemsSalesReport([FromBody] ReportQueryModel model)
        {
            try
            {
                // Validate inputs
                if (model == null || string.IsNullOrWhiteSpace(model.FromDate) || string.IsNullOrWhiteSpace(model.ToDate))
                {
                    return Json(new { success = false, message = "بيانات ناقصة أو غير صحيحة" });
                }

                _logger.LogInformation($"GetPOSItemsSalesReport called with: branchNo={model.BranchNo}, fromDate='{model.FromDate}', toDate='{model.ToDate}'");

                // تحويل التواريخ من MM/DD/YYYY إلى DD/MM/YYYY
                var fromDate = ConvertDateFormat(model.FromDate);
                var toDate = ConvertDateFormat(model.ToDate);

                var data = await ExecuteStoredProcedure(model.BranchNo, fromDate, toDate);

                return Json(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in GetPOSItemsSalesReport: {ex.Message}\nStackTrace: {ex.StackTrace}");
                return Json(new { success = false, message = $"خطأ في قاعدة البيانات: {ex.Message}" });
            }
        }

        private async Task<List<Dictionary<string, object>>> ExecuteStoredProcedure(int branchNo, string fromDate, string toDate)
        {
            var result = new List<Dictionary<string, object>>();

            try
            {
                using (OracleConnection conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (OracleCommand cmd = new OracleCommand("COMMDIV.SP_GET_TOP_SELLING_ITEMS", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // المعاملات الداخلة
                        cmd.Parameters.Add("P_CURYEAR", OracleDbType.Int32).Value = 0; // غير مستخدم الآن
                        cmd.Parameters.Add("P_BRANCHNO", OracleDbType.Int32).Value = branchNo;
                        cmd.Parameters.Add("P_FROM_DATE", OracleDbType.Varchar2).Value = fromDate;
                        cmd.Parameters.Add("P_TO_DATE", OracleDbType.Varchar2).Value = toDate;

                        // المعامل الخارج (SYS_REFCURSOR)
                        cmd.Parameters.Add("P_RESULT", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        using (OracleDataReader reader = (OracleDataReader)await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                }
                                result.Add(row);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Database query error: {ex.Message}");
                throw;
            }

            return result;
        }

        private string ConvertDateFormat(string dateString)
        {
            try
            {
                // تحويل من MM/DD/YYYY إلى DD/MM/YYYY
                if (string.IsNullOrWhiteSpace(dateString))
                    return dateString;

                var parts = dateString.Split('/');
                if (parts.Length == 3)
                {
                    var month = parts[0].PadLeft(2, '0');
                    var day = parts[1].PadLeft(2, '0');
                    var year = parts[2];
                    var convertedDate = $"{day}/{month}/{year}";
                    _logger.LogInformation($"Date converted: {dateString} -> {convertedDate}");
                    return convertedDate;
                }
                return dateString;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Error converting date format: {ex.Message}");
                return dateString;
            }
        }

        [HttpPost]
        public async Task<IActionResult> GetTopOnlineItems([FromBody] TopOnlineQueryModel model)
        {
            try
            {
                if (model == null || string.IsNullOrWhiteSpace(model.FromDate) || string.IsNullOrWhiteSpace(model.ToDate))
                {
                    return Json(new { success = false, message = "التواريخ غير صحيحة" });
                }

                _logger.LogInformation($"GetTopOnlineItems (GET_ONLINE_SALES_DATA) called with: fromDate={model.FromDate}, toDate={model.ToDate}");

                // تحويل التواريخ
                var fromDate = ConvertDateFormat(model.FromDate);
                var toDate = ConvertDateFormat(model.ToDate);

                var data = await ExecuteOnlineStoredProcedure(fromDate, toDate);

                return Json(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in GetTopOnlineItems: {ex.Message}\nStackTrace: {ex.StackTrace}");
                return Json(new { success = false, message = $"خطأ في قاعدة البيانات: {ex.Message}" });
            }
        }

        private async Task<List<Dictionary<string, object>>> ExecuteOnlineStoredProcedure(string fromDate, string toDate)
        {
            var result = new List<Dictionary<string, object>>();

            try
            {
                using (OracleConnection conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (OracleCommand cmd = new OracleCommand("COMMDIV.GET_ONLINE_SALES_DATA", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_FROM_DATE", OracleDbType.Date).Value = DateTime.ParseExact(fromDate, "dd/MM/yyyy", null);
                        cmd.Parameters.Add("P_TO_DATE", OracleDbType.Date).Value = DateTime.ParseExact(toDate, "dd/MM/yyyy", null);
                        cmd.Parameters.Add("P_RESULT", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        using (OracleDataReader reader = (OracleDataReader)await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var row = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    string colName = reader.GetName(i);
                                    // التعامل مع الأسماء المتكررة من الـ Join
                                    if (row.ContainsKey(colName))
                                    {
                                        colName = colName + "_REFUND";
                                    }
                                    row[colName] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                }
                                result.Add(row);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Database query error in ExecuteOnlineStoredProcedure: {ex.Message}");
                throw;
            }

            return result;
        }
    }

    public class TopOnlineQueryModel
    {
        public string FromDate { get; set; }
        public string ToDate { get; set; }
    }

    public class ReportQueryModel
    {
        public int BranchNo { get; set; }
        public int Year { get; set; }
        public string FromDate { get; set; }
        public string ToDate { get; set; }
    }
}