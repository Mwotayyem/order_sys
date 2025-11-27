using Microsoft.Extensions.Caching.Memory;
using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Services
{
    public class OtpService : IOtpService
    {
        private readonly IMemoryCache _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private const int OTP_LENGTH = 6;
        private const int OTP_EXPIRY_MINUTES = 5;
        private const int REQUEST_COOLDOWN_SECONDS = 60;
        private const int MAX_FAILED_ATTEMPTS = 3;
        private const int BLOCK_DURATION_MINUTES = 15;

        public OtpService(IMemoryCache cache, IHttpClientFactory httpClientFactory)
        {
            _cache = cache;
            _httpClientFactory = httpClientFactory;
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

        public async Task<bool> SendOtpSmsAsync(string phoneNumber, string otpCode)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var message = $"رمز التحقق الخاص بك لتغيير كلمة المرور: {otpCode}";
                
                var content = new StringContent("", System.Text.Encoding.UTF8, "application/json");
                var response = await client.PostAsync(
                    $"http://192.168.30.80:82/SendSMS?MobNo={phoneNumber}&Message={message}", 
                    content
                );
                
                return response.StatusCode == System.Net.HttpStatusCode.OK;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في إرسال SMS: {ex.Message}");
                return false;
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
