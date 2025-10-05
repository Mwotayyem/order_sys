// ملف تصدير التقرير إلى HTML
// report-export.js   شاشة مبيعات تجميعية

function exportToHTML() {
    // جمع بيانات النموذج
    const fromDate = document.getElementById('fromDate').value;
    const toDate = document.getElementById('toDate').value;

    // جلب اسم المستخدم من العنصر المخفي
    const userName = document.getElementById('currentUserName')?.value || 'غير محدد';

    // جمع الأسواق المختارة
    const selectedMarkets = [];
    const marketCheckboxes = document.querySelectorAll('input[name="selectedMarkets"]:checked');
    marketCheckboxes.forEach(checkbox => {
        const label = checkbox.nextElementSibling.textContent;
        selectedMarkets.push(label);
    });

    // جمع بيانات الجدول
    const tableRows = document.querySelectorAll('#resultsTable tbody tr');
    let tableData = [];

    tableRows.forEach(row => {
        const cells = row.querySelectorAll('td');
        if (cells.length > 0) {
            tableData.push({
                branchNo: cells[0].textContent,
                marketName: cells[1].textContent,
                netValue: cells[2].textContent,
                refunds: cells[3].textContent,
                priceAfterRefunds: cells[4].textContent,
                salesType: cells[5].textContent
            });
        }
    });

    // جمع الإجماليات
    const totalNetValue = document.getElementById('totalNetValue').textContent;
    const totalRefunds = document.getElementById('totalRefunds').textContent;
    const totalAfterRefunds = document.getElementById('totalAfterRefunds').textContent;
    const totalRecords = document.getElementById('totalRecords').textContent;

    // إنشاء محتوى HTML
    const htmlContent = generateHTMLReport(
        fromDate,
        toDate,
        selectedMarkets,
        tableData,
        totalNetValue,
        totalRefunds,
        totalAfterRefunds,
        totalRecords,
        userName // إضافة اسم المستخدم
    );

    // تنزيل الملف
    downloadHTML(htmlContent);
}

function printReport() {
    // إنشاء التقرير كـ HTML
    const fromDate = document.getElementById('fromDate').value;
    const toDate = document.getElementById('toDate').value;
    const userName = document.getElementById('currentUserName')?.value || 'غير محدد';

    const selectedMarkets = [];
    const marketCheckboxes = document.querySelectorAll('input[name="selectedMarkets"]:checked');
    marketCheckboxes.forEach(checkbox => {
        const label = checkbox.nextElementSibling.textContent;
        selectedMarkets.push(label);
    });

    const tableRows = document.querySelectorAll('#resultsTable tbody tr');
    let tableData = [];

    tableRows.forEach(row => {
        const cells = row.querySelectorAll('td');
        if (cells.length > 0) {
            tableData.push({
                branchNo: cells[0].textContent,
                marketName: cells[1].textContent,
                netValue: cells[2].textContent,
                refunds: cells[3].textContent,
                priceAfterRefunds: cells[4].textContent,
                salesType: cells[5].textContent
            });
        }
    });

    const totalNetValue = document.getElementById('totalNetValue').textContent;
    const totalRefunds = document.getElementById('totalRefunds').textContent;
    const totalAfterRefunds = document.getElementById('totalAfterRefunds').textContent;
    const totalRecords = document.getElementById('totalRecords').textContent;

    // إنشاء HTML للطباعة
    const htmlContent = generateHTMLReport(
        fromDate,
        toDate,
        selectedMarkets,
        tableData,
        totalNetValue,
        totalRefunds,
        totalAfterRefunds,
        totalRecords,
        userName
    );

    // فتح نافذة جديدة للطباعة
    const printWindow = window.open('', '_blank');
    printWindow.document.write(htmlContent);
    printWindow.document.close();

    // انتظار تحميل المحتوى ثم الطباعة
    printWindow.onload = function () {
        printWindow.print();
        printWindow.onafterprint = function () {
            printWindow.close();
        };
    };
}

