using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class ImageProcessResult
    {
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public int SkippedCount { get; set; } // عدد الصور المتخطاة (الموجودة مسبقاً)
        public List<string> FailedImages { get; set; } = new();
        public List<string> SkippedImages { get; set; } = new(); // قائمة الصور المتخطاة
    }
    
}
