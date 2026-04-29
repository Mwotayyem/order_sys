using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class DemoDocument
    {
        public string InvoiceNumber { get; set; }
        public string AgreementNumber { get; set; }
        public string Company { get; set; }
        public string CompanyNumber { get; set; }
        public DateTime Date { get; set; }
        public string Notes { get; set; }
        public string CurrentUser { get; set; } // User 1, User 2, User 3
        public string Status { get; set; } // New, Returned, Approved
        public string Store { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public string ReturnNote { get; set; }
        public List<DemoDocumentDetail> Details { get; set; } = new List<DemoDocumentDetail>();
    }

    public class DemoDocumentDetail
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public double Quantity { get; set; }
        public double UnitPrice { get; set; }
        public double TotalPrice { get; set; }
        public string Origin { get; set; } // بلد المنشأ
        public string Description { get; set; }
        public string Unit { get; set; }
        public string BatchNo { get; set; }
        public string VoucherNumber { get; set; }
        public string DocumentType { get; set; }
        public string AgreementNumber { get; set; }
        public string EntryDate { get; set; }
        public decimal LabQuantity { get; set; }
        public decimal TaxRate { get; set; }
        public decimal NetValue { get; set; }
        public decimal NetValueAfterTax { get; set; }
        public decimal TaxAmount { get; set; }
    }

    public class HistTranQueryRow
    {
        public string HisUnit { get; set; }
        public string HisVoucher { get; set; }
        public string HisStno { get; set; }
        public string ItemDesc { get; set; }
        public decimal HisPrice { get; set; }
        public decimal HisQty { get; set; }
        public decimal HisLabqt { get; set; }
        public string HisEnterDate { get; set; }
        public string DocType { get; set; }
        public string AgrmntNo { get; set; }
        public string CountryDesc { get; set; }
        public decimal ItemSaleTax { get; set; }
        public decimal NetValue { get; set; }
        public decimal NetValueAfterTax { get; set; }
        public decimal TaxAmount { get; set; }
    }

    public class CreateDemoDocumentRequest
    {
        public string InvoiceNumber { get; set; }
        public string AgreementNumber { get; set; }
        public string Company { get; set; }
        public string CompanyNumber { get; set; }
        public string Store { get; set; }
        public DateTime? Date { get; set; }
        public List<HistTranQueryRow> Rows { get; set; } = new List<HistTranQueryRow>();
    }
}
