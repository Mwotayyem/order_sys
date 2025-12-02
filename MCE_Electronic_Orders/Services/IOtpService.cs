using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;

namespace MCE_Electronic_Orders.Services
{
    public interface IOtpService
    {
        /// <summary>
        /// توليد رمز OTP عشوائي
        /// </summary>
        string GenerateOtp();

        /// <summary>
        /// تخزين OTP للمستخدم
        /// </summary>
        Task StoreOtpAsync(string userId, string otpCode);

        /// <summary>
        /// التحقق من صحة OTP
        /// </summary>
        Task<bool> ValidateOtpAsync(string userId, string otpCode);

        /// <summary>
        /// إرسال OTP عبر SMS مع تتبع مفصل للأخطاء
        /// </summary>
        Task<OtpSmsResult> SendOtpSmsAsync(string phoneNumber, string otpCode);

        /// <summary>
        /// التحقق من إمكانية طلب OTP جديد (منع الطلبات المتكررة)
        /// </summary>
        Task<bool> CanRequestNewOtpAsync(string userId);

        /// <summary>
        /// الحصول على عدد المحاولات الفاشلة
        /// </summary>
        Task<int> GetFailedAttemptsAsync(string userId);

        /// <summary>
        /// زيادة عدد المحاولات الفاشلة
        /// </summary>
        Task IncrementFailedAttemptsAsync(string userId);

        /// <summary>
        /// إعادة تعيين المحاولات الفاشلة
        /// </summary>
        Task ResetFailedAttemptsAsync(string userId);

        /// <summary>
        /// التحقق من حظر المستخدم
        /// </summary>
        Task<bool> IsUserBlockedAsync(string userId);
    }
}
