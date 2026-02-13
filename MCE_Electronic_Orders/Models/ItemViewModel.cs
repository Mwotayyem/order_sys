using System;
using System.Collections.Generic;
namespace MCE_Electronic_Orders.Models
{
    public class ItemViewModel
    {
        public string ItemNo { get; set; }
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string? ItemStop { get; set; }
        public bool HasImage { get; set; } = false;
        public decimal ItemPrice { get; set; }
        public decimal OrionPrice { get; set; } // سعر أوريون
        public decimal AqabaPrice { get; set; }
        public decimal AqabaBranchPrice { get; set; } // سعر فرع العقبة
        public List<ItemOffer> ItemOffers { get; set; } = new List<ItemOffer>();
        public List<ItemAgreement> ItemAgreements { get; set; } = new List<ItemAgreement>();
        public string CompanyName { get; set; }
        public Int64 AggComCode { get; set; }
        public string Message { get; set; }
        public decimal ITEMPRICETYPE { get; set; }
        public List<MohDataViewModel> MohData { get; set; } = new List<MohDataViewModel>();
        public List<StoreViewModel> StoreData { get; set; } = new List<StoreViewModel>();
        public DateTime? LastTransactionDate { get; set; }
        public DateTime? LastSaleDate { get; set; }
        public List<GroupViewModel> Groups { get; set; } = new List<GroupViewModel>();
        public string SelectedGroup { get; set; }
        public string ItemAge { get; set; }
        public decimal CostPrice { get; set; }

        public string Barcode { get; set; }
        public string AgreementDesc { get; set; }
        public string AgreementNo { get; set; }
        public decimal TrnBqty { get; set; }
        public string TrnStore { get; set; }
        public string TrnExdate { get; set; }
        public string ItemType { get; set; }
        public string MssStop { get; set; }
        public decimal ItemSalePrice { get; set; }
    }
}