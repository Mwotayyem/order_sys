using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Microsoft.Extensions.Logging;
using MCE_Electronic_Orders.Auth;
using Microsoft.AspNetCore.Authorization;
using Oracle.ManagedDataAccess.Types;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "top_selling_items_report,admin")]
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
            ViewBag.CurrentYear = DateTime.Now.Year;
            ViewBag.FromDate = DateTime.Now.AddDays(-30).ToString("dd/MM/yyyy");  // غيّر من MM/dd/yyyy
            ViewBag.ToDate = DateTime.Now.ToString("dd/MM/yyyy");  // غيّر من MM/dd/yyyy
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

                _logger.LogInformation($"GetPOSItemsSalesReport called with: branchNo={model.BranchNo}, year={model.Year}, fromDate='{model.FromDate}', toDate='{model.ToDate}'");

                // استدعاء الـ Stored Procedure
                var data = await ExecuteStoredProcedure("SP_GET_TOP_SELLING_ITEMS", new Dictionary<string, object>
                {
                    { "P_CURYEAR", model.Year },
                    { "P_BRANCHNO", model.BranchNo },
                    { "P_FROM_DATE", ConvertDateFormat(model.FromDate) },
                    { "P_TO_DATE", ConvertDateFormat(model.ToDate) }
                });

                return Json(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in GetPOSItemsSalesReport: {ex.Message}\nStackTrace: {ex.StackTrace}");
                return Json(new { success = false, message = $"خطأ في قاعدة البيانات: {ex.Message}" });
            }
        }

        private async Task<List<Dictionary<string, object>>> ExecuteStoredProcedure(string procedureName, Dictionary<string, object> parameters)
        {
            var result = new List<Dictionary<string, object>>();

            try
            {
                using (OracleConnection conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (OracleCommand cmd = new OracleCommand(procedureName, conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // إضافة المعاملات
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.Add(new OracleParameter(param.Key, param.Value ?? DBNull.Value));
                        }

                        // إضافة معامل الإخراج (Cursor)
                        OracleParameter cursorParam = new OracleParameter("P_RESULT", OracleDbType.RefCursor);
                        cursorParam.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(cursorParam);

                        await cmd.ExecuteNonQueryAsync();

                        // قراءة البيانات من الـ Cursor
                        using (OracleDataReader reader = ((OracleRefCursor)cursorParam.Value).GetDataReader())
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
                _logger.LogError($"Stored procedure execution error: {ex.Message}");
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
                    var month = parts[0];
                    var day = parts[1];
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
    }

    public class ReportQueryModel
    {
        public int BranchNo { get; set; }
        public int Year { get; set; }
        public string FromDate { get; set; }
        public string ToDate { get; set; }
    }
}
