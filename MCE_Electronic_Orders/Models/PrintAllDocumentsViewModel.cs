using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    /// <summary>
    /// نموذج صفحة طباعة جميع وثائق مستند واحد:
    /// نموذج المعاينة لجميع المواد + قائمة المواد التي لها فحص مخبري + توفّر صورة الفاتورة.
    /// </summary>
    public class PrintAllDocumentsViewModel
    {
        public int DocNum { get; set; }

        /// <summary>صفوف نموذج المعاينة لجميع مواد المستند</summary>
        public List<VStoreCheckItem> InspectionItems { get; set; } = new List<VStoreCheckItem>();

        /// <summary>أرقام المواد التي لها وثيقة فحص مخبري (لعرض صورها)</summary>
        public List<string> LabItemNumbers { get; set; } = new List<string>();

        /// <summary>هل للمستند صورة فاتورة مخزنة</summary>
        public bool HasBillImage { get; set; }

        public string ErrorMessage { get; set; }
    }
}
