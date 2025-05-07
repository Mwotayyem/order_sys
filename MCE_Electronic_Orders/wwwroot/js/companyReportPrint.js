/// <reference path="xlsx.full.min.js" />
/// <reference path="xlsx.full.min.js" />
/// <reference path="xlsx.full.min.js" />
/// <reference path="xlsx.full.min.js" />
/// <reference path="xlsx.full.min.js" />
// إضافة زر الطباعة الشاملة
$(function () {
    // تحقق من عدم وجود الأزرار بالفعل قبل إضافتها
    if ($("#companiesTable").length > 0 && $("#printFullReport").length === 0) {
        // إضافة الأزرار
        $("#companiesTable").before(`
    <div class="mb-3 text-left">
        <button id="printFullReport" class="btn btn-primary">
            <i class="fa fa-print"></i> طباعة التقرير الشامل
        </button>
        <button id="printMainReportOnly" class="btn btn-outline-secondary mr-2">
            <i class="fa fa-file-alt"></i> طباعة الملخص فقط
        </button>
        <button id="exportToExcel" class="btn btn-success mr-2">
            <i class="fa fa-file-excel"></i> تصدير إلى Excel
        </button>
    </div>
`);
        $("#exportToExcel").on("click", function () {
            exportToExcel();
        });

        function exportToExcel() {
            // انسخ الجدول الرئيسي بدون أعمدة التفاصيل والأزرار
            var table = $("#companiesTable").clone();

            table.find("th:last-child, td:last-child").remove(); // إزالة عمود التفاصيل أو الأزرار
            table.find(".details-row").remove(); // إزالة صفوف التفاصيل

            // أنشئ ورقة Excel
            var wb = XLSX.utils.book_new();
            var ws = XLSX.utils.table_to_sheet(table[0]);

            // أضف الورقة إلى الملف
            XLSX.utils.book_append_sheet(wb, ws, "تقرير الشركات");

            // احفظ الملف
            XLSX.writeFile(wb, "تقرير_الشركات.xlsx");
        }


        // معالج حدث النقر على زر طباعة التقرير الشامل
        $("#printFullReport").on("click", function () {
            printFullReport();
        });

        // معالج حدث النقر على زر طباعة الملخص فقط
        $("#printMainReportOnly").on("click", function () {
            printMainReport();
        });

        // تأكد من إظهار جميع التفاصيل قبل الطباعة
        function showAllDetails() {
            $(".toggle-details").each(function () {
                var companyId = $(this).data("company");
                var detailsRow = $("#details-" + companyId);

                if (!detailsRow.is(":visible")) {
                    detailsRow.show();
                    $(this).html('<i class="fa fa-minus"></i> إخفاء التفاصيل');
                }
            });
        }
        


        function hideAllDetails() {
            $(".toggle-details").each(function () {
                var companyId = $(this).data("company");
                var detailsRow = $("#details-" + companyId);

                if (detailsRow.is(":visible")) {
                    detailsRow.hide();
                    $(this).html('<i class="fa fa-plus"></i> عرض التفاصيل');
                }
            });
        }
    }
});

