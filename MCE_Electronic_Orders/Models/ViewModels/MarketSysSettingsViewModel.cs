using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Models.ViewModels
{
    public class MarketSysSettingsViewModel
    {
        [Required(ErrorMessage = "يرجى اختيار السوق")]
        public int SelectedMarketId { get; set; }

        public string SelectedMarketName { get; set; }

        public bool SettingsLoaded { get; set; }

        public SysSettingsInfo Settings { get; set; } = new SysSettingsInfo();

        public List<SelectListItem> AvailableMarkets { get; set; } = new List<SelectListItem>();
    }

    public class SysSettingsInfo
    {
        public decimal? XzType { get; set; }
        public decimal? ArmycradDiscway { get; set; }
        public decimal? ArmycradResendack { get; set; }
        public decimal? ArmycradStart { get; set; }
        public decimal? ArmycradLength { get; set; }
        public decimal? ArmycoponWay { get; set; }
        public decimal? CardAthu { get; set; }
        public decimal? DiscountrepType { get; set; }
        public decimal? Activexreport { get; set; }
        public decimal? Chkofferprice { get; set; }
        public decimal? Chkaggremantendate { get; set; }
        public decimal? Aggremantgraceperiod { get; set; }
        public decimal? Chkminusqty { get; set; }
        public string Globalpassword { get; set; }
        public decimal? OldBranch { get; set; }
        public decimal? Slipreportname { get; set; }
        public decimal? Xzreportname { get; set; }
        public decimal? Paymentformname { get; set; }
        public decimal? LimiteTimeBreak { get; set; }
        public decimal? Discountcodetype { get; set; }
        public decimal? XmlFile { get; set; }
        public decimal? Isrefund { get; set; }

        [Range(0, 9999, ErrorMessage = "MAXQTY يجب أن تكون بين 0 و 9999")]
        public decimal? Maxqty { get; set; }

        public decimal? RefundDurationDays { get; set; }

        [Range(0, 999999999999.999, ErrorMessage = "SPECIALOFFERSVALUE قيمة غير صحيحة")]
        public decimal? Specialoffersvalue { get; set; }

        [StringLength(200, ErrorMessage = "SPECIALOFFERSTEXT يجب ألا يتجاوز 200 حرف")]
        public string Specialofferstext { get; set; }

        public decimal? MobappShopping { get; set; }
        public decimal? Keyboard { get; set; }
        public decimal? Signout { get; set; }
        public decimal? RfForm { get; set; }
        public decimal? Visapaytype { get; set; }

        [StringLength(75, ErrorMessage = "RF_POS يجب ألا يتجاوز 75 حرف")]
        public string RfPos { get; set; }

        public decimal? Custtypeform { get; set; }
        public decimal? Scalemode { get; set; }
        public decimal? Havestore { get; set; }
        [Range(0, 9, ErrorMessage = "CONSTATUS قيمة غير صحيحة")]
        public decimal? Constatus { get; set; }

        [Range(0, 9, ErrorMessage = "VENDOREOFFERS قيمة غير صحيحة")]
        public decimal? Vendoreoffers { get; set; }

        [Range(0, 9, ErrorMessage = "DISCOUNTTYPE قيمة غير صحيحة")]
        public decimal? Discounttype { get; set; }

        public string Datetimecmd { get; set; }
        public decimal? Conerstatus { get; set; }

        [Range(0, 999999999, ErrorMessage = "MAXALLOWEDCOUPONS قيمة غير صحيحة")]
        public decimal? Maxallowedcoupons { get; set; }
    }
}
