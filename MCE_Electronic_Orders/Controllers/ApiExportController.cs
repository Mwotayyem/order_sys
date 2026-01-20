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
                EndDate = DateTime.Now,
                Year = DateTime.Now.Year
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
            if (!ModelState.IsValid)
            {
                string connString = _configuration.GetConnectionString("DefaultConnection");
                var marketHelper = new MarketHelper(connString, _logger);
                model.Markets = await marketHelper.GetMarketsAsync();
                return View("Index", model);
            }

            try
            {
                List<int> marketsToProcess = new List<int>();

                // Determine which markets to send to
                if (model.SendToAllMarkets)
                {
                    // Get all market IDs
                    string connString = _configuration.GetConnectionString("DefaultConnection");
                    var marketHelper = new MarketHelper(connString, _logger);
                    var allMarkets = await marketHelper.GetMarketsAsync();
                    marketsToProcess = allMarkets.Select(m => int.Parse(m.Value)).ToList();
                }
                else
                {
                    if (model.SelectedMarkets == null || model.SelectedMarkets.Count == 0)
                    {
                        TempData["Message"] = "⚠️ يرجى اختيار سوق واحد على الأقل";
                        TempData["MessageType"] = "warning";
                        return RedirectToAction("Index");
                    }
                    marketsToProcess = model.SelectedMarkets;
                }

                var client = _httpClientFactory.CreateClient();
                string baseUrl = $"{_configuration["ApiSettings:erpBaseUrl"]}/posdata/export";
                string startDateStr = model.StartDate.ToString("MM/dd/yyyy");
                string endDateStr = model.EndDate.ToString("MM/dd/yyyy");

                int successCount = 0;
                int failCount = 0;
                int totalRecords = 0;
                List<string> errorMessages = new List<string>();

                // Loop through each market and send data
                foreach (var branchNo in marketsToProcess)
                {
                    try
                    {
                        string apiUrl = $"{baseUrl}?startDate={startDateStr}&endDate={endDateStr}&branchNo={branchNo}&curYear={model.Year}";
                        var response = await client.GetAsync(apiUrl);

                        if (response.IsSuccessStatusCode)
                        {
                            var responseContent = await response.Content.ReadAsStringAsync();
                            var result = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(responseContent);

                            int recordCount = int.Parse(result["recordCount"] ?? "0");
                            totalRecords += recordCount;
                            successCount++;

                            _logger.LogInformation($"✅ نجح إرسال البيانات للفرع {branchNo}: {recordCount} سجل");
                        }
                        else
                        {
                            failCount++;
                            errorMessages.Add($"الفرع {branchNo}: {response.StatusCode}");
                            _logger.LogError($"❌ فشل إرسال البيانات للفرع {branchNo}: {response.StatusCode}");
                        }
                    }
                    catch (Exception ex)
                    {
                        failCount++;
                        errorMessages.Add($"الفرع {branchNo}: {ex.Message}");
                        _logger.LogError($"❌ خطأ في إرسال البيانات للفرع {branchNo}: {ex.Message}");
                    }
                }

                // Build summary message
                string message = $"📊 ملخص الإرسال:\n";
                message += $"✅ نجح: {successCount} سوق\n";
                if (failCount > 0)
                {
                    message += $"❌ فشل: {failCount} سوق\n";
                    message += $"التفاصيل: {string.Join(", ", errorMessages)}";
                }
                message += $"\n📈 إجمالي السجلات: {totalRecords}";
                message += $"\n📅 الفترة: من {startDateStr} إلى {endDateStr}";

                TempData["Message"] = message;
                TempData["MessageType"] = failCount == 0 ? "success" : "warning";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"❌ حدث خطأ أثناء الاتصال بالخادم: {ex.Message}";
                TempData["MessageType"] = "error";
                _logger.LogError($"❌ خطأ عام في SendToApi: {ex.Message}");
            }

            return RedirectToAction("Index");
        }
    }
}
