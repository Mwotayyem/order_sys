using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    // صفّ مادة واحد قادم من جدول الشاشة (يطابق أعمدة الإكسل بترتيب شاشة الإدخال المفردة)
    // الأسماء (الكاميل) تطابق مفاتيح JSON التي تتوقّعها البروسيجر SP_SAVE_MATERIALS_BULK_DEV
    // رقم المادة يُولَّد تسلسلياً دائماً عند الحفظ (مثل شاشة MaterialEntry) فلا يُدخله المستخدم.
    public class MaterialBulkRow
    {
        public int RowNo { get; set; }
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
        public string FullName { get; set; }
        public string ShortName { get; set; }

        // ===== حقول الأسعار/الباركود/الاتفاقية (لكل مادة) =====
        public string Barcode { get; set; }        // باركود المادة (يدخله المستخدم)
        public decimal? PriceType { get; set; }     // نوع السعر: 1 = أسعار عمّان | 8 = أسعار العقبة
        public decimal? SaleTax { get; set; }       // الضريبة (تُستخدم أيضاً كـ ITEM_AGRMNT_TAX)
        public decimal? ProfitPrcnt { get; set; }   // نسبة الربح
        public decimal? SalePrice { get; set; }     // سعر البيع (يُستخدم أيضاً كـ ITEM_SALES_PRICE)
        public decimal? BarcodeType { get; set; }   // نوع الباركود: 1 = محلي | 2 = عالمي
        public decimal? PurchasePrice { get; set; } // سعر الشراء (ITEM_PURCAHSE_PRICE)
        public decimal? McePercent { get; set; }    // نسبة ربح المؤسسة (AGR_MCE_PERCENT)
    }

    // جسم طلب الحفظ الجماعي القادم من الواجهة
    public class MaterialBulkSaveRequest
    {
        public long? AgrmntNo { get; set; }   // رقم الاتفاقية المختار من قائمة الشاشة (يُطبَّق على كل المواد)
        public List<MaterialBulkRow> Items { get; set; } = new List<MaterialBulkRow>();
    }

    // ملاحظة: قائمة الاتفاقيات المنسدلة تُعيد استخدام الموديل الموجود
    // MCE_Electronic_Orders.Models.AgreementDdlItem (في ContractUploadViewModels.cs).

    // صفّ خطأ تحقق يُعاد من البروسيجر (p_err_cursor)
    public class MaterialBulkError
    {
        public int? RowNo { get; set; }
        public string ItemCode { get; set; }
        public string FullName { get; set; }
        public string ErrMsg { get; set; }
    }

    // نتيجة عملية الحفظ الجماعي المُعادة للواجهة
    public class MaterialBulkSaveResult
    {
        public bool Success { get; set; }
        public int Result { get; set; }      // 1 نجاح | 0 يوجد أخطاء | -1 خطأ نظام
        public int SavedCount { get; set; }
        public string Message { get; set; }
        public List<MaterialBulkError> Errors { get; set; } = new List<MaterialBulkError>();
    }
}
