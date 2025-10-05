
// دالة جديدة لتحميل التقرير كملف HTML شاشة مبيعات الاسواق
function downloadHTMLReport(userName) {
    const table = document.querySelector('.table');
    if (!table) {
        alert('لا توجد بيانات لإنشاء التقرير');
        return;
    }

    // الحصول على معطيات البحث
    const itemNumber = document.querySelector('input[name="ItemNumber"]')?.value || '';
    const agreementNumber = document.querySelector('select[name="AgreementNumber1"]')?.selectedOptions[0]?.text || '';
    const fromDate = document.querySelector('input[name="FromDate"]')?.value || '';
    const toDate = document.querySelector('input[name="ToDate"]')?.value || '';

    // تحويل التواريخ إلى التنسيق الميلادي
    // تحويل التواريخ إلى التنسيق الميلادي
    function formatDate(dateString) {
        if (!dateString || dateString === '' || dateString === 'N/A' || dateString === '-') {
            return '';
        }

        // إذا كان التاريخ بالفعل بصيغة DD/MM/YYYY
        if (/^\d{2}\/\d{2}\/\d{4}$/.test(dateString)) {
            return dateString;
        }

        // محاولة تحويل التاريخ
        const date = new Date(dateString);

        // تحقق من صحة التاريخ
        if (isNaN(date.getTime())) {
            // محاولة أخيرة: تحويل التاريخ بصيغة DD/MM/YYYY إلى Date
            const parts = dateString.split('/');
            if (parts.length === 3) {
                const day = parseInt(parts[0], 10);
                const month = parseInt(parts[1], 10) - 1; // الشهر يبدأ من 0
                const year = parseInt(parts[2], 10);

                const parsedDate = new Date(year, month, day);
                if (!isNaN(parsedDate.getTime())) {
                    const d = String(parsedDate.getDate()).padStart(2, '0');
                    const m = String(parsedDate.getMonth() + 1).padStart(2, '0');
                    const y = parsedDate.getFullYear();
                    return `${d}/${m}/${y}`;
                }
            }
            return ''; // إرجاع فارغ بدلاً من NaN
        }

        const day = String(date.getDate()).padStart(2, '0');
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const year = date.getFullYear();
        return `${day}/${month}/${year}`;
    }
    const formattedFromDate = formatDate(fromDate);
    const formattedToDate = formatDate(toDate);

    // جمع بيانات الجدول وتجميعها
    const headers = [];
    const headerCells = table.querySelectorAll('thead th');
    headerCells.forEach(cell => {
        headers.push(cell.textContent.trim());
    });

    // العثور على فهارس الأعمدة
    const itemCodeIndex = headers.findIndex(h => h.includes('رقم المادة'));
    const netQuantityIndex = headers.findIndex(h => h.includes('الكمية الصافية'));
    const netValueIndex = headers.findIndex(h => h.includes('القيمة الصافية'));
    const discountValueIndex = headers.findIndex(h => h.includes('قيمة الخصم'));
    const priceAfterDiscountIndex = headers.findIndex(h => h.includes('السعر بعد الخصم'));
    const returnsIndex = headers.findIndex(h => h.includes('المرتجعات'));
    const priceAfterReturnsIndex = headers.findIndex(h => h.includes('السعر بعد المرتجعات'));
    const netAfterDiscountReturnsIndex = headers.findIndex(h => h.includes('الصافي بعد الخصم المرتجعات'));
    const firstSaleDateIndex = headers.findIndex(h => h.includes('تاريخ أول بيع'));
    const lastSaleDateIndex = headers.findIndex(h => h.includes('تاريخ آخر بيع'));
    const salesTypeIndex = headers.findIndex(h => h.includes('نوع المبيعات'));

    // تجميع البيانات حسب رقم المادة فقط
    const itemGroups = {};
    const rows = table.querySelectorAll('tbody tr');

    rows.forEach(row => {
        if (row.style.display !== 'none') {
            const cells = row.querySelectorAll('td');
            const rowData = [];
            let itemCode = '';

            cells.forEach((cell, index) => {
                let cellValue = cell.textContent.trim();

                if (index === itemCodeIndex) itemCode = cellValue;

                // تحويل القيم الرقمية
                if (cellValue && cellValue !== '' && cellValue !== '-' && cellValue !== 'N/A') {
                    let numericValue = null;
                    let cleanValue = cellValue.replace(/[,\s]/g, '');

                    if (/^-?\d+$/.test(cleanValue)) {
                        numericValue = parseInt(cleanValue, 10);
                    } else if (/^-?\d*\.?\d+$/.test(cleanValue)) {
                        numericValue = parseFloat(cleanValue);
                    }

                    rowData.push(numericValue !== null && !isNaN(numericValue) ? numericValue : cellValue);
                } else {
                    rowData.push('');
                }
            });

            // تجميع البيانات حسب رقم المادة
            if (itemCode && itemCodeIndex !== -1) {
                if (!itemGroups[itemCode]) {
                    itemGroups[itemCode] = {
                        itemCode: itemCode,
                        netQuantity: 0,
                        netValue: 0,
                        discountValue: 0,
                        priceAfterDiscount: 0,
                        returns: 0,
                        priceAfterReturns: 0,
                        netAfterDiscountReturns: 0,
                        firstSaleDate: null,
                        lastSaleDate: null,
                        salesTypes: new Set(),
                        recordCount: 0
                    };
                }

                // جمع القيم الرقمية للمواد
                if (netQuantityIndex !== -1 && typeof rowData[netQuantityIndex] === 'number') {
                    itemGroups[itemCode].netQuantity += rowData[netQuantityIndex];
                }
                if (netValueIndex !== -1 && typeof rowData[netValueIndex] === 'number') {
                    itemGroups[itemCode].netValue += rowData[netValueIndex];
                }
                if (discountValueIndex !== -1 && typeof rowData[discountValueIndex] === 'number') {
                    itemGroups[itemCode].discountValue += rowData[discountValueIndex];
                }
                if (priceAfterDiscountIndex !== -1 && typeof rowData[priceAfterDiscountIndex] === 'number') {
                    itemGroups[itemCode].priceAfterDiscount += rowData[priceAfterDiscountIndex];
                }
                if (returnsIndex !== -1 && typeof rowData[returnsIndex] === 'number') {
                    itemGroups[itemCode].returns += rowData[returnsIndex];
                }
                if (priceAfterReturnsIndex !== -1 && typeof rowData[priceAfterReturnsIndex] === 'number') {
                    itemGroups[itemCode].priceAfterReturns += rowData[priceAfterReturnsIndex];
                }
                if (netAfterDiscountReturnsIndex !== -1 && typeof rowData[netAfterDiscountReturnsIndex] === 'number') {
                    itemGroups[itemCode].netAfterDiscountReturns += rowData[netAfterDiscountReturnsIndex];
                }

                // معالجة التواريخ
                if (firstSaleDateIndex !== -1 && rowData[firstSaleDateIndex]) {
                    const currentDate = rowData[firstSaleDateIndex];
                    if (!itemGroups[itemCode].firstSaleDate || currentDate < itemGroups[itemCode].firstSaleDate) {
                        itemGroups[itemCode].firstSaleDate = currentDate;
                    }
                }

                if (lastSaleDateIndex !== -1 && rowData[lastSaleDateIndex]) {
                    const currentDate = rowData[lastSaleDateIndex];
                    if (!itemGroups[itemCode].lastSaleDate || currentDate > itemGroups[itemCode].lastSaleDate) {
                        itemGroups[itemCode].lastSaleDate = currentDate;
                    }
                }

                // جمع أنواع المبيعات
                if (salesTypeIndex !== -1 && rowData[salesTypeIndex]) {
                    itemGroups[itemCode].salesTypes.add(rowData[salesTypeIndex]);
                }

                itemGroups[itemCode].recordCount++;
            }
        }
    });

    // حساب المجاميع الكلية للمواد
    let totalItems = {
        netQuantity: 0,
        netValue: 0,
        discountValue: 0,
        priceAfterDiscount: 0,
        returns: 0,
        priceAfterReturns: 0,
        netAfterDiscountReturns: 0,
        recordCount: 0
    };

    Object.values(itemGroups).forEach(item => {
        totalItems.netQuantity += item.netQuantity;
        totalItems.netValue += item.netValue;
        totalItems.discountValue += item.discountValue;
        totalItems.priceAfterDiscount += item.priceAfterDiscount;
        totalItems.returns += item.returns;
        totalItems.priceAfterReturns += item.priceAfterReturns;
        totalItems.netAfterDiscountReturns += item.netAfterDiscountReturns;
        totalItems.recordCount += item.recordCount;
    });

    // إنشاء محتوى HTML للتقرير
    const currentDateTime = new Date();
    const formattedDateTime = formatDate(currentDateTime.toISOString().split('T')[0]) + ' ' +
        currentDateTime.toLocaleTimeString('en-GB', { hour12: false });

    // دالة لتنسيق الأرقام بدون فواصل وبدون أصفار عشرية
    function formatNumber(num, noRound = false) {
        if (noRound) {
            return Number(num).toFixed(3); // يطلع 3 منازل عشرية بالضبط
        }
        return Math.round(num).toString();
    }



    const htmlContent = `
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>تقرير مبيعات المواد</title>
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
            font-size: 10pt;
            line-height: 1.4;
            color: #2c3e50;
            background: white;
            direction: rtl;
        }

        .report-container {
            max-width: 100%;
            margin: 0 auto;
            background: white;
        }

        .report-header {
            background: #34495e;
            color: white;
            padding: 0px;
            text-align: center;
            border-bottom: 3px solid #2c3e50;
            margin-bottom: 20px;
        }

        .report-title {
            font-size: 20pt;
            font-weight: 700;
            margin-bottom: 8px;
        }

        .report-subtitle {
            font-size: 10pt;
            opacity: 0.95;
            margin: 3px 0;
        }

        .search-criteria {
            background: #f8f9fa;
            padding: 0px;
            border: 1px solid #dee2e6;
            margin-bottom: 20px;
            page-break-inside: avoid;
        }

        .criteria-title {
            font-size: 12pt;
            font-weight: 600;
            color: #2c3e50;
            margin-bottom: 12px;
            padding-bottom: 8px;
            border-bottom: 2px solid #34495e;
        }

        .criteria-grid {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 10px;
        }

        .criteria-item {
            background: white;
            padding: 8px 10px;
            border: 1px solid #dee2e6;
            font-size: 9pt;
        }

        .criteria-label {
            font-weight: 600;
            color: #7f8c8d;
            font-size: 8pt;
            margin-bottom: 3px;
        }

        .criteria-value {
            color: #2c3e50;
            font-size: 10pt;
            direction: ltr;
            text-align: right;
        }

        .section {
            margin-bottom: 25px;
            page-break-inside: avoid;
        }

        .section-title {
            font-size: 13pt;
            font-weight: 600;
            color: #2c3e50;
            margin-bottom: 12px;
            padding: 10px 15px;
            background: #ecf0f1;
            border-right: 4px solid #34495e;
            page-break-after: avoid;
        }

        .summary-stats {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 10px;
            margin-bottom: 20px;
            page-break-inside: avoid;
        }

        .stat-card {
            background: #34495e;
            color: white;
            padding: 12px;
            text-align: center;
            border: 1px solid #2c3e50;
        }

        .stat-title {
            font-size: 8pt;
            margin-bottom: 5px;
            opacity: 0.9;
        }

        .stat-value {
            font-size: 14pt;
            font-weight: 700;
            direction: ltr;
        }

        .data-table {
            width: 100%;
            border-collapse: collapse;
            margin-bottom: 20px;
            font-size: 8pt;
            page-break-inside: auto;
        }

        .data-table thead {
            page-break-after: avoid;
        }

        .data-table th {
            background: #34495e;
            color: white;
            padding: 8px 5px;
            text-align: center;
            font-weight: 600;
            border: 1px solid #2c3e50;
            font-size: 9pt;
        }

        .data-table td {
            padding: 6px 5px;
            text-align: center;
            border: 1px solid #dee2e6;
            page-break-inside: avoid;
        }

        .data-table tbody tr {
            page-break-inside: avoid;
        }

        .data-table tbody tr:nth-child(even) {
            background: #f8f9fa;
        }

        .total-row {
            background: #2c3e50 !important;
            color: white !important;
            font-weight: 700;
            page-break-inside: avoid;
        }

        .total-row td {
            background: inherit !important;
            color: inherit !important;
            border-color: #1a252f !important;
        }

        .numeric-cell {
            direction: ltr;
            text-align: center;
            font-family: 'Courier New', monospace;
            font-size: 9pt;
        }

        .report-footer {
            background: #ecf0f1;
            padding: 12px;
            text-align: center;
            color: #7f8c8d;
            font-size: 8pt;
            margin-top: 20px;
            border-top: 2px solid #34495e;
            page-break-inside: avoid;
        }

        @media print {
            body {
                print-color-adjust: exact;
                -webkit-print-color-adjust: exact;
            }
            
            .report-header, .stat-card, .data-table th, .total-row {
                print-color-adjust: exact;
                -webkit-print-color-adjust: exact;
            }
        }
    </style>
</head>
<body>
    <div class="report-container">
        <!-- رأس التقرير -->
        <header class="report-header">
            <h1 class="report-title">تقرير مبيعات المواد</h1>
            <p class="report-subtitle">تاريخ الإنشاء: ${formattedDateTime}</p>
            <p class="report-subtitle">طُبع بواسطة: ${userName}</p>
        </header>

        <!-- معايير البحث -->
        <section class="search-criteria">
            <h2 class="criteria-title">معايير البحث</h2>
            <div class="criteria-grid">
                <div class="criteria-item">
                    <div class="criteria-label">طُبع بواسطة</div>
                    <div class="criteria-value">${userName}</div>
                </div>
                ${itemNumber ? `
                <div class="criteria-item">
                    <div class="criteria-label">رقم المادة</div>
                    <div class="criteria-value">${itemNumber}</div>
                </div>` : ''}
                ${agreementNumber && agreementNumber !== '-- اختر رقم الاتفاقية --' ? `
                <div class="criteria-item">
                    <div class="criteria-label">رقم الاتفاقية</div>
                    <div class="criteria-value">${agreementNumber}</div>
                </div>` : ''}
                <div class="criteria-item">
                    <div class="criteria-label">تاريخ من</div>
                    <div class="criteria-value">${formattedFromDate || 'غير محدد'}</div>
                </div>
                <div class="criteria-item">
                    <div class="criteria-label">تاريخ إلى</div>
                    <div class="criteria-value">${formattedToDate || 'غير محدد'}</div>
                </div>
                <div class="criteria-item">
                    <div class="criteria-label">عدد المواد</div>
                    <div class="criteria-value">${Object.keys(itemGroups).length}</div>
                </div>
                <div class="criteria-item">
                    <div class="criteria-label">إجمالي السجلات</div>
                    <div class="criteria-value">${totalItems.recordCount}</div>
                </div>
            </div>
        </section>

        <!-- إحصائيات سريعة -->
        <section class="summary-stats">
            <div class="stat-card">
                <div class="stat-title">إجمالي الكمية الصافية</div>
                <div class="stat-value">${formatNumber(totalItems.netQuantity)}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">إجمالي القيمة الصافية</div>
                <div class="stat-value">${formatNumber(totalItems.netValue)}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">إجمالي الخصم</div>
                <div class="stat-value">${formatNumber(totalItems.discountValue)}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">الصافي النهائي</div>
                <div class="stat-value">${formatNumber(totalItems.netAfterDiscountReturns)}</div>
            </div>
        </section>

        <!-- تقرير المواد -->
        <section class="section">
            <h2 class="section-title">تقرير المواد المجمع</h2>
            <table class="data-table">
                <thead>
                    <tr>
                        <th>رقم المادة</th>
                        <th>الكمية الصافية</th>
                        <th>القيمة الصافية</th>
                        <th>قيمة الخصم</th>
                        <th>السعر بعد الخصم</th>
                        <th>المرتجعات</th>
                        <th>السعر بعد المرتجعات</th>
                        <th>الصافي النهائي</th>
                        <th>تاريخ أول بيع</th>
                        <th>تاريخ آخر بيع</th>
                        <th>نوع المبيعات</th>
                        <th>عدد السجلات</th>
                    </tr>
                </thead>
                <tbody>
                    ${Object.values(itemGroups).sort((a, b) => a.itemCode.localeCompare(b.itemCode)).map(item => `
                        <tr>
                            <td>${item.itemCode}</td>
                            <td class="numeric-cell">${formatNumber(item.netQuantity)}</td>
                            <td class="numeric-cell">${formatNumber(item.netValue)}</td>
                            <td class="numeric-cell">${formatNumber(item.discountValue)}</td>
                            <td class="numeric-cell">${formatNumber(item.priceAfterDiscount)}</td>
                            <td class="numeric-cell">${formatNumber(item.returns)}</td>
                            <td class="numeric-cell">${formatNumber(item.priceAfterReturns)}</td>
                            <td class="numeric-cell">${formatNumber(item.netAfterDiscountReturns)}</td>
                            <td class="numeric-cell">${item.firstSaleDate ? formatDate(item.firstSaleDate) : ''}</td>
                            <td class="numeric-cell">${item.lastSaleDate ? formatDate(item.lastSaleDate) : ''}</td>
                            <td>${Array.from(item.salesTypes).join(', ') || ''}</td>
                            <td class="numeric-cell">${item.recordCount}</td>
                        </tr>
                    `).join('')}
                   <tr class="total-row">
    <td>المجموع الكلي</td>
    <td class="numeric-cell">${formatNumber(totalItems.netQuantity, true)}</td>
    <td class="numeric-cell">${formatNumber(totalItems.netValue, true)}</td>
    <td class="numeric-cell">${formatNumber(totalItems.discountValue, true)}</td>
    <td class="numeric-cell">${formatNumber(totalItems.priceAfterDiscount, true)}</td>
    <td class="numeric-cell">${formatNumber(totalItems.returns, true)}</td>
    <td class="numeric-cell">${formatNumber(totalItems.priceAfterReturns, true)}</td>
    <td class="numeric-cell">${formatNumber(totalItems.netAfterDiscountReturns, true)}</td>
    <td colspan="3"></td>
    <td class="numeric-cell">${Object.keys(itemGroups).length}</td>
</tr>

                </tbody>
            </table>
        </section>

        <!-- تذييل التقرير -->
        <footer class="report-footer">
            <p>تم إنشاء هذا التقرير في: ${formattedDateTime} | طُبع بواسطة: ${userName}</p>
            <p>نظام إدارة الطلبات الإلكترونية - MCE</p>
        </footer>
    </div>
</body>
</html>
    `;

    // تحميل الملف
    const now = new Date();
    const dateStr = formatDate(now.toISOString().split('T')[0]).replace(/\//g, '-');
    const timeStr = now.toLocaleTimeString('en-GB', { hour12: false }).replace(/:/g, '-');
    const filename = `تقرير_مبيعات_المواد_${dateStr}_${timeStr}.html`;

    const blob = new Blob([htmlContent], { type: 'text/html;charset=utf-8' });
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = filename;
    link.click();
    URL.revokeObjectURL(link.href);

    console.log('تم تحميل التقرير بنجاح:', filename);
}

function printReport() {
    const table = document.querySelector('.table');
    if (!table) {
        alert('لا توجد بيانات لطباعة التقرير');
        return;
    }

    // جمع معلومات البحث
    const fromDateInput = document.querySelector('input[name="FromDate"]');
    const toDateInput = document.querySelector('input[name="ToDate"]');
    const itemNumberInput = document.querySelector('input[name="ItemNumber"]');
    const agreementSelect = document.querySelector('select[name="AgreementNumber1"]');

    const fromDate = fromDateInput ? fromDateInput.value : '';
    const toDate = toDateInput ? toDateInput.value : '';
    const itemNumber = itemNumberInput ? itemNumberInput.value : '';
    const agreementNumber = agreementSelect ? agreementSelect.options[agreementSelect.selectedIndex].text : '';

    // تنسيق التاريخ
    function formatDate(dateStr) {
        if (!dateStr) return 'غير محدد';
        const date = new Date(dateStr);
        const day = String(date.getDate()).padStart(2, '0');
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const year = date.getFullYear();
        return `${day}/${month}/${year}`;
    }

    // دالة لتنسيق الأرقام بدون فواصل
    function formatNumber(num) {
        if (typeof num === 'string') {
            const parsed = parseFloat(num.replace(/,/g, ''));
            if (!isNaN(parsed)) return Math.round(parsed).toString();
            return num;
        }
        return Math.round(num).toString();
    }

    // جمع بيانات الجدول
    const headers = [];
    table.querySelectorAll('thead th').forEach(th => {
        headers.push(th.textContent.trim());
    });

    const rows = [];
    table.querySelectorAll('tbody tr').forEach(tr => {
        if (tr.style.display !== 'none') {
            const row = [];
            tr.querySelectorAll('td').forEach(td => {
                row.push(td.textContent.trim());
            });
            rows.push(row);
        }
    });

    // جمع بيانات المجاميع
    const totalsRow = [];
    const tfootRow = table.querySelector('tfoot tr');
    if (tfootRow) {
        tfootRow.querySelectorAll('td').forEach(td => {
            totalsRow.push(td.textContent.trim());
        });
    }

    // إنشاء محتوى HTML للطباعة
    const currentDateTime = new Date();
    const formattedDateTime = formatDate(currentDateTime.toISOString().split('T')[0]) + ' ' +
        currentDateTime.toLocaleTimeString('en-GB', { hour12: false });

    const htmlContent = `
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>تقرير مبيعات المواد</title>
    <style>
        @import url('https://fonts.googleapis.com/css2?family=Cairo:wght@300;400;600;700&display=swap');
        
        * { margin: 0; padding: 0; box-sizing: border-box; }
        
        @page {
            size: A4;
            margin: 15mm;
        }
        
        body { 
            font-family: 'Cairo', sans-serif;
            font-size: 10pt;
            line-height: 1.4;
            color: #2c3e50;
            background: white;
            direction: rtl;
        }
        
        .container { 
            max-width: 100%;
            margin: 0 auto;
            background: white;
        }
        
        .header {
            background: #34495e;
            color: white;
            padding: 20px;
            text-align: center;
            border-bottom: 3px solid #2c3e50;
            margin-bottom: 20px;
            page-break-after: avoid;
        }
        
        .header h1 { font-size: 20pt; font-weight: 700; margin-bottom: 8px; }
        .header p { font-size: 10pt; opacity: 0.95; margin: 3px 0; }
        
        .info-section {
            background: #f8f9fa;
            padding: 15px;
            border: 1px solid #dee2e6;
            margin-bottom: 20px;
            page-break-inside: avoid;
        }
        
        .info-title { 
            font-size: 12pt;
            font-weight: 600;
            color: #2c3e50;
            margin-bottom: 12px;
            padding-bottom: 8px;
            border-bottom: 2px solid #34495e;
        }
        
        .info-grid {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 10px;
        }
        
        .info-item {
            background: white;
            padding: 8px 10px;
            border: 1px solid #dee2e6;
            font-size: 9pt;
        }
        
        .info-label {
            font-weight: 600;
            color: #7f8c8d;
            font-size: 8pt;
            margin-bottom: 3px;
        }
        
        .info-value {
            color: #2c3e50;
            font-size: 10pt;
        }
        
        table {
            width: 100%;
            border-collapse: collapse;
            margin: 20px 0;
            font-size: 8pt;
            page-break-inside: auto;
        }
        
        thead {
            page-break-after: avoid;
        }
        
        th {
            background: #34495e;
            color: white;
            padding: 8px 5px;
            text-align: center;
            font-weight: 600;
            border: 1px solid #2c3e50;
            font-size: 9pt;
        }
        
        td {
            padding: 6px 5px;
            text-align: center;
            border: 1px solid #dee2e6;
        }
        
        tbody tr {
            page-break-inside: avoid;
        }
        
        tbody tr:nth-child(even) { background: #f8f9fa; }
        
        tfoot td {
            background: #2c3e50;
            color: white;
            font-weight: 700;
            border: 1px solid #1a252f;
        }
        
        .numeric-cell {
            direction: ltr;
            text-align: center;
            font-family: 'Courier New', monospace;
            font-size: 9pt;
        }
        
        .footer {
            background: #ecf0f1;
            padding: 12px;
            text-align: center;
            color: #7f8c8d;
            font-size: 8pt;
            margin-top: 20px;
            border-top: 2px solid #34495e;
            page-break-inside: avoid;
        }
        
        @media print {
            body {
                print-color-adjust: exact;
                -webkit-print-color-adjust: exact;
            }
            
            .header, th, tfoot td {
                print-color-adjust: exact;
                -webkit-print-color-adjust: exact;
            }
        }
    </style>
</head>
<body>
    <div class="container">
        <div class="header">
            <h1>تقرير مبيعات المواد</h1>
            <p>تاريخ الإنشاء: ${formattedDateTime}</p>
            <p>طُبع بواسطة: ${currentUserName}</p>
        </div>

        <div class="info-section">
            <div class="info-title">معايير البحث</div>
            <div class="info-grid">
                <div class="info-item">
                    <div class="info-label">طُبع بواسطة</div>
                    <div class="info-value">${currentUserName}</div>
                </div>
                <div class="info-item">
                    <div class="info-label">تاريخ الطباعة</div>
                    <div class="info-value">${formattedDateTime}</div>
                </div>
                ${itemNumber ? `
                <div class="info-item">
                    <div class="info-label">رقم المادة</div>
                    <div class="info-value">${itemNumber}</div>
                </div>` : ''}
                ${agreementNumber && agreementNumber !== '-- اختر رقم الاتفاقية --' ? `
                <div class="info-item">
                    <div class="info-label">رقم الاتفاقية</div>
                    <div class="info-value">${agreementNumber}</div>
                </div>` : ''}
                <div class="info-item">
                    <div class="info-label">من تاريخ</div>
                    <div class="info-value">${formatDate(fromDate)}</div>
                </div>
                <div class="info-item">
                    <div class="info-label">إلى تاريخ</div>
                    <div class="info-value">${formatDate(toDate)}</div>
                </div>
                <div class="info-item">
                    <div class="info-label">عدد السجلات</div>
                    <div class="info-value">${rows.length}</div>
                </div>
            </div>
        </div>

        <table>
            <thead>
                <tr>
                    ${headers.map(h => `<th>${h}</th>`).join('')}
                </tr>
            </thead>
            <tbody>
                ${rows.map(row => `
                    <tr>
                        ${row.map((cell, idx) => {
        const isNumeric = !isNaN(parseFloat(cell.replace(/,/g, ''))) && cell !== '';
        return `<td class="${isNumeric ? 'numeric-cell' : ''}">${formatNumber(cell)}</td>`;
    }).join('')}
                    </tr>
                `).join('')}
            </tbody>
            ${totalsRow.length > 0 ? `
            <tfoot>
                <tr>
                    ${totalsRow.map((cell, idx) => {
        const isNumeric = !isNaN(parseFloat(cell.replace(/,/g, ''))) && cell !== '';
        return `<td class="${isNumeric ? 'numeric-cell' : ''}">${formatNumber(cell)}</td>`;
    }).join('')}
                </tr>
            </tfoot>` : ''}
        </table>

        <div class="footer">
            <p>طُبع بواسطة: ${currentUserName} | تاريخ الطباعة: ${formattedDateTime}</p>
            <p>نظام إدارة الطلبات الإلكترونية - MCE</p>
        </div>
    </div>

    <script>
        window.onload = function() {
            setTimeout(function() {
                window.print();
            }, 500);
        };
    </script>
</body>
</html>
    `;

    // فتح نافذة جديدة وطباعة
    const printWindow = window.open('', '_blank', 'width=1200,height=900');
    if (printWindow) {
        printWindow.document.write(htmlContent);
        printWindow.document.close();

        const dateStr = formatDate(new Date().toISOString().split('T')[0]).replace(/\//g, '-');
        printWindow.document.title = `تقرير_مبيعات_${currentUserName}_${dateStr}`;

        console.log('تم إنشاء التقرير بنجاح بواسطة:', currentUserName);
    } else {
        alert('يرجى السماح بفتح النوافذ المنبثقة لطباعة التقرير');
    }
}