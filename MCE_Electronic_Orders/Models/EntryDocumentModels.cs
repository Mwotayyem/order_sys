using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    /// <summary>
    /// Request model for saving Entry Document and its detail items.
    /// Maps to tables: ARMYINV.ENTRY_DOCUMENT and ARMYINV.DOC_ITEMS
    /// </summary>
    public class SaveEntryDocumentRequest
    {
        // رقم الفاتورة المدخل من المستخدم - maps to BILL_NUM
        public decimal BillNum { get; set; }

        // تاريخ الفاتورة - maps to DOC_DATE
        public string DocDate { get; set; }

        // رقم الشركة الموردة - maps to DOC_SUPPLIER_NUM
        public int DocSupplierNum { get; set; }

        // رقم المستودع - maps to FLAG2
        public int? StoreNum { get; set; }

        // تاريخ الصرف (الشهر المختار) - maps to SARF_DATE
        public string SarfDate { get; set; }

        // بيانات الحركات المجلوبة من الاستعلام
        public List<HistTranQueryRow> Rows { get; set; } = new List<HistTranQueryRow>();

        // صورة فاتورة الشركة بصيغة Base64 - maps to ARMYINV.ENTRY_DOCUMENT.BILL_IMAGE
        public string BillImageBase64 { get; set; }

        // علم العقبة (خاص للعقبة/وحدة 507): 1 = عقبة ، 0 = عمّان - maps to ARMYINV.ENTRY_DOCUMENT.IS_AQABA
        public int IsAqaba { get; set; }
    }
}
