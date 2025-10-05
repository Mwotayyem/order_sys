// دالة تحميل تقرير الكميات المصروفة كملف HTML
function downloadTransactionReport(userName) {
    const table = document.querySelector('#transactionDetails table');
    if (!table) {
        alert('لا توجد بيانات لإنشاء التقرير');
        return;
    }

    // الحصول على معطيات البحث
    const itemCode = document.querySelector('#itemCode')?.value || '';
    const fromDate = document.querySelector('#fromDate')?.value || '';
    const toDate = document.querySelector('#toDate')?.value || '';
    const marketCode = document.querySelector('#marketCode');
    const selectedMarket = marketCode ? marketCode.options[marketCode.selectedIndex]?.text : '';

    // تحويل التواريخ إلى التنسيق الميلادي
    function formatDate(dateString) {
        if (!dateString || dateString === '' || dateString === 'N/A' || dateString === '-') {
            return 'غير محدد';
        }

        // إذا كان التاريخ بالفعل بصيغة DD/MM/YYYY
        if (/^\d{2}\/\d{2}\/\d{4}$/.test(dateString)) {
            return dateString;
        }

        const date = new Date(dateString);

        if (isNaN(date.getTime())) {
            return 'غير محدد';
        }

        const day = String(date.getDate()).padStart(2, '0');
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const year = date.getFullYear();
        return `${day}/${month}/${year}`;
    }

    const formattedFromDate = formatDate(fromDate);
    const formattedToDate = formatDate(toDate);

    // جمع بيانات الجدول
    const headers = [];
    const headerCells = table.querySelectorAll('thead th');
    headerCells.forEach(cell => {
        headers.push(cell.textContent.trim());
    });

    const rows = [];
    const bodyRows = table.querySelectorAll('tbody tr');
    bodyRows.forEach(tr => {
        const row = [];
        tr.querySelectorAll('td').forEach(td => {
            row.push(td.textContent.trim());
        });
        rows.push(row);
    });

    // جمع بيانات المجاميع
    const totalsRow = [];
    const tfootRow = table.querySelector('tfoot tr');
    if (tfootRow) {
        tfootRow.querySelectorAll('td').forEach(td => {
            totalsRow.push(td.textContent.trim());
        });
    }

    // دالة لتنسيق الأرقام
    function formatNumber(num) {
        if (typeof num === 'string') {
            const cleaned = num.replace(/[^\d.-]/g, '');
            const parsed = parseFloat(cleaned);
            if (!isNaN(parsed)) {
                return parsed.toFixed(2);
            }
            return num;
        }
        return Number(num).toFixed(2);
    }

    // إنشاء محتوى HTML للتقرير
    const currentDateTime = new Date();
    const formattedDateTime = formatDate(currentDateTime.toISOString().split('T')[0]) + ' ' +
        currentDateTime.toLocaleTimeString('en-GB', { hour12: false });

    const htmlContent = `
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>تقرير الكميات المصروفة</title>
    <style>
        @import url('https://fonts.googleapis.com/css2?family=Cairo:wght@300;400;600;700&display=swap');
        
        * {
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }

        @page {
            size: A4;
            margin: 15mm;
        }

        body {
            font-family: 'Cairo', sans-serif;
            font-size: 11pt;
            line-height: 1.5;
            color: #2c3e50;
            background: white;
            direction: rtl;
        }

        .report-container {
            max-width: 100%;
            margin: 0 auto;
            padding: 20px;
            background: white;
        }

        .report-header {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 25px;
            text-align: center;
            border-radius: 10px;
            margin-bottom: 25px;
            box-shadow: 0 4px 6px rgba(0, 0, 0, 0.1);
        }

        .report-title {
            font-size: 24pt;
            font-weight: 700;
            margin-bottom: 10px;
            text-shadow: 2px 2px 4px rgba(0, 0, 0, 0.2);
        }

        .report-subtitle {
            font-size: 11pt;
            opacity: 0.95;
            margin: 5px 0;
        }

        .search-criteria {
            background: #f8f9fa;
            padding: 20px;
            border-radius: 8px;
            border: 1px solid #dee2e6;
            margin-bottom: 25px;
            box-shadow: 0 2px 4px rgba(0, 0, 0, 0.05);
        }

        .criteria-title {
            font-size: 14pt;
            font-weight: 600;
            color: #2c3e50;
            margin-bottom: 15px;
            padding-bottom: 10px;
            border-bottom: 2px solid #667eea;
        }

        .criteria-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 15px;
        }

        .criteria-item {
            background: white;
            padding: 12px;
            border-radius: 6px;
            border: 1px solid #e0e0e0;
        }

        .criteria-label {
            font-weight: 600;
            color: #7f8c8d;
            font-size: 9pt;
            margin-bottom: 5px;
            display: block;
        }

        .criteria-value {
            color: #2c3e50;
            font-size: 11pt;
            font-weight: 500;
        }

        .notice-box {
            background: #fff3cd;
            border: 2px solid #ffc107;
            border-radius: 8px;
            padding: 15px;
            margin-bottom: 25px;
            text-align: center;
        }

        .notice-text {
            color: #856404;
            font-weight: 600;
            font-size: 12pt;
            margin: 0;
        }

        .data-table {
            width: 100%;
            border-collapse: collapse;
            margin-bottom: 25px;
            font-size: 10pt;
            box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
            border-radius: 8px;
            overflow: hidden;
        }

        .data-table thead {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
        }

        .data-table th {
            padding: 12px 10px;
            text-align: center;
            font-weight: 600;
            border: 1px solid rgba(255, 255, 255, 0.2);
            font-size: 11pt;
        }

        .data-table td {
            padding: 10px;
            text-align: center;
            border: 1px solid #dee2e6;
        }

        .data-table tbody tr {
            transition: background-color 0.2s;
        }

        .data-table tbody tr:nth-child(even) {
            background: #f8f9fa;
        }

        .data-table tbody tr:hover {
            background: #e9ecef;
        }

        .total-row {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%) !important;
            color: white !important;
            font-weight: 700;
            font-size: 11pt;
        }

        .total-row td {
            background: inherit !important;
            color: inherit !important;
            border-color: rgba(255, 255, 255, 0.2) !important;
            padding: 12px 10px;
        }

        .numeric-cell {
            direction: ltr;
            text-align: center;
            font-family: 'Courier New', monospace;
            font-size: 10pt;
            font-weight: 500;
        }

        .summary-stats {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 15px;
            margin-bottom: 25px;
        }

        .stat-card {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 20px;
            text-align: center;
            border-radius: 8px;
            box-shadow: 0 4px 6px rgba(0, 0, 0, 0.1);
        }

        .stat-title {
            font-size: 10pt;
            margin-bottom: 8px;
            opacity: 0.95;
        }

        .stat-value {
            font-size: 20pt;
            font-weight: 700;
            direction: ltr;
        }

        .report-footer {
            background: #f8f9fa;
            padding: 15px;
            text-align: center;
            color: #7f8c8d;
            font-size: 9pt;
            margin-top: 30px;
            border-radius: 8px;
            border-top: 3px solid #667eea;
        }

        .footer-line {
            margin: 5px 0;
        }

        @media print {
            body {
                print-color-adjust: exact;
                -webkit-print-color-adjust: exact;
            }
            
            .report-header, .stat-card, .data-table thead, .total-row {
                print-color-adjust: exact;
                -webkit-print-color-adjust: exact;
            }

            .report-container {
                padding: 0;
            }
        }
    </style>
</head>
<body>
    <div class="report-container">
        <!-- رأس التقرير -->
        <header class="report-header">
            <h1 class="report-title">تقرير الكميات المصروفة</h1>
            <p class="report-subtitle">استعلام عن مصروف المادة</p>
            <p class="report-subtitle">تاريخ الإنشاء: ${formattedDateTime}</p>
            <p class="report-subtitle">طُبع بواسطة: ${userName}</p>
        </header>

        <!-- ملاحظة مهمة -->
       

        <!-- معايير البحث -->
        <section class="search-criteria">
            <h2 class="criteria-title">معايير البحث</h2>
            <div class="criteria-grid">
                <div class="criteria-item">
                    <span class="criteria-label">طُبع بواسطة</span>
                    <div class="criteria-value">${userName}</div>
                </div>
                <div class="criteria-item">
                    <span class="criteria-label">تاريخ الطباعة</span>
                    <div class="criteria-value">${formattedDateTime}</div>
                </div>
                ${itemCode ? `
                <div class="criteria-item">
                    <span class="criteria-label">رقم المادة</span>
                    <div class="criteria-value">${itemCode}</div>
                </div>` : ''}
                ${selectedMarket && selectedMarket !== 'اختر السوق' ? `
                <div class="criteria-item">
                    <span class="criteria-label">السوق</span>
                    <div class="criteria-value">${selectedMarket}</div>
                </div>` : ''}
                <div class="criteria-item">
                    <span class="criteria-label">من تاريخ</span>
                    <div class="criteria-value">${formattedFromDate}</div>
                </div>
                <div class="criteria-item">
                    <span class="criteria-label">إلى تاريخ</span>
                    <div class="criteria-value">${formattedToDate}</div>
                </div>
                <div class="criteria-item">
                    <span class="criteria-label">عدد السجلات</span>
                    <div class="criteria-value">${rows.length}</div>
                </div>
            </div>
        </section>

        <!-- إحصائيات سريعة -->
        ${totalsRow.length > 0 ? `
        <section class="summary-stats">
            <div class="stat-card">
                <div class="stat-title">إجمالي الكمية الصافية</div>
                <div class="stat-value">${totalsRow[3] || '0'}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">متوسط السعر</div>
                <div class="stat-value">${totalsRow[2] || '0'}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">عدد المواد</div>
                <div class="stat-value">${rows.length}</div>
            </div>
        </section>
        ` : ''}

        <!-- جدول البيانات -->
        <table class="data-table">
            <thead>
                <tr>
                    ${headers.map(h => `<th>${h}</th>`).join('')}
                </tr>
            </thead>
            <tbody>
                ${rows.map(row => `
                    <tr>
                        ${row.map((cell, idx) => {
        const isNumeric = !isNaN(parseFloat(cell.replace(/[,\s]/g, ''))) && cell !== '';
        return `<td class="${isNumeric ? 'numeric-cell' : ''}">${cell}</td>`;
    }).join('')}
                    </tr>
                `).join('')}
            </tbody>
            ${totalsRow.length > 0 ? `
            <tfoot>
                <tr class="total-row">
                    ${totalsRow.map((cell, idx) => {
        const isNumeric = !isNaN(parseFloat(cell.replace(/[,\s]/g, ''))) && cell !== '';
        return `<td class="${isNumeric ? 'numeric-cell' : ''}">${cell}</td>`;
    }).join('')}
                </tr>
            </tfoot>` : ''}
        </table>

        <!-- تذييل التقرير -->
        <footer class="report-footer">
            <p class="footer-line">طُبع بواسطة: ${userName} | تاريخ الطباعة: ${formattedDateTime}</p>
            <p class="footer-line">نظام إدارة الطلبات الإلكترونية - MCE</p>
            <p class="footer-line">تقرير الكميات المصروفة</p>
        </footer>
    </div>
</body>
</html>
    `;

    // تحميل الملف
    const now = new Date();
    const dateStr = formatDate(now.toISOString().split('T')[0]).replace(/\//g, '-');
    const timeStr = now.toLocaleTimeString('en-GB', { hour12: false }).replace(/:/g, '-');
    const filename = `تقرير_الكميات_المصروفة_${dateStr}_${timeStr}.html`;

    const blob = new Blob([htmlContent], { type: 'text/html;charset=utf-8' });
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = filename;
    link.click();
    URL.revokeObjectURL(link.href);

    console.log('تم تحميل التقرير بنجاح:', filename);
}

// دالة طباعة تقرير الكميات المصروفة
function printTransactionReport() {
    const table = document.querySelector('#transactionDetails table');
    if (!table) {
        alert('لا توجد بيانات لطباعة التقرير');
        return;
    }

    // جمع معلومات البحث
    const itemCode = document.querySelector('#itemCode')?.value || '';
    const fromDate = document.querySelector('#fromDate')?.value || '';
    const toDate = document.querySelector('#toDate')?.value || '';
    const marketCode = document.querySelector('#marketCode');
    const selectedMarket = marketCode ? marketCode.options[marketCode.selectedIndex]?.text : '';

    // تنسيق التاريخ
    function formatDate(dateStr) {
        if (!dateStr) return 'غير محدد';
        const date = new Date(dateStr);
        if (isNaN(date.getTime())) return 'غير محدد';
        const day = String(date.getDate()).padStart(2, '0');
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const year = date.getFullYear();
        return `${day}/${month}/${year}`;
    }

    // جمع بيانات الجدول
    const headers = [];
    table.querySelectorAll('thead th').forEach(th => {
        headers.push(th.textContent.trim());
    });

    const rows = [];
    table.querySelectorAll('tbody tr').forEach(tr => {
        const row = [];
        tr.querySelectorAll('td').forEach(td => {
            row.push(td.textContent.trim());
        });
        rows.push(row);
    });

    const totalsRow = [];
    const tfootRow = table.querySelector('tfoot tr');
    if (tfootRow) {
        tfootRow.querySelectorAll('td').forEach(td => {
            totalsRow.push(td.textContent.trim());
        });
    }

    const currentDateTime = new Date();
    const formattedDateTime = formatDate(currentDateTime.toISOString().split('T')[0]) + ' ' +
        currentDateTime.toLocaleTimeString('en-GB', { hour12: false });

    const htmlContent = `
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>تقرير الكميات المصروفة</title>
    <style>
        @import url('https://fonts.googleapis.com/css2?family=Cairo:wght@300;400;600;700&display=swap');
        * { margin: 0; padding: 0; box-sizing: border-box; }
        @page { size: A4; margin: 15mm; }
        body { 
            font-family: 'Cairo', sans-serif;
            font-size: 11pt;
            color: #2c3e50;
            direction: rtl;
        }
        .header {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 20px;
            text-align: center;
            margin-bottom: 20px;
        }
        .header h1 { font-size: 22pt; margin-bottom: 10px; }
        .notice { background: #fff3cd; padding: 10px; text-align: center; margin-bottom: 20px; border: 2px solid #ffc107; }
        .info-section { background: #f8f9fa; padding: 15px; margin-bottom: 20px; border: 1px solid #dee2e6; }
        .info-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 10px; }
        .info-item { background: white; padding: 10px; border: 1px solid #dee2e6; }
        .info-label { font-weight: 600; color: #7f8c8d; font-size: 9pt; }
        table { width: 100%; border-collapse: collapse; margin: 20px 0; }
        th { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 10px; text-align: center; }
        td { padding: 8px; text-align: center; border: 1px solid #dee2e6; }
        tbody tr:nth-child(even) { background: #f8f9fa; }
        tfoot td { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; font-weight: 700; }
        .numeric-cell { direction: ltr; font-family: 'Courier New', monospace; }
        @media print {
            body { print-color-adjust: exact; -webkit-print-color-adjust: exact; }
        }
    </style>
</head>
<body>
    <div class="header">
        <h1>تقرير الكميات المصروفة</h1>
        <p>طُبع بواسطة: ${currentUserName} | ${formattedDateTime}</p>
    </div>
    <div class="notice">
        <strong>بيانات الاستعلام عن مصروف المادة تعتبر من تاريخ 01/01/2025</strong>
    </div>
    <div class="info-section">
        <div class="info-grid">
            ${itemCode ? `<div class="info-item"><span class="info-label">رقم المادة:</span> ${itemCode}</div>` : ''}
            ${selectedMarket ? `<div class="info-item"><span class="info-label">السوق:</span> ${selectedMarket}</div>` : ''}
            <div class="info-item"><span class="info-label">من تاريخ:</span> ${formatDate(fromDate)}</div>
            <div class="info-item"><span class="info-label">إلى تاريخ:</span> ${formatDate(toDate)}</div>
        </div>
    </div>
    <table>
        <thead><tr>${headers.map(h => `<th>${h}</th>`).join('')}</tr></thead>
        <tbody>
            ${rows.map(row => `<tr>${row.map((cell, idx) => {
        const isNumeric = !isNaN(parseFloat(cell.replace(/,/g, '')));
        return `<td class="${isNumeric ? 'numeric-cell' : ''}">${cell}</td>`;
    }).join('')}</tr>`).join('')}
        </tbody>
        ${totalsRow.length > 0 ? `<tfoot><tr>${totalsRow.map((cell, idx) => {
        const isNumeric = !isNaN(parseFloat(cell.replace(/,/g, '')));
        return `<td class="${isNumeric ? 'numeric-cell' : ''}">${cell}</td>`;
    }).join('')}</tr></tfoot>` : ''}
    </table>
    <script>
        window.onload = function() {
            setTimeout(() => window.print(), 500);
        };
    </script>
</body>
</html>
    `;

    const printWindow = window.open('', '_blank', 'width=1200,height=900');
    if (printWindow) {
        printWindow.document.write(htmlContent);
        printWindow.document.close();
    } else {
        alert('يرجى السماح بفتح النوافذ المنبثقة لطباعة التقرير');
    }
}