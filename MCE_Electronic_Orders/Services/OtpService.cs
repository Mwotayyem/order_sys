using Microsoft.Extensions.Caching.Memory;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;

using Microsoft.Extensions.Configuration;

namespace MCE_Electronic_Orders.Services
{
    public class OtpService : IOtpService
    {
        private readonly IMemoryCache _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private const int OTP_LENGTH = 6;
        private const int OTP_EXPIRY_MINUTES = 5;
        private const int REQUEST_COOLDOWN_SECONDS = 60;
        private const int MAX_FAILED_ATTEMPTS = 3;
        private const int BLOCK_DURATION_MINUTES = 15;

        public OtpService(IMemoryCache cache, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _cache = cache;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public string GenerateOtp()
        {
            Random random = new Random();
            string otp = "";
            for (int i = 0; i < OTP_LENGTH; i++)
            {
                otp += random.Next(0, 10).ToString();
            }
            return otp;
        }

        public Task StoreOtpAsync(string userId, string otpCode)
        {
            var cacheKey = $"OTP_{userId}";
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(OTP_EXPIRY_MINUTES));

            _cache.Set(cacheKey, otpCode, cacheOptions);

            // تخزين وقت آخر طلب
            var lastRequestKey = $"OTP_LastRequest_{userId}";
            _cache.Set(lastRequestKey, DateTime.UtcNow, TimeSpan.FromMinutes(OTP_EXPIRY_MINUTES));

            return Task.CompletedTask;
        }

        public Task<bool> ValidateOtpAsync(string userId, string otpCode)
        {
            var cacheKey = $"OTP_{userId}";
            if (_cache.TryGetValue(cacheKey, out string storedOtp))
            {
                return Task.FromResult(storedOtp == otpCode);
            }
            return Task.FromResult(false);
        }

        public async Task<OtpSmsResult> SendOtpSmsAsync(string phoneNumber, string otpCode)
        {
            string currentStage = "التحقق من البيانات";
            
            try
            {
                // المرحلة 1: التحقق من البيانات
                if (string.IsNullOrEmpty(phoneNumber))
                {
                    return OtpSmsResult.CreateError(
                        currentStage,
                        "رقم الهاتف غير صالح",
                        "Phone number is null or empty"
                    );
                }

                if (string.IsNullOrEmpty(otpCode))
                {
                    return OtpSmsResult.CreateError(
                        currentStage,
                        "رمز OTP غير صالح",
                        "OTP code is null or empty"
                    );
                }

                // المرحلة 2: تكوين الطلب
                currentStage = "تكوين الطلب";
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(30); // تحديد مهلة زمنية
                
                var message = $"رمز التحقق الخاص بك لتغيير كلمة المرور: {otpCode}";
                
                // الحصول على الرابط من الإعدادات
                var baseUrl = _configuration["SmsSettings:ApiUrl"];
                if (string.IsNullOrEmpty(baseUrl))
                {
                    return OtpSmsResult.CreateError(
                        currentStage,
                        "خطأ في إعدادات النظام",
                        "SmsSettings:ApiUrl is missing or empty in appsettings.json"
                    );
                }
                
                var smsUrl = $"{baseUrl}?MobNo={phoneNumber}&Message={message}";
                
                var content = new StringContent("", System.Text.Encoding.UTF8, "application/json");

                // المرحلة 3: الاتصال بخادم SMS
                currentStage = "الاتصال بخادم SMS";
                HttpResponseMessage response;
                try
                {
                    response = await client.PostAsync(smsUrl, content);
                }
                catch (HttpRequestException httpEx)
                {
                    return OtpSmsResult.CreateError(
                        currentStage,
                        "فشل الاتصال بخادم SMS",
                        $"🔍 شرح الخطأ:\nلم يتمكن النظام من الوصول إلى خادم الرسائل. قد يكون الخادم متوقفاً عن العمل، أو يوجد مشكلة في الشبكة، أو أن الرابط غير صحيح.\n\n🔧 التفاصيل التقنية:\nHttpRequestException: {httpEx.Message}\nURL: {smsUrl}",
                        null
                    );
                }
                catch (TaskCanceledException timeoutEx)
                {
                    return OtpSmsResult.CreateError(
                        currentStage,
                        "انتهت مهلة الاتصال بخادم SMS (30 ثانية)",
                        $"🔍 شرح الخطأ:\nتأخر الخادم في الاستجابة لأكثر من 30 ثانية. هذا يعني عادةً أن الخادم يعمل ولكنه بطيء جداً، أو أن هناك جدار ناري (Firewall) يمنع الاستجابة، أو مشاكل في الشبكة تسبب بطء الاتصال.\n\n🔧 التفاصيل التقنية:\nTaskCanceledException: {timeoutEx.Message}\nURL: {smsUrl}",
                        null
                    );
                }

                // المرحلة 4: معالجة الاستجابة
                currentStage = "معالجة استجابة الخادم";
                var statusCode = (int)response.StatusCode;
                
                if (response.IsSuccessStatusCode)
                {
                    // قراءة محتوى الاستجابة للتحقق
                    var responseContent = await response.Content.ReadAsStringAsync();
                    
                    return OtpSmsResult.CreateSuccess();
                }
                else
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    
                    return OtpSmsResult.CreateError(
                        currentStage,
                        $"خادم SMS أرجع خطأ (HTTP {statusCode})",
                        $"🔍 شرح الخطأ:\nتم الاتصال بالخادم بنجاح، لكنه رفض الطلب. قد يكون السبب نقص صلاحيات، أو خطأ في البيانات المرسلة، أو مشكلة داخلية في خادم الرسائل.\n\n🔧 التفاصيل التقنية:\nStatus Code: {statusCode}\nResponse: {responseContent}\nURL: {smsUrl}",
                        statusCode
                    );
                }
            }
            catch (Exception ex)
            {
                return OtpSmsResult.CreateError(
                    currentStage,
                    "حدث خطأ غير متوقع",
                    $"🔍 شرح الخطأ:\nحدث خطأ غير متوقع في النظام أثناء معالجة الطلب.\n\n🔧 التفاصيل التقنية:\nException Type: {ex.GetType().Name}\nMessage: {ex.Message}\nStackTrace: {ex.StackTrace}",
                    null
                );
            }
        }