// دالة طباعة التقرير الشامل (الرئيسي + التفاصيل)
function printFullReport() {
    // استخراج معلومات العنوان
    var reportTitle = $(".card-header h4").text();
    var reportDate = $(".card-header h6").text();

    // إنشاء نسخة من الجدول الرئيسي للطباعة
    var mainTable = $("#companiesTable").clone();

    // إظهار جميع صفوف التفاصيل قبل النسخ
    $(".details-row").show();

    // تجهيز نافذة الطباعة
    var printWindow = window.open('', '_blank');

    // إعداد محتوى نافذة الطباعة
    printWindow.document.write(`
        <html dir="rtl">
        <head>
            <title>التقرير الشامل للشركات</title>
            <meta charset="UTF-8">
            <style>
                body {
                    font-family: 'Arial', 'Tahoma', sans-serif;
                    margin: 20px;
                    direction: rtl;
                    color: #333;
                }
                .report-header {
                    text-align: center;
                    margin-bottom: 20px;
                    border-bottom: 2px solid #007bff;
                    padding-bottom: 10px;
                }
                h2 {
                    color: #007bff;
                    margin-bottom: 10px;
                }
                h3 {
                    color: #2c3e50;
                    margin: 15px 0;
                    border-bottom: 1px solid #ddd;
                    padding-bottom: 5px;
                }
                table {
                    width: 100%;
                    border-collapse: collapse;
                    margin-bottom: 20px;
                }
                th, td {
                    border: 1px solid #ddd;
                    padding: 8px;
                    text-align: right;
                }
                th {
                    background-color: #f2f2f2;
                }
                tfoot tr {
                    background-color: #f2f2f2;
                    font-weight: bold;
                }
                .badge {
                    padding: 3px 6px;
                    border-radius: 3px;
                    font-size: 12px;
                }
                .badge-success {
                    background-color: #28a745;
                    color: white;
                }
                .badge-danger {
                    background-color: #dc3545;
                    color: white;
                }
                .badge-warning {
                    background-color: #ffc107;
                    color: #212529;
                }
                .company-details {
                    margin-top: 15px;
                    margin-bottom: 25px;
                }
                .company-details h3 {
                    border-bottom: 1px solid #ddd;
                    padding-bottom: 5px;
                    margin-bottom: 10px;
                }
                .page-break {
                    page-break-before: always;
                }
                .summary-title {
                    margin-top: 0;
                }
                @media print {
                    .no-print {
                        display: none;
                    }
                    body {
                        font-size: 12pt;
                    }
                    table {
                        page-break-inside: avoid;
                    }
                    .company-details:not(:first-child) {
                        page-break-before: always;
                    }
                    .report-header, .details-section h3 {
                        page-break-after: avoid;
                    }
                }
                /* تحسين عرض الجدول */
                table th, table td {
                    text-align: center;
                }
                table th {
                    background-color: #007bff;
                    color: white;
                }
                /* أنماط الأزرار */
                .action-buttons {
                    text-align: center;
                    margin: 20px 0;
                }
                .action-buttons button {
                    border: none;
                    padding: 10px 15px;
                    background-color: #007bff;
                    color: white;
                    border-radius: 4px;
                    cursor: pointer;
                    margin: 0 5px;
                    font-size: 14px;
                }
                .action-buttons button:hover {
                    background-color: #0056b3;
                }
            </style>
        </head>
        <body>
            <div class="report-header">
                <h2>${reportTitle}</h2>
                <p>${reportDate}</p>
            </div>
            <div class="action-buttons no-print">
                <button onclick="window.print()">طباعة</button>
                <button onclick="window.close()">إغلاق</button>
            </div>
    `);

    // إضافة جدول الملخص الرئيسي
    var mainTableCopy = mainTable.clone();
    // إخفاء أعمدة التفاصيل والأزرار من نسخة الطباعة
    mainTableCopy.find("th:last-child, td:last-child").remove();
    // إزالة صفوف التفاصيل من الجدول الرئيسي
    mainTableCopy.find(".details-row").remove();

    printWindow.document.write('<div>');
    printWindow.document.write('<h3 class="summary-title">ملخص الشركات</h3>');
    printWindow.document.write(mainTableCopy[0].outerHTML);
    printWindow.document.write('</div>');

    // إضافة تفاصيل كل شركة
    printWindow.document.write('<div class="page-break details-section">');
    printWindow.document.write('<h3>تفاصيل الشركات</h3>');

    // استخراج بيانات الشركات وعروضها
    let companies = [];
    $(".details-row").each(function () {
        let companyName = $(this).find("h5").text();
        let detailsTable = $(this).find("table").clone();
        companies.push({
            name: companyName,
            table: detailsTable[0].outerHTML
        });
    });

    // إضافة تفاصيل الشركات بشكل مرتب
    companies.forEach(function (company, index) {
        printWindow.document.write('<div class="company-details' + (index > 0 ? ' page-break' : '') + '">');
        printWindow.document.write(`<h3>${company.name}</h3>`);
        printWindow.document.write(company.table);
        printWindow.document.write('</div>');
    });

    printWindow.document.write('</div></body></html>');
    printWindow.document.close();

    // ضبط التنسيق بعد تحميل محتوى النافذة بالكامل
    printWindow.onload = function () {
        setTimeout(function () {
            // printWindow.print();
        }, 500);
    };
}

// دالة طباعة التقرير الرئيسي فقط (الملخص)
function printMainReport() {
    // استخراج معلومات العنوان
    var reportTitle = $(".card-header h4").text();
    var reportDate = $(".card-header h6").text();

    // إنشاء نسخة من الجدول الرئيسي للطباعة
    var tableCopy = $("#companiesTable").clone();

    // إخفاء أعمدة التفاصيل والأزرار من نسخة الطباعة
    tableCopy.find("th:last-child, td:last-child").remove();

    // إزالة صفوف التفاصيل
    tableCopy.find(".details-row").remove();

    // إنشاء نافذة الطباعة
    var printWindow = window.open('', '_blank');

    // إعداد محتوى نافذة الطباعة
    printWindow.document.write(`
        <html dir="rtl">
        <head>
            <title>ملخص تقرير الشركات</title>
            <meta charset="UTF-8">
            <style>
                body {
                    font-family: 'Arial', 'Tahoma', sans-serif;
                    margin: 20px;
                    direction: rtl;
                    color: #333;
                }
                .report-header {
                    text-align: center;
                    margin-bottom: 20px;
                    border-bottom: 2px solid #007bff;
                    padding-bottom: 10px;
                }
                h2 {
                    color: #007bff;
                    margin-bottom: 10px;
                }
                table {
                    width: 100%;
                    border-collapse: collapse;
                    margin-bottom: 20px;
                }
                th, td {
                    border: 1px solid #ddd;
                    padding: 8px;
                    text-align: center;
                }
                th {
                    background-color: #007bff;
                    color: white;
                }
                tfoot tr {
                    background-color: #f2f2f2;
                    font-weight: bold;
                }
                @media print {
                    .no-print {
                        display: none;
                    }
                    body {
                        font-size: 12pt;
                    }
                }
                .action-buttons {
                    text-align: center;
                    margin: 20px 0;
                }
                .action-buttons button {
                    border: none;
                    padding: 10px 15px;
                    background-color: #007bff;
                    color: white;
                    border-radius: 4px;
                    cursor: pointer;
                    margin: 0 5px;
                    font-size: 14px;
                }
                .action-buttons button:hover {
                    background-color: #0056b3;
                }
            </style>
        </head>
        <body>
            <div class="report-header">
                <h2>${reportTitle}</h2>
                <p>${reportDate}</p>
            </div>
            <div class="action-buttons no-print">
                <button onclick="window.print()">طباعة</button>
                <button onclick="window.close()">إغلاق</button>
            </div>
    `);

    // إضافة الجدول إلى نافذة الطباعة
    printWindow.document.write('<div>');
    printWindow.document.write(tableCopy[0].outerHTML);
    printWindow.document.write('</div></body></html>');

    printWindow.document.close();

    // ضبط التنسيق بعد تحميل محتوى النافذة بالكامل
    printWindow.onload = function () {
        setTimeout(function () {
            // printWindow.print();
        }, 500);
    };
}