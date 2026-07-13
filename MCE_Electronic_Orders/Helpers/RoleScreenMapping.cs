using System.Collections.Generic;

namespace MCE_Electronic_Orders.Helpers
{
    public static class RoleScreenMapping
    {
        public static Dictionary<string, string> GetRoleScreenMap()
        {
            return new Dictionary<string, string>
            {
                // الطلبيات
                { "add_order", "إضافة طلب" },
                { "view_orders", "عرض الطلبات" },
                { "view_finished_orders", "عرض الطلبات المنتهية" },

                // فواتير التوريد
                { "enter_doc", "إدخال مستندات الادخال" },
                { "doc_list", "المستندات المدخلة" },
                { "approved_docs", "تقارير مستندات الادخال" },
                { "print_committee_report", "طباعة ضبط لجنة الاستلام" },
                { "entry_document_inquiry", "استعلام مستند ادخال" },
                { "view_entry_document_bill_image", "عرض صورة فاتورة الشركة" },
                { "returned_docs", "الفواتير المرتجعة" },

                // رفقاء السلاح
                { "comrades_inquiry", "استعلام رفقاء السلاح" },
                { "orange_comrades_inquiry", "استعلام رفقاء السلاح أورنج" },
                { "receive_comrades", "استلام رفقاء السلاح" },

                // اعادة طباعة الفواتير
                { "AdminPrintSearch", "اعادة طباعة الفواتير" },

                // إدارة الصرف
                { "store_dispensing", "شاشة الصرف / تقرير الفواتير / استعلام عن وصولات" },

                // العروض
                { "search_offers", "البحث عن عرض" },
                { "inquiry_offers", "استعلام عن العروض" },
                { "add_offers", "إضافة العروض" },
                { "offers_groups_inquiry", "استعلام مجاميع العروض" },
                { "agg_offers_report", "تقرير العروض المجمع" },
                { "offers_report", "تقرير العروض" },
                { "ITEM_OFFER_HISTORY", "استعلام عن مادة عرض" },

                // المستودعات
                { "supply_warehouse_materials", "توريد مواد المستودعات" },
                { "inquiry_materials_balance", "استعلام أرصدة المواد" },
                { "follow_supply_materials", "متابعة توريد مواد المستودعات" },
                { "samples_examination_result", "نتيجة فحص العينات" },
                { "rotate_warehouse_materials", "تدوير مواد مستودعات" },
                { "warehouse_materials", "مواد مستودعات" },
                { "inquiry_rotation_materials", "استعلام مواد التدوير" },

                // الضبوطات
                { "enter_voucher", "إدخال ضبط" },
                { "transferred_vouchers", "الضبوطات المحولة" },
                { "inquiry_voucher", "استعلام عن ضبط" },
                { "delete_voucher", "حذف ضبط" },

                // إيصالات الفواتير
                { "view_voucher_receipts", "إيصالات الفواتير (عرض الإيصالات / الفواتير المستلمة)" },

                // التوزيعة الإلكترونية
                { "create_electronic_distribution", "إنشاء التوزيعة الإلكترونية" },
                { "view_distributions", "عرض التوزيعات" },
                { "view_market_distributions", "عرض توزيعات الأسواق" },
                { "inquiry_distributions", "استعلام التوزيعات" },

                // الأرصدة
                { "view_balances", "الأرصدة" },

                // الإعدادات (Admin)
                { "admin", "صلاحيات المدير (جميع الشاشات)" },

                // إدارة المواد
                { "material_entry", "شاشة ادخال المواد" },
                { "enter_materials", "شاشة إدخال المواد" },
                { "attach_images", "إرفاق الصور" },
                { "edit_prices", "شاشة تعديل السعر" },
                { "approve_prices", "شاشة الموافقة على السعر" },
                { "inquiry_market_materials", "استعلام عن مواد الأسواق" },
                { "market_analysis", "تحليل الأسواق" },
                { "supply_inv", "رفع كمية البيع المؤقتة" },
                { "market_sys_settings", "إعدادات السوق" },
                { "upload_installment_items", "رفع مواد اقساط" },
                { "upload_materials_bulk", "رفع المواد بالجملة (Excel)" },

                // التقارير والاستعلامات
                { "inquiry_materials", "استعلام عن المواد" },
                { "market_sales_inquiry", "استعلام مبيعات الأسواق" },
                { "dispensed_quantities_report", "الكميات المصروفة حسب المادة" },
                { "market_inventory_report", "تقرير موجود الأسواق" },
                { "agreements_analysis", "تحليل الاتفاقيات" },
                { "aggregate_sales_report", "تقرير مبيعات تجميعي" },
                { "sales_invoices_inquiry", "استعلام فواتير المبيعات" },
                { "inventory_search", "بحث سجل الجرد" },
                { "coupons_inquiry", "استعلام عن الكوبونات" },
                { "Report_sales", "تقارير مبيعات" },
                { "LATE_RECEIPTS", "الوصولات المتأخرة" },
                { "CharityCardsInquiry", "استعلامات بطاقات الخيرية" },
                { "top_selling_items_report", "المواد الأكثر مبيعاً" },
                { "emp_punches_report", "سجلات دوام موظفين تحضير طلبات" },
                { "company_agreement_sales", "مبيعات الأسواق حسب الاتفاقية" },
                { "view_cost_price", "اظهار سعر التكلفة" },

                // صلاحيات إضافية موجودة في القائمة ولم تكن ممابة
                { "Marketsales", "تقارير مبيعات الأسواق" },
                { "inquiry_materials2", "استعلام عن مواد الموردين" },
                { "INSPECT", "معاينة الأسعار" },
                { "aqsat", "تقرير الاقساط" },
                { "charity_card_query", "استعلام واستلامات بطاقات الخيرية" }

            };
        }

        public static string GetScreenName(string roleName)
        {
            var map = GetRoleScreenMap();
            var trimmedRole = roleName?.Trim();
            foreach (var kvp in map)
            {
                if (kvp.Key.Trim() == trimmedRole)
                {
                    return kvp.Value;
                }
            }
            return "غير محدد";
        }
    }
}
