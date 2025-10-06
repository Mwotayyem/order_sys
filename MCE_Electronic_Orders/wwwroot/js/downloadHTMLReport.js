// دالة محسّنة لتحميل التقرير كملف HTML
function downloadHTMLReport(userName) {
    console.log('=== بدء عملية إنشاء التقرير ===');
    console.log('اسم المستخدم:', userName);

    const table = document.querySelector('.table');
    if (!table) {
        alert('لا توجد بيانات لإنشاء التقرير');
        console.error('لم يتم العثور على الجدول');
        return;
    }

    // التحقق من وجود صفوف في الجدول
    const allRows = table.querySelectorAll('tbody tr');
    if (allRows.length === 0) {
        alert('الجدول فارغ. لا توجد بيانات.');
        console.error('الجدول لا يحتوي على صفوف');
        return;
    }
    console.log('عدد الصفوف في الجدول:', allRows.length);

    // الحصول على معطيات البحث
    const itemNumber = document.querySelector('input[name="ItemNumber"]')?.value || '';
    const agreementNumber = document.querySelector('select[name="AgreementNumber1"]')?.selectedOptions[0]?.text || '';
    const fromDate = document.querySelector('input[name="FromDate"]')?.value || '';
    const toDate = document.querySelector('input[name="ToDate"]')?.value || '';

    console.log('معايير البحث:', { itemNumber, agreementNumber, fromDate, toDate });

    // دالة محسّنة لتحويل التاريخ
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
            // محاولة أخيرة: تحويل التاريخ بصيغة DD/MM/YYYY
            const parts = dateString.split('/');
            if (parts.length === 3) {
                const day = parseInt(parts[0], 10);
                const month = parseInt(parts[1], 10) - 1;
                const year = parseInt(parts[2], 10);

                const parsedDate = new Date(year, month, day);
                if (!isNaN(parsedDate.getTime())) {
                    const d = String(parsedDate.getDate()).padStart(2, '0');
                    const m = String(parsedDate.getMonth() + 1).padStart(2, '0');
                    const y = parsedDate.getFullYear();
                    return `${d}/${m}/${y}`;
                }
            }
            return '';
        }

        const day = String(date.getDate()).padStart(2, '0');
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const year = date.getFullYear();
        return `${day}/${month}/${year}`;
    }

    const formattedFromDate = formatDate(fromDate);
    const formattedToDate = formatDate(toDate);

    // جمع رؤوس الأعمدة
    const headers = [];
    const headerCells = table.querySelectorAll('thead th');
    headerCells.forEach(cell => {
        headers.push(cell.textContent.trim());
    });
    console.log('رؤوس الأعمدة:', headers);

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

    console.log('فهارس الأعمدة:', {
        itemCodeIndex,
        netQuantityIndex,
        netValueIndex,
        discountValueIndex,
        priceAfterDiscountIndex,
        returnsIndex,
        priceAfterReturnsIndex,
        netAfterDiscountReturnsIndex,
        firstSaleDateIndex,
        lastSaleDateIndex,
        salesTypeIndex
    });

    // دالة محسّنة لتحويل القيمة إلى رقم
    function parseNumericValue(value) {
        if (!value || value === '' || value === '-' || value === 'N/A') {
            return null;
        }

        // إزالة الفواصل والمسافات والأحرف غير المرئية
        let cleanValue = value.toString()
            .replace(/,/g, '')           // إزالة الفواصل
            .replace(/\s/g, '')          // إزالة المسافات
            .replace(/\u200F/g, '')      // إزالة Right-to-Left Mark
            .replace(/\u200E/g, '')      // إزالة Left-to-Right Mark
            .replace(/\u00A0/g, '')      // إزالة Non-breaking space
            .trim();
             
        // محاولة التحويل
        const parsed = parseFloat(cleanValue);

        if (!isNaN(parsed) && isFinite(parsed)) {
            return parsed;
        }

        return null;
    }

    // تجميع البيانات حسب رقم المادة
    const itemGroups = {};
    const rows = table.querySelectorAll('tbody tr');
    let processedRowsCount = 0;
    let skippedRowsCount = 0;

    rows.forEach((row, rowIndex) => {
        if (row.style.display === 'none') {
            skippedRowsCount++;
            return;
        }

        const cells = row.querySelectorAll('td');
        if (cells.length === 0) {
            console.warn(`الصف ${rowIndex} فارغ`);
            skippedRowsCount++;
            return;
        }

        const rowData = [];
        let itemCode = '';

        cells.forEach((cell, cellIndex) => {
            let cellValue = cell.textContent.trim();

            // حفظ رقم المادة
            if (cellIndex === itemCodeIndex) {
                itemCode = cellValue;
            }

            // محاولة تحويل القيمة إلى رقم
            const numericValue = parseNumericValue(cellValue);
            rowData.push(numericValue !== null ? numericValue : cellValue);

            // طباعة القيم للتشخيص (فقط للصفوف الأولى)
            if (rowIndex < 3 && (cellIndex === netQuantityIndex || cellIndex === netValueIndex)) {
                console.log(`الصف ${rowIndex}, العمود ${cellIndex}:`, {
                    original: cellValue,
                    parsed: numericValue
                });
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

            // جمع القيم الرقمية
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
            processedRowsCount++;
        } else {
            console.warn(`الصف ${rowIndex} لا يحتوي على رقم مادة صالح`);
            skippedRowsCount++;
        }
    });

    console.log('إحصائيات المعالجة:', {
        totalRows: rows.length,
        processedRows: processedRowsCount,
        skippedRows: skippedRowsCount,
        uniqueItems: Object.keys(itemGroups).length
    });

    // التحقق من وجود بيانات
    if (Object.keys(itemGroups).length === 0) {
        alert('لم يتم العثور على بيانات صالحة في الجدول');
        console.error('itemGroups فارغ - لا توجد بيانات للمعالجة');
        return;
    }

    // طباعة أول 3 مواد للتشخيص
    const firstItems = Object.values(itemGroups).slice(0, 3);
    console.log('عينة من البيانات المجمّعة:', firstItems);

    // حساب المجاميع الكلية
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

    console.log('المجاميع الكلية:', totalItems);

    // دالة لتنسيق الأرقام
    function formatNumber(num, decimals = 0) {
        if (num === null || num === undefined || isNaN(num)) {
            return '0';
        }

        if (decimals > 0) {
            return Number(num).toFixed(decimals);
        }

        return Math.round(num).toString();
    }

    // إنشاء محتوى HTML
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
            padding: 20px;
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
            padding: 15px;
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
        <header class="report-header">
            <h1 class="report-title">تقرير مبيعات المواد</h1>
            <p class="report-subtitle">تاريخ الإنشاء: ${formattedDateTime}</p>
            <p class="report-subtitle">طُبع بواسطة: ${userName}</p>
        </header>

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
                        <td class="numeric-cell">${formatNumber(totalItems.netQuantity, 3)}</td>
                        <td class="numeric-cell">${formatNumber(totalItems.netValue, 3)}</td>
                        <td class="numeric-cell">${formatNumber(totalItems.discountValue, 3)}</td>
                        <td class="numeric-cell">${formatNumber(totalItems.priceAfterDiscount, 3)}</td>
                        <td class="numeric-cell">${formatNumber(totalItems.returns, 3)}</td>
                        <td class="numeric-cell">${formatNumber(totalItems.priceAfterReturns, 3)}</td>
                        <td class="numeric-cell">${formatNumber(totalItems.netAfterDiscountReturns, 3)}</td>
                        <td colspan="3"></td>
                        <td class="numeric-cell">${Object.keys(itemGroups).length}</td>
                    </tr>
                </tbody>
            </table>
        </section>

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

    console.log('=== انتهت عملية إنشاء التقرير بنجاح ===');
    console.log('اسم الملف:', filename);
    console.log('عدد المواد:', Object.keys(itemGroups).length);
    console.log('إجمالي السجلات:', totalItems.recordCount);
}