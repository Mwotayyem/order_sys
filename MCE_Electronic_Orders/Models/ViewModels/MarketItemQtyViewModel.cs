using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models.ViewModels
{
    public class MarketItemQtyViewModel
    {
        [Required(ErrorMessage = "يرجى اختيار السوق")]
        public int SelectedMarketId { get; set; }

        [Required(ErrorMessage = "يرجى إدخال رقم المادة")]
        public string ItemCode { get; set; }

        [Required(ErrorMessage = "يرجى إدخال الكمية الجديدة")]
        [Range(0, 1000, ErrorMessage = "الكمية يجب أن تكون بين 0 و 1000")]
        public int NewQuantity { get; set; }

        public List<SelectListItem> AvailableMarkets { get; set; } = new List<SelectListItem>();
    }
}