        public Task<bool> CanRequestNewOtpAsync(string userId)
        {
            var lastRequestKey = $"OTP_LastRequest_{userId}";
            if (_cache.TryGetValue(lastRequestKey, out DateTime lastRequest))
            {
                var timeSinceLastRequest = DateTime.UtcNow - lastRequest;
                return Task.FromResult(timeSinceLastRequest.TotalSeconds >= REQUEST_COOLDOWN_SECONDS);
            }
            return Task.FromResult(true);
        }

        public Task<int> GetFailedAttemptsAsync(string userId)
        {
            var failedAttemptsKey = $"OTP_FailedAttempts_{userId}";
            if (_cache.TryGetValue(failedAttemptsKey, out int attempts))
            {
                return Task.FromResult(attempts);
            }
            return Task.FromResult(0);
        }

        public Task IncrementFailedAttemptsAsync(string userId)
        {
            var failedAttemptsKey = $"OTP_FailedAttempts_{userId}";
            var currentAttempts = _cache.TryGetValue(failedAttemptsKey, out int attempts) ? attempts : 0;
            currentAttempts++;

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(BLOCK_DURATION_MINUTES));

            _cache.Set(failedAttemptsKey, currentAttempts, cacheOptions);

            // إذا وصل لأقصى عدد محاولات، نحظر المستخدم
            if (currentAttempts >= MAX_FAILED_ATTEMPTS)
            {
                var blockKey = $"OTP_Blocked_{userId}";
                _cache.Set(blockKey, true, TimeSpan.FromMinutes(BLOCK_DURATION_MINUTES));
            }

            return Task.CompletedTask;
        }

        public Task ResetFailedAttemptsAsync(string userId)
        {
            var failedAttemptsKey = $"OTP_FailedAttempts_{userId}";
            var blockKey = $"OTP_Blocked_{userId}";
            
            _cache.Remove(failedAttemptsKey);
            _cache.Remove(blockKey);

            return Task.CompletedTask;
        }

        public Task<bool> IsUserBlockedAsync(string userId)
        {
            var blockKey = $"OTP_Blocked_{userId}";
            return Task.FromResult(_cache.TryGetValue(blockKey, out bool _));
        }
    }
}
