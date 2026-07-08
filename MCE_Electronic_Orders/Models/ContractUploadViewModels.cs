using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    // عنصر الاتفاقية في القائمة المنسدلة (DDL) — مصدره COMMDIV.GET_AGREEMENTS_DDL
    public class AgreementDdlItem
    {
        public string AgrmntNo { get; set; }
        public string CompName { get; set; }
        public string DisplayText { get; set; }
    }

    // صفّ مادة واحد قادم من جدول الشاشة (يطابق أعمدة الإكسل الكاملة)
    // الأسماء (الكاميل) تطابق مفاتيح JSON التي تتوقّعها البروسيجر SP_SAVE_ITEMS_BULK_DEV
    public class ContractUploadRow
    {
        public int RowNo { get; set; }
        public string ItemCode { get; set; }     // اختياري: فارغ => مادة جديدة
        public string FullName { get; set; }
        public string ShortName { get; set; }
        public string Barcode { get; set; }
        public decimal? Price { get; set; }
        public decimal? MainGroup { get; set; }
        public decimal? SubGroup { get; set; }
        public decimal? Group1 { get; set; }
        public decimal? Group2 { get; set; }
        public decimal? Group3 { get; set; }
        public decimal? BrandCode { get; set; }
        public decimal? FalvorCode { get; set; }
        public decimal? CountryCode { get; set; }
        public decimal? VolumeCode { get; set; }
        public decimal? VolumeCapicity { get; set; }
        public decimal? PackCode { get; set; }
        public decimal? PurchaseUnit { get; set; }
        public decimal? IssueUnit { get; set; }
        public string ItemDesce { get; set; }
    }

    // جسم طلب الحفظ الجماعي القادم من الواجهة
    public class ContractUploadSaveRequest
    {
        public string AgrmntNo { get; set; }
        public List<ContractUploadRow> Items { get; set; } = new List<ContractUploadRow>();
    }

    // صفّ خطأ تحقق يُعاد من البروسيجر (p_err_cursor)
    public class ContractUploadError
    {
        public int? RowNo { get; set; }
        public string ItemCode { get; set; }
        public string FullName { get; set; }
        public string ErrMsg { get; set; }
    }

    // نتيجة عملية الحفظ الجماعي المُعادة للواجهة
    public class ContractUploadSaveResult
    {
        public bool Success { get; set; }
        public int Result { get; set; }      // 1 نجاح | 0 يوجد أخطاء | -1 خطأ نظام
        public int SavedCount { get; set; }
        public string Message { get; set; }
        public List<ContractUploadError> Errors { get; set; } = new List<ContractUploadError>();
    }
}
