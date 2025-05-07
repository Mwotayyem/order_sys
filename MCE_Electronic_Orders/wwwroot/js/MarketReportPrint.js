/**
 * MarketReportPrint.js
 * ملف للتحكم بوظائف الطباعة والتصدير في تقرير الأسواق
 */
$(document).ready(function () {
    // إعداد زر الطباعة
    $("#printReport").on("click", function () {
        window.print();
    });

    // إعداد زر التصدير إلى إكسل
    $("#exportExcel").on("click", function () {
        exportToExcel();
    });

    // وظيفة التصدير إلى إكسل - مطابقة للتقرير المطلوب
    function exportToExcel() {
        var data = [];

        // إضافة عنوان التقرير
        data.push(["تقرير العروض التجارية - تاريخ التقرير: " + new Date().toLocaleDateString('ar-SA')]);
        data.push([]); // سطر فارغ

        // تجميع البيانات من جداول الطباعة
        $(".print-market-section").each(function () {
            var marketSection = $(this);
            var marketTable = marketSection.find(".print-table");

            // الحصول على معلومات السوق والسنة
            var marketYear = marketTable.find("thead tr:first-child th:first-child").text().trim();
            var marketName = marketTable.find("thead tr:first-child th:last-child").text().trim();

            // إضافة عنوان السوق
            data.push([marketName + " - السنة: " + marketYear]);

            // إضافة عناوين الأعمدة
            data.push(["رقم العرض", "المرتجعات", "رقم العرض", "المرتجعات", "رقم العرض", "المرتجعات", "رقم العرض", "المرتجعات"]);

            // جمع بيانات الصفوف
            marketTable.find("tbody tr").each(function () {
                var rowData = [];
                $(this).find("td").each(function () {
                    rowData.push($(this).text().trim());
                });
                data.push(rowData);
            });

            // إضافة المجاميع
            var footerRows = marketTable.find("tfoot tr");
            footerRows.each(function () {
                var totalText = $(this).find("td:first").text().trim();
                var totalValue = $(this).find("td:last").text().trim();

                var rowData = ["", "", "", "", "", "", totalText, totalValue];
                data.push(rowData);
            });

            data.push([]); // سطر فارغ بين الأسواق
        });

        // إضافة الإجمالي النهائي
        var finalTotals = $(".print-summary-table tr");
        finalTotals.each(function () {
            var totalText = $(this).find("td:first").text().trim();
            var totalValue = $(this).find("td:last").text().trim();

            var rowData = ["", "", "", "", "", "", totalText, totalValue];
            data.push(rowData);
        });

        // إنشاء ملف Excel
        var ws = XLSX.utils.aoa_to_sheet(data);
        var wb = XLSX.utils.book_new();
        XLSX.utils.book_append_sheet(wb, ws, "تقرير العروض");

        // تحسين عرض الأعمدة
        var wscols = [
            { wch: 10 }, // عرض العمود الأول
            { wch: 10 }, // عرض العمود الثاني
            { wch: 10 },
            { wch: 10 },
            { wch: 10 },
            { wch: 10 },
            { wch: 25 }, // عرض عمود البيانات الوصفية
            { wch: 15 }  // عرض عمود الأرقام
        ];
        ws['!cols'] = wscols;

        // تعديل اتجاه الصفحة لتكون من اليمين إلى اليسار
        ws['!rtl'] = true;

        // حفظ الملف
        XLSX.writeFile(wb, "تقرير_العروض.xlsx");
    }
});