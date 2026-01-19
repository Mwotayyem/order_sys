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
                var client = _httpClientFactory.CreateClient();

                // Construct URL with Query Parameters
                string baseUrl = $"{_configuration["ApiSettings:erpBaseUrl"]}/posdata/export";
                string startDateStr = model.StartDate.ToString("MM/dd/yyyy");
                string endDateStr = model.EndDate.ToString("MM/dd/yyyy");

                // Logic: If BranchNo is selected, send it. If null, send "null" string or empty?
                // User said: "send null". In query string, usually omitting it or sending empty means null.
                // Or explicit "null". I'll try sending empty if null.

                string branchParam = model.BranchNo.HasValue ? model.BranchNo.Value.ToString() : "null";

                string apiUrl = $"{baseUrl}?startDate={startDateStr}&endDate={endDateStr}&branchNo={branchParam}&curYear={model.Year}";

                // Sending empty content as parameters are in URL, assuming POST based on previous context. 
                // If GET was intended, we would use GetAsync, but "sending data" usually implies POST.
                // Given the URL structure, query params are critical.
                // User switched to GetAsync in previous step manually? No, they modified to GetAsync in step 514.
                // Checking diff 514: "var response = await client.GetAsync(apiUrl);"
                // So I must use GetAsync.

                var response = await client.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    var x = await response.Content.ReadAsStringAsync();

                    var y = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(x);

                    if (y["recordCount"] == "0")
                        TempData["Message"] = $"✅ تم إرسال البيانات بنجاح: الفرع {branchParam}, السنة {model.Year}, من {startDateStr} إلى {endDateStr} بعدد {y["recordCount"]}";
                    else
                        TempData["Message"] = $"✅ تم إرسال البيانات بنجاح: الفرع {branchParam}, السنة {model.Year}, من {startDateStr} إلى {endDateStr} بعدد {y["recordCount"]}";
                    TempData["MessageType"] = "success";
                }
                else
                {
                    TempData["Message"] = $"❌ فشل الإرسال. رمز الخطأ: {response.StatusCode} - {response.ReasonPhrase}";
                    TempData["MessageType"] = "error";
                }
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"❌ حدث خطأ أثناء الاتصال بالخادم: {ex.Message}";
                TempData["MessageType"] = "error";
            }

            return RedirectToAction("Index");
        }
    }
}
