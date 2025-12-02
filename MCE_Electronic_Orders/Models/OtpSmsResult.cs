namespace MCE_Electronic_Orders.Models
{
    public class OtpSmsResult
    {
        public bool Success { get; set; }
        public string Stage { get; set; }  // المرحلة: "تكوين الطلب", "الاتصال بالخادم", "إرسال الرسالة"
        public string ErrorMessage { get; set; }
        public string TechnicalDetails { get; set; }  // تفاصيل تقنية للمطورين
        public int? HttpStatusCode { get; set; }

        public static OtpSmsResult CreateSuccess()
        {
            return new OtpSmsResult
            {
                Success = true,
                Stage = "مكتمل",
                ErrorMessage = null,
                TechnicalDetails = null,
                HttpStatusCode = 200
            };
        }

        public static OtpSmsResult CreateError(string stage, string errorMessage, string technicalDetails = null, int? httpStatusCode = null)
        {
            return new OtpSmsResult
            {
                Success = false,
                Stage = stage,
                ErrorMessage = errorMessage,
                TechnicalDetails = technicalDetails,
                HttpStatusCode = httpStatusCode
            };
        }
    }
}
