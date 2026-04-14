using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders;

using System.Net.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using Oracle.ManagedDataAccess.Client;

namespace MCE_Electronic_Orders.Controllers
{

    [Authorize(Roles = "admin")]

    public class ApiExportController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ApiExportController> _logger;

        public ApiExportController(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<ApiExportController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new ApiExportModel
            {
                StartDate = DateTime.Now,
                EndDate = DateTime.Now
            };

            // Populate Markets
            string connString = _configuration.GetConnectionString("DefaultConnection");
            var marketHelper = new MarketHelper(connString, _logger);
            model.Markets = await marketHelper.GetMarketsAsync();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SendToApi(ApiExportModel model)
        {
            // Re-populate markets if valid fails
            string connString = _configuration.GetConnectionString("DefaultConnection");
            if (!ModelState.IsValid)
            {
                var marketHelper = new MarketHelper(connString, _logger);
                model.Markets = await marketHelper.GetMarketsAsync();
                return View("Index", model);
            }

            try
            {
                // Check if at least one market is selected
                if (model.SelectedMarkets == null || model.SelectedMarkets.Count == 0)
                {
                    TempData["Message"] = "⚠️ يرجى اختيار سوق واحد على الأقل";
                    TempData["MessageType"] = "warning";
                    return RedirectToAction("Index");
                }

                model.ReportData = new DataTable();
                string startDateStr = model.StartDate.ToString("MM/dd/yyyy");
                string endDateStr = model.EndDate.ToString("MM/dd/yyyy");

                int successCount = 0;
                int failCount = 0;
                List<string> errorMessages = new List<string>();

                using (var conn = new OracleConnection(connString))
                {
                    await conn.OpenAsync();

                    foreach (var branchNo in model.SelectedMarkets)
                    {
                        try
                        {
                            using (var cmd = new OracleCommand("COMMDIV.PRO_market_description", conn))
                            {
                                cmd.CommandType = CommandType.StoredProcedure;
                                cmd.Parameters.Add("p_branchno", OracleDbType.Int32).Value = branchNo;
                                cmd.Parameters.Add("p_from_date", OracleDbType.Varchar2).Value = startDateStr;
                                cmd.Parameters.Add("p_to_date", OracleDbType.Varchar2).Value = endDateStr;
                                cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                                using (var da = new OracleDataAdapter(cmd))
                                {
                                    DataTable dtBranch = new DataTable();
                                    da.Fill(dtBranch);

                                    if (model.ReportData.Columns.Count == 0 && dtBranch.Columns.Count > 0)
                                    {
                                        model.ReportData = dtBranch.Clone();
                                    }

                                    foreach (DataRow row in dtBranch.Rows)
                                    {
                                        model.ReportData.ImportRow(row);
                                    }

                                    successCount++;
                                    _logger.LogInformation($"✅ نجح استرجاع البيانات للسوق {branchNo}: {dtBranch.Rows.Count} سجل");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            failCount++;
                            errorMessages.Add($"الفرع {branchNo}: {ex.Message}");
                            _logger.LogError($"❌ خطأ في استرجاع البيانات للفرع {branchNo}: {ex.Message}");
                        }
                    }
                }

                // Build summary message
                string message = "ملخص الاسترجاع:<br>";
                message += $"نجح: {successCount} سوق<br>";
                if (failCount > 0)
                {
                    message += $"فشل: {failCount} سوق<br>";
                    message += $"التفاصيل: {string.Join(", ", errorMessages)}<br>";
                }
                message += $"إجمالي السجلات: {model.ReportData.Rows.Count}<br>";
                message += $"الفترة: من {startDateStr} إلى {endDateStr}";

                TempData["Message"] = message;
                TempData["MessageType"] = failCount == 0 ? "success" : "warning";

                // Repopulate Markets list for the view
                var marketHelperObj = new MarketHelper(connString, _logger);
                model.Markets = await marketHelperObj.GetMarketsAsync();

                return View("Index", model);
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"حدث خطأ عام: {ex.Message}";
                TempData["MessageType"] = "error";
                _logger.LogError($"❌ خطأ عام في SendToApi: {ex.Message}");

                // Repopulate Markets list for the view on crash
                var marketHelperObj = new MarketHelper(connString, _logger);
                model.Markets = await marketHelperObj.GetMarketsAsync();
                return View("Index", model);
            }
        }
    }
}
