// دالة محسّنة لتحميل التقرير كملف HTML - مع إصلاح مشكلة البيانات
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
    const selectedMarkets = [];
    const selectedMarketInputs = document.querySelectorAll('input[name="SelectedMarketId"]');
    selectedMarketInputs.forEach(input => {
        if (input.value) {
            selectedMarkets.push(input.value);
        }
    });

    // الحصول على أسماء الأسواق المختارة
    const marketNames = [];
    const marketCheckboxes = document.querySelectorAll('.market-checkbox:checked');
    marketCheckboxes.forEach(checkbox => {
        if (checkbox.id !== 'selectAll') {
            const label = document.querySelector(`label[for="${checkbox.id}"]`);
            if (label) {
                marketNames.push(label.textContent.trim());
            }
        }
    });

    // إذا تم تحديد "تحديد الكل"
    const selectAllChecked = document.querySelector('#selectAll')?.checked;
    let marketsDisplayText = '';

    if (selectAllChecked) {
        marketsDisplayText = 'جميع الأسواق';
    } else if (marketNames.length > 0) {
        marketsDisplayText = marketNames.join('، ');
    } else {
        marketsDisplayText = 'لم يتم اختيار أي سوق';
    }

    console.log('معايير البحث:', {
        itemNumber,
        agreementNumber,
        fromDate,
        toDate,
        selectedMarkets: selectedMarkets.length,
        marketNames: marketNames.length,
        marketsDisplayText
    });

    // دالة لتحويل التاريخ
    function formatDate(dateString) {
        if (!dateString || dateString === '' || dateString === 'N/A' || dateString === '-') {
            return '';
        }

        if (/^\d{2}\/\d{2}\/\d{4}$/.test(dateString)) {
            return dateString;
        }

        const date = new Date(dateString);
        if (isNaN(date.getTime())) {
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

    // جمع رؤوس الأعمدة وإنشاء خريطة للفهارس
    const headers = [];
    const headerCells = table.querySelectorAll('thead th');
    const columnMapping = {}; // خريطة لربط نوع العمود بفهرسه

    headerCells.forEach((cell, index) => {
        const headerText = cell.textContent.trim();
        headers.push(headerText);

        // ربط العمود بفهرسه بناءً على النص
        switch (headerText) {
            case 'رقم السوق':
                columnMapping.branchNo = index;
                break;
            case 'اسم السوق':
                columnMapping.marketName = index;
                break;
            case 'رقم المادة':
                columnMapping.itemCode = index;
                break;
            case 'اسم المادة':
                columnMapping.itemName = index;
                break;
            case 'الكمية الصافية':
                columnMapping.netQuantity = index;
                break;
            case 'القيمة الصافية':
                columnMapping.netValue = index;
                break;
            case 'قيمة الخصم':
                columnMapping.discountValue = index;
                break;
            case 'السعر بعد الخصم':
                columnMapping.priceAfterDiscount = index;
                break;
            case 'المرتجعات':
                columnMapping.returns = index;
                break;
            case 'السعر بعد المرتجعات':
                columnMapping.priceAfterReturns = index;
                break;
            case 'الصافي بعد الخصم المرتجعات':
                columnMapping.netAfterDiscountReturns = index;
                break;
            case 'تاريخ أول بيع':
                columnMapping.firstSaleDate = index;
                break;
            case 'تاريخ آخر بيع':
                columnMapping.lastSaleDate = index;
                break;
            case 'نوع المبيعات':
                columnMapping.salesType = index;
                break;
        }
    });

    console.log('رؤوس الأعمدة:', headers);
    console.log('خريطة الأعمدة:', columnMapping);

    // التحقق من وجود الأعمدة الأساسية
    if (columnMapping.itemCode === undefined) {
        alert('لم يتم العثور على عمود "رقم المادة" في الجدول. الأعمدة المتاحة: ' + headers.join(', '));
        console.error('عمود رقم المادة غير موجود. الأعمدة:', headers);
        return;
    }

    // دالة محسّنة لتحويل القيمة إلى رقم
    function parseNumericValue(value) {
        if (!value || value === '' || value === '-' || value === 'N/A') {
            return 0; // تغيير من null إلى 0
        }

        // تنظيف القيمة من الفواصل والمسافات
        let cleanValue = value.toString()
            .replace(/,/g, '')
            .replace(/\s/g, '')
            .replace(/\u200F/g, '')
            .replace(/\u200E/g, '')
            .replace(/\u00A0/g, '')
            .trim();

        const parsed = parseFloat(cleanValue);

        if (!isNaN(parsed) && isFinite(parsed)) {
            return parsed;
        }

        return 0; // تغيير من null إلى 0
    }

    // تجميع البيانات حسب رقم المادة (استخراج رقم المادة فقط من النص)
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

        // قراءة رقم المادة - استخراج الرقم واسم المادة
        const itemCodeCell = cells[columnMapping.itemCode]?.textContent.trim();
        const itemParts = itemCodeCell ? itemCodeCell.split(' ') : [];
        const itemCode = itemParts.length > 0 ? itemParts[0] : '';
        const itemName = itemParts.length > 1 ? itemParts.slice(1).join(' ') : '';

        if (!itemCode || itemCode === '') {
            console.warn(`الصف ${rowIndex} لا يحتوي على رقم مادة`);
            skippedRowsCount++;
            return;
        }

        // إنشاء مجموعة جديدة إذا لم تكن موجودة
        if (!itemGroups[itemCode]) {
            itemGroups[itemCode] = {
                itemCode: itemCode,
                itemName: itemName, // حفظ اسم المادة فقط (بدون الرقم)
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

        // قراءة وجمع القيم الرقمية
        const rowData = {
            netQuantity: parseNumericValue(cells[columnMapping.netQuantity]?.textContent),
            netValue: parseNumericValue(cells[columnMapping.netValue]?.textContent),
            discountValue: parseNumericValue(cells[columnMapping.discountValue]?.textContent),
            priceAfterDiscount: parseNumericValue(cells[columnMapping.priceAfterDiscount]?.textContent),
            returns: parseNumericValue(cells[columnMapping.returns]?.textContent),
            priceAfterReturns: parseNumericValue(cells[columnMapping.priceAfterReturns]?.textContent),
            netAfterDiscountReturns: parseNumericValue(cells[columnMapping.netAfterDiscountReturns]?.textContent),
            firstSaleDate: cells[columnMapping.firstSaleDate]?.textContent.trim(),
            lastSaleDate: cells[columnMapping.lastSaleDate]?.textContent.trim(),
            salesType: cells[columnMapping.salesType]?.textContent.trim()
        };

        // طباعة البيانات للصفوف الأولى للتشخيص
        if (rowIndex < 3) {
            console.log(`الصف ${rowIndex} - رقم المادة: ${itemCode}`, rowData);
        }

        // جمع القيم الرقمية
        itemGroups[itemCode].netQuantity += rowData.netQuantity;
        itemGroups[itemCode].netValue += rowData.netValue;
        itemGroups[itemCode].discountValue += rowData.discountValue;
        itemGroups[itemCode].priceAfterDiscount += rowData.priceAfterDiscount;
        itemGroups[itemCode].returns += rowData.returns;
        itemGroups[itemCode].priceAfterReturns += rowData.priceAfterReturns;
        itemGroups[itemCode].netAfterDiscountReturns += rowData.netAfterDiscountReturns;

        // معالجة التواريخ
        if (rowData.firstSaleDate && rowData.firstSaleDate !== '') {
            if (!itemGroups[itemCode].firstSaleDate || rowData.firstSaleDate < itemGroups[itemCode].firstSaleDate) {
                itemGroups[itemCode].firstSaleDate = rowData.firstSaleDate;
            }
        }

        if (rowData.lastSaleDate && rowData.lastSaleDate !== '') {
            if (!itemGroups[itemCode].lastSaleDate || rowData.lastSaleDate > itemGroups[itemCode].lastSaleDate) {
                itemGroups[itemCode].lastSaleDate = rowData.lastSaleDate;
            }
        }

        // جمع أنواع المبيعات
        if (rowData.salesType && rowData.salesType !== '') {
            itemGroups[itemCode].salesTypes.add(rowData.salesType);
        }

        itemGroups[itemCode].recordCount++;
        processedRowsCount++;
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

    // طباعة عينة من البيانات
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

        // في قسم معايير البحث في محتوى HTML، أضف هذا العنصر:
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
        <!-- إضافة معيار الأسواق المختارة -->
        <div class="criteria-item">
            <div class="criteria-label">الأسواق المختارة</div>
            <div class="criteria-value">${marketsDisplayText}</div>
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
                        <th>اسم المادة</th>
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
                            <td>${item.itemName}</td>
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
                        <td colspan="2">المجموع الكلي</td>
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