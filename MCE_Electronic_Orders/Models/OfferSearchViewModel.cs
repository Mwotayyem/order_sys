using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using MCE_Electronic_Orders.Models;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCE_Electronic_Orders.ViewModels
{
    public class OfferSearchViewModel
    {
        [DisplayName("رقم العرض")]
        public decimal? OfferNo { get; set; }
        [DataType(DataType.Date)]
        public DateTime? OfferStartDate { get; set; }
        [DataType(DataType.Date)]
        public DateTime? OfferEndDate { get; set; }
        public decimal? OfferCode { get; set; }
        public decimal? OfferYear { get; set; }
        [NotMapped]
        public string OfferDesc { get; set; }
        [NotMapped]
        public string OfferDescription { get; set; } // وصف نوع العرض
      
        public List<OfferViewModel> Offers { get; set; }

        public List<SelectListItem> OfferCodes { get; set; } // قائمة منسدلة للعروض

        // Pagination properties
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages { get; set; }
    }


    public class OfferViewModel
    {
        public decimal? OfferNo { get; set; }
        public string OfferDesc { get; set; }
        public DateTime? OfferStartDate { get; set; }
        public DateTime? OfferEndDate { get; set; }
        public decimal? OfferCode { get; set; }
        public string OfferDescription { get; set; } // وصف نوع العرض
        public decimal? OfferYear { get; set; }
    }


}
