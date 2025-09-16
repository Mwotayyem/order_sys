using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class ImageProcessResult
    {
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public List<string> FailedImages { get; set; } = new();
    }
    
}
