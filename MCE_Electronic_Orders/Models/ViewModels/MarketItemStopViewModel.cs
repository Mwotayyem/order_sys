using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models.ViewModels
{
    public class MarketItemStopViewModel
    {
        [Required(ErrorMessage = "يرجى اختيار سوق واحد على الأقل")]
        public List<int> SelectedMarketIds { get; set; } = new List<int>();

        [Required(ErrorMessage = "يرجى إدخال رقم المادة")]
        public string ItemCode { get; set; }

        public List<SelectListItem> AvailableMarkets { get; set; } = new List<SelectListItem>();

        // For display after searching
        public List<MarketStatusInfo> MarketStatuses { get; set; } = new List<MarketStatusInfo>();
        
        public bool StatusLoaded { get; set; }

        // Keep these for backward compatibility or individual toggle if needed
        public int SelectedMarketId { get; set; }
        public int CurrentStatus { get; set; }
    }

    public class MarketStatusInfo
    {
        public int MarketId { get; set; }
        public string MarketName { get; set; }
        public int Status { get; set; } // 0 = Active, 1 = Stopped
        public bool Success { get; set; }
        public string Message { get; set; }
    }
}
