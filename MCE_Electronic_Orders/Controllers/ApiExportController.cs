using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MCE_Electronic_Orders.Models;

using System.Net.Http;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{

    [Authorize(Roles = "admin")]

    public class ApiExportController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ApiExportController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var model = new ApiExportModel
            {
                StartDate = DateTime.Now,
                EndDate = DateTime.Now,
                Year = DateTime.Now.Year
                // BranchNo can be set here if we have access to current user's branch
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SendToApi(ApiExportModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                
                // Construct URL with Query Parameters
                string baseUrl = "http://192.168.70.70:88/api/posdata/export"; 
                string startDateStr = model.StartDate.ToString("MM/dd/yyyy");
                string endDateStr = model.EndDate.ToString("MM/dd/yyyy");
                
                string apiUrl = $"{baseUrl}?startDate={startDateStr}&endDate={endDateStr}&branchNo={model.BranchNo}&curYear={model.Year}";

                // Sending empty content as parameters are in URL, assuming POST based on previous context. 
                // If GET was intended, we would use GetAsync, but "sending data" usually implies POST.
                // Given the URL structure, query params are critical.
                var content = new StringContent("", System.Text.Encoding.UTF8, "application/json");

                var response = await client.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    TempData["Message"] = $"✅ تم إرسال البيانات بنجاح: الفرع {model.BranchNo}, السنة {model.Year}, من {startDateStr} إلى {endDateStr}";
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
