using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oracle.ManagedDataAccess.Client;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class AiController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public AiController(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [RequestSizeLimit(52428800)] // Limit upload size to 50 MB
        public async Task<IActionResult> AnalyzeImage(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return Json(new { success = false, error = "الرجاء اختيار صورة صالحة للتحليل." });
            }

            // Verify if the uploaded file is indeed an image
            var extension = Path.GetExtension(imageFile.FileName).ToLower();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png" && extension != ".webp" && extension != ".gif")
            {
                return Json(new { success = false, error = "نوع الملف غير مدعوم. يرجى اختيار ملف صورة (JPG, PNG, WEBP, GIF)." });
            }

            try
            {
                // Get API key from appsettings.json
                string apiKey = _configuration["GeminiSettings:ApiKey"];
                if (string.IsNullOrEmpty(apiKey))
                {
                    // Fallback to environment variable
                    apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
                }

                if (string.IsNullOrEmpty(apiKey))
                {
                    return Json(new 
                    { 
                        success = false, 
                        error = "يرجى تهيئة مفتاح API الخاص بـ Gemini في ملف appsettings.json أولاً (GeminiSettings:ApiKey)." 
                    });
                }

                // Convert image to base64
                string base64Image;
                using (var ms = new MemoryStream())
                {
                    await imageFile.CopyToAsync(ms);
                    var fileBytes = ms.ToArray();
                    base64Image = Convert.ToBase64String(fileBytes);
                }

                // Get Mime Type
                string mimeType = imageFile.ContentType;
                if (string.IsNullOrEmpty(mimeType))
                {
                    mimeType = "image/jpeg";
                }

                // Construct Gemini payload
                var payload = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new object[]
                            {
                                new
                                {
                                    text = "Analyze the image. If it is a product ad, flyer, menu, price tag, or commercial post, extract the product information and format it clearly in Arabic with bold markdown headers. Focus heavily on and structure the output exactly as follows:\n\n### اسم المنتج:\n[اسم المنتج هنا]\n\n### السعر:\n[السعر هنا]\n\n### الحجم أو الوزن (إن وجد):\n[الحجم/الوزن هنا أو 'غير متوفر']\n\n### تفاصيل إضافية:\n[وصف إضافي، مكونات، عروض ترويجية، أو نصوص أخرى مكتوبة بالصورة]\n\nIf the image is not a commercial product or ad, transcribe the text or summarize its contents clearly in Arabic using bold headers."
                                },
                                new
                                {
                                    inlineData = new
                                    {
                                        mimeType = mimeType,
                                        data = base64Image
                                    }
                                }
                            }
                        }
                    }
                };

                var jsonPayload = JsonConvert.SerializeObject(payload);

                // Call Gemini API
                var client = _httpClientFactory.CreateClient();
                // Gemini API URL for gemini-2.5-flash
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

                var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json")
                };

                var response = await client.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    // Extract error details if possible
                    string errMsg = "حدث خطأ أثناء التواصل مع خادم الذكاء الاصطناعي.";
                    try
                    {
                        var errObj = JObject.Parse(responseContent);
                        var serverError = errObj["error"]?["message"]?.ToString();
                        if (!string.IsNullOrEmpty(serverError))
                        {
                            errMsg = $"{errMsg} التفاصيل: {serverError}";
                        }
                    }
                    catch { }

                    return Json(new { success = false, error = errMsg });
                }

                // Parse the response
                var resObj = JObject.Parse(responseContent);
                var textResult = resObj["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();

                if (string.IsNullOrEmpty(textResult))
                {
                    return Json(new { success = false, error = "لم يتمكن الذكاء الاصطناعي من تحليل الصورة أو إرجاع نتيجة." });
                }

                return Json(new { success = true, text = textResult });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = $"حدث خطأ غير متوقع: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════
        // مقارنة المواد: يستقبل أسماء المنتجات المستخرجة من الصورة
        // ويبحث عنها في قاعدة البيانات ثم يُعيد نتائج المقارنة
        // ════════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> CompareItems([FromBody] CompareItemsRequest request)
        {
            if (request == null || request.Items == null || request.Items.Count == 0)
                return Json(new { success = false, error = "لا توجد مواد لمقارنتها. يرجى تحليل صورة منتج أولاً." });

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");

                if (string.IsNullOrEmpty(connectionString))
                    return Json(new { success = false, error = "لم يتم تهيئة الاتصال بقاعدة البيانات." });

                var results = new List<object>();

                using (var connection = new OracleConnection(connectionString))
                {
                    await connection.OpenAsync();

                    foreach (var item in request.Items)
                    {
                        if (string.IsNullOrWhiteSpace(item.Name))
                            continue;

                        string originalName = item.Name.Trim();
                        string searchName = originalName;

                        var dbResults = new List<object>();

                        for (int attempt = 0; attempt < 2; attempt++)
                        {
                            dbResults.Clear();

                            string sql = @"
                        SELECT I.FULL_NAME, IP.ITEM_SALE_PRICE
                        FROM COMMDIV.ITEMS I 
                        JOIN COMMDIV.ITEM_PRICE IP 
                            ON I.ITEM_CODE = IP.ITEM_CODE
                        WHERE (' ' || I.FULL_NAME || ' ') 
                              LIKE '%' || ' ' || :p_name || ' ' || '%'
                        AND ITEM_PRICE_TYPE <> 8";

                            using (var cmd = new OracleCommand(sql, connection))
                            {
                                cmd.Parameters.Add(new OracleParameter("p_name", searchName));

                                using (var reader = await cmd.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        dbResults.Add(new
                                        {
                                            fullName = reader["FULL_NAME"]?.ToString() ?? "-",
                                            salePrice = reader["ITEM_SALE_PRICE"]?.ToString() ?? "-"
                                        });
                                    }
                                }
                            }

                            // إذا وجد نتائج → وقف
                            if (dbResults.Count > 0)
                                break;

                            // fallback: جرّب أول كلمة فقط
                            if (attempt == 0)
                            {
                                var parts = originalName
                                    .Split(' ', StringSplitOptions.RemoveEmptyEntries);

                                searchName = parts.Length > 0 ? parts[0] : originalName;
                            }
                        }

                        results.Add(new
                        {
                            imageName = item.Name,
                            imagePrice = item.Price ?? "غير محدد",
                            imageSize = item.Size ?? "غير محدد",
                            dbResults = dbResults
                        });
                    }
                }

                return Json(new { success = true, results = results });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, error = $"خطأ في قاعدة البيانات: {ex.Message}" });
            }
        }
    }

    // ════════ نماذج الطلبات ════════
    public class CompareItemsRequest
    {
        public List<ItemInfo> Items { get; set; }
    }

    public class ItemInfo
    {
        public string Name  { get; set; }
        public string Price { get; set; }
        public string Size  { get; set; }
    }
}