function generateHTMLReport(fromDate, toDate, selectedMarkets, tableData, totalNetValue, totalRefunds, totalAfterRefunds, totalRecords, userName) {
    // تنسيق التاريخ والوقت الحالي بالصيغة الميلادية
    const now = new Date();
    const currentDate = `${now.getDate().toString().padStart(2, '0')}-${(now.getMonth() + 1).toString().padStart(2, '0')}-${now.getFullYear()} ${now.getHours().toString().padStart(2, '0')}:${now.getMinutes().toString().padStart(2, '0')}`;

    return `<!DOCTYPE html>
<html dir="rtl" lang="ar">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>تقرير مبيعات طلبات</title>
    <!-- إضافة Font Awesome للأيقونات -->
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0/css/all.min.css">
    <style>
        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            margin: 20px;
            background-color: #f8f9fa;
            color: #333;
        }
        .container {
            max-width: 1200px;
            margin: 0 auto;
            background: white;
            padding: 30px;
            border-radius: 8px;
            box-shadow: 0 2px 10px rgba(0,0,0,0.1);
        }
        .header {
            text-align: center;
            margin-bottom: 30px;
            border-bottom: 3px solid #007bff;
            padding-bottom: 15px;
        }
        .header h1 {
            color: #007bff;
            margin: 0;
            font-size: 2.2em;
        }
        .search-criteria {
            background: #e3f2fd;
            padding: 20px;
            border-radius: 8px;
            margin-bottom: 25px;
            border-left: 5px solid #007bff;
        }
        .search-criteria h3 {
            margin-top: 0;
            color: #0056b3;
        }
        .criteria-row {
            display: flex;
            flex-wrap: wrap;
            gap: 20px;
            margin-bottom: 15px;
        }
        .criteria-item {
            flex: 1;
            min-width: 200px;
        }
        .criteria-item strong {
            color: #0056b3;
        }
        .markets-list {
            background: #fff;
            padding: 10px;
            border-radius: 5px;
            border: 1px solid #ddd;
            max-height: 100px;
            overflow-y: auto;
        }
        .summary {
            background: #f8f9fa;
            padding: 15px;
            border-radius: 8px;
            margin-bottom: 20px;
            text-align: center;
        }
        table {
            width: 100%;
            border-collapse: collapse;
            margin-top: 15px;
            font-size: 14px;
        }
        th, td {
            border: 1px solid #ddd;
            padding: 12px 8px;
            text-align: center;
        }
        th {
            background: #007bff;
            color: white;
            font-weight: bold;
        }
        tbody tr:nth-child(even) {
            background: #f8f9fa;
        }
        tbody tr:hover {
            background: #e3f2fd;
        }
        tfoot {
            background: #28a745;
            color: white;
            font-weight: bold;
        }
        .footer {
            margin-top: 30px;
            text-align: center;
            color: #666;
            border-top: 1px solid #ddd;
            padding-top: 15px;
        }
        .print-info {
            text-align: left;
            font-size: 12px;
            color: #888;
        }
        .print-button {
            position: fixed;
            top: 20px;
            right: 20px;
            padding: 10px 20px;
            background: #007bff;
            color: white;
            border: none;
            border-radius: 5px;
            cursor: pointer;
            font-size: 16px;
            z-index: 1000;
        }
        .print-button:hover {
            background: #0056b3;
        }
        @media print {
            body { 
                margin: 0; 
                background: white !important;
            }
            .container { 
                box-shadow: none; 
                margin: 0;
                padding: 20px;
            }
            .print-button {
                display: none !important;
            }
        }
    </style>
</head>
<body>
    <button class="print-button" onclick="window.print()">
        <i class="fas fa-print"></i> طباعة التقرير
    </button>
    
    <div class="container">
        <div class="header">
            <h1>تقرير مبيعات طلبات</h1>
            <div class="print-info">
                <div>تاريخ الطباعة: ${currentDate}</div>
                <div>تم طباعته بواسطة: ${userName}</div>
            </div>
        </div>

        <div class="search-criteria">
            <h3>معايير البحث</h3>
            <div class="criteria-row">
                <div class="criteria-item">
                    <strong>من تاريخ:</strong> ${formatDate(fromDate)}
                </div>
                <div class="criteria-item">
                    <strong>إلى تاريخ:</strong> ${formatDate(toDate)}
                </div>
                <div class="criteria-item">
                    <strong>عدد النتائج:</strong> ${totalRecords}
                </div>
            </div>
           
        </div>

        <div class="summary">
            <h4>ملخص الإجماليات</h4>
            <strong>إجمالي صافي القيمة: ${totalNetValue} | إجمالي المرتجعات: ${totalRefunds} | إجمالي القيمة بعد المرتجعات: ${totalAfterRefunds}</strong>
        </div>

        <table>
            <thead>
                <tr>
                    <th>رقم السوق</th>
                    <th>اسم السوق</th>
                    <th>صافي القيمة</th>
                    <th>المرتجعات</th>
                    <th>القيمة بعد المرتجعات</th>
                    <th>نوع المبيعات</th>
                </tr>
            </thead>
            <tbody>
                ${tableData.map(row => `
                    <tr>
                        <td>${row.branchNo}</td>
                        <td>${row.marketName}</td>
                        <td>${row.netValue}</td>
                        <td>${row.refunds}</td>
                        <td>${row.priceAfterRefunds}</td>
                        <td>${row.salesType}</td>
                    </tr>
                `).join('')}
            </tbody>
            <tfoot>
                <tr>
                    <td colspan="2"><strong>الإجمالي:</strong></td>
                    <td><strong>${totalNetValue}</strong></td>
                    <td><strong>${totalRefunds}</strong></td>
                    <td><strong>${totalAfterRefunds}</strong></td>
                    <td><strong>-</strong></td>
                </tr>
            </tfoot>
        </table>

        <div class="footer">
            <p>تم إنشاء هذا التقرير من نظام MCE للطلبات الإلكترونية</p>
        </div>
    </div>
</body>
</html>`;
}

function formatDate(dateString) {
    if (!dateString) return 'غير محدد';

    const date = new Date(dateString);
    // تنسيق التاريخ بصيغة DD-MM-YYYY
    const day = date.getDate().toString().padStart(2, '0');
    const month = (date.getMonth() + 1).toString().padStart(2, '0');
    const year = date.getFullYear();

    return `${day}-${month}-${year}`;
}

function downloadHTML(htmlContent) {
    const currentDate = new Date().toISOString().slice(0, 10);
    const filename = `تقرير_مبيعات_طلبات_${currentDate}.html`;

    // إنشاء عنصر a للتنزيل
    const element = document.createElement('a');
    const file = new Blob([htmlContent], { type: 'text/html;charset=utf-8' });

    element.href = URL.createObjectURL(file);
    element.download = filename;
    element.style.display = 'none';

    document.body.appendChild(element);
    element.click();
    document.body.removeChild(element);

    // تنظيف الذاكرة
    URL.revokeObjectURL(element.href);
}

// تهيئة الأزرار عند تحميل الصفحة
document.addEventListener('DOMContentLoaded', function () {
    const exportHtmlBtn = document.getElementById('exportHtml');
    if (exportHtmlBtn) {
        exportHtmlBtn.addEventListener('click', exportToHTML);
    }

    const printBtn = document.getElementById('printReport')
    if (printBtn) {
        printBtn.addEventListener('click', printReport);
    }
});