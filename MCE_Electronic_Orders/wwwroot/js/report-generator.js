// إضافة دالة إنشاء التقرير HTML إلى الكود الموجود
<script src="https://cdnjs.cloudflare.com/ajax/libs/jspdf/2.5.1/jspdf.umd.min.js"></script>
function generateHTMLReport() {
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

    // تحويل التواريخ إلى التنسيق العربي
    function formatArabicDate(dateString) {
        if (!dateString) return '';
        const date = new Date(dateString);
        return date.toLocaleDateString('ar-EG', {
            year: 'numeric',
            month: '2-digit',
            day: '2-digit'
        });
    }

    const arabicFromDate = formatArabicDate(fromDate);
    const arabicToDate = formatArabicDate(toDate);

    // جمع بيانات الجدول وتجميعها
    const headers = [];
    const headerCells = table.querySelectorAll('thead th');
    headerCells.forEach(cell => {
        headers.push(cell.textContent.trim());
    });

    // العثور على فهارس الأعمدة
    const branchNoIndex = headers.findIndex(h => h.includes('رقم السوق'));
    const marketNameIndex = headers.findIndex(h => h.includes('اسم السوق'));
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

    // تجميع البيانات حسب السوق
    const marketGroups = {};
    const itemGroups = {};
    const rows = table.querySelectorAll('tbody tr');

    rows.forEach(row => {
        if (row.style.display !== 'none') {
            const cells = row.querySelectorAll('td');
            const rowData = [];
            let marketKey = '';
            let marketName = '';
            let itemCode = '';

            cells.forEach((cell, index) => {
                let cellValue = cell.textContent.trim();

                if (index === branchNoIndex) marketKey = cellValue;
                if (index === marketNameIndex) marketName = cellValue;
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

            // تجميع البيانات حسب السوق
            const groupKey = `${marketKey}_${marketName}`;
            if (!marketGroups[groupKey]) {
                marketGroups[groupKey] = {
                    marketNumber: marketKey,
                    marketName: marketName,
                    netQuantity: 0,
                    netValue: 0,
                    discountValue: 0,
                    priceAfterDiscount: 0,
                    returns: 0,
                    priceAfterReturns: 0,
                    netAfterDiscountReturns: 0,
                    recordCount: 0
                };
            }

            // جمع القيم الرقمية للأسواق
            if (netQuantityIndex !== -1 && typeof rowData[netQuantityIndex] === 'number') {
                marketGroups[groupKey].netQuantity += rowData[netQuantityIndex];
            }
            if (netValueIndex !== -1 && typeof rowData[netValueIndex] === 'number') {
                marketGroups[groupKey].netValue += rowData[netValueIndex];
            }
            if (discountValueIndex !== -1 && typeof rowData[discountValueIndex] === 'number') {
                marketGroups[groupKey].discountValue += rowData[discountValueIndex];
            }
            if (priceAfterDiscountIndex !== -1 && typeof rowData[priceAfterDiscountIndex] === 'number') {
                marketGroups[groupKey].priceAfterDiscount += rowData[priceAfterDiscountIndex];
            }
            if (returnsIndex !== -1 && typeof rowData[returnsIndex] === 'number') {
                marketGroups[groupKey].returns += rowData[returnsIndex];
            }
            if (priceAfterReturnsIndex !== -1 && typeof rowData[priceAfterReturnsIndex] === 'number') {
                marketGroups[groupKey].priceAfterReturns += rowData[priceAfterReturnsIndex];
            }
            if (netAfterDiscountReturnsIndex !== -1 && typeof rowData[netAfterDiscountReturnsIndex] === 'number') {
                marketGroups[groupKey].netAfterDiscountReturns += rowData[netAfterDiscountReturnsIndex];
            }

            marketGroups[groupKey].recordCount++;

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

    // حساب المجاميع الكلية للأسواق
    let totalMarkets = {
        netQuantity: 0,
        netValue: 0,
        discountValue: 0,
        priceAfterDiscount: 0,
        returns: 0,
        priceAfterReturns: 0,
        netAfterDiscountReturns: 0,
        recordCount: 0
    };

    Object.values(marketGroups).forEach(market => {
        totalMarkets.netQuantity += market.netQuantity;
        totalMarkets.netValue += market.netValue;
        totalMarkets.discountValue += market.discountValue;
        totalMarkets.priceAfterDiscount += market.priceAfterDiscount;
        totalMarkets.returns += market.returns;
        totalMarkets.priceAfterReturns += market.priceAfterReturns;
        totalMarkets.netAfterDiscountReturns += market.netAfterDiscountReturns;
        totalMarkets.recordCount += market.recordCount;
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
    const currentDateTime = new Date().toLocaleString('ar-EG', {
        year: 'numeric',
        month: '2-digit',
        day: '2-digit',
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit'
    });

    const htmlContent = `
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>تقرير مبيعات الأسواق</title>
    <style>
        @import url('https://fonts.googleapis.com/css2?family=Cairo:wght@300;400;600;700&display=swap');
        
        * {
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }

        body {
            font-family: 'Cairo', sans-serif;
            line-height: 1.6;
            color: #333;
            background: #f8f9fa;
            direction: rtl;
        }

        .report-container {
            max-width: 1200px;
            margin: 0 auto;
            background: white;
            box-shadow: 0 0 20px rgba(0,0,0,0.1);
        }

        .report-header {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 30px;
            text-align: center;
            page-break-after: avoid;
        }

        .report-title {
            font-size: 28px;
            font-weight: 700;
            margin-bottom: 10px;
            text-shadow: 2px 2px 4px rgba(0,0,0,0.3);
        }

        .report-subtitle {
            font-size: 16px;
            opacity: 0.9;
        }

        .search-criteria {
            background: #f8f9fa;
            padding: 25px;
            border-left: 5px solid #667eea;
            margin: 20px;
            border-radius: 8px;
            page-break-after: avoid;
        }

        .criteria-title {
            font-size: 20px;
            font-weight: 600;
            color: #495057;
            margin-bottom: 15px;
            display: flex;
            align-items: center;
        }

        .criteria-title::before {
            content: '📊';
            margin-left: 10px;
        }

        .criteria-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
            gap: 15px;
        }

        .criteria-item {
            background: white;
            padding: 12px 15px;
            border-radius: 6px;
            border: 1px solid #dee2e6;
        }

        .criteria-label {
            font-weight: 600;
            color: #6c757d;
            font-size: 14px;
        }

        .criteria-value {
            color: #495057;
            font-size: 16px;
            margin-top: 4px;
        }

        .section {
            margin: 20px;
            page-break-before: auto;
        }

        .section-title {
            font-size: 22px;
            font-weight: 600;
            color: #495057;
            margin-bottom: 20px;
            padding: 15px 20px;
            background: linear-gradient(90deg, #e3f2fd 0%, #bbdefb 100%);
            border-radius: 8px;
            border-right: 4px solid #2196F3;
            page-break-after: avoid;
        }

        .data-table {
            width: 100%;
            border-collapse: collapse;
            margin-bottom: 30px;
            font-size: 14px;
            background: white;
            border-radius: 8px;
            overflow: hidden;
            box-shadow: 0 2px 8px rgba(0,0,0,0.1);
        }

        .data-table th {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 15px 10px;
            text-align: center;
            font-weight: 600;
            border: 1px solid #5a67d8;
        }

        .data-table td {
            padding: 12px 10px;
            text-align: center;
            border: 1px solid #dee2e6;
            background: #fff;
        }

        .data-table tbody tr:nth-child(even) {
            background: #f8f9fa;
        }

        .data-table tbody tr:hover {
            background: #e3f2fd;
            transition: background-color 0.3s ease;
        }

        .total-row {
            background: linear-gradient(135deg, #28a745 0%, #20c997 100%) !important;
            color: white !important;
            font-weight: 700;
        }

        .total-row td {
            background: inherit !important;
            color: inherit !important;
            border-color: #1e7e34 !important;
        }

        .numeric-cell {
            font-family: 'Cairo', monospace;
            font-weight: 500;
            color: #495057;
        }

        .report-footer {
            background: #f8f9fa;
            padding: 20px;
            text-align: center;
            color: #6c757d;
            font-size: 14px;
            margin-top: 30px;
            border-top: 2px solid #dee2e6;
        }

        .page-break {
            page-break-before: always;
        }

        @media print {
            body {
                background: white !important;
                -webkit-print-color-adjust: exact;
                print-color-adjust: exact;
            }
            
            .report-container {
                box-shadow: none !important;
            }
            
            .data-table {
                box-shadow: none !important;
            }
            
            .section-title, .report-header {
                page-break-after: avoid !important;
            }
            
            .data-table thead {
                page-break-after: avoid !important;
            }
            
            .data-table tbody tr {
                page-break-inside: avoid !important;
            }
        }

        .summary-stats {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 15px;
            margin: 20px 0;
        }

        .stat-card {
            background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%);
            color: white;
            padding: 20px;
            border-radius: 10px;
            text-align: center;
            box-shadow: 0 4px 6px rgba(0,0,0,0.1);
        }

        .stat-title {
            font-size: 14px;
            opacity: 0.9;
            margin-bottom: 8px;
        }

        .stat-value {
            font-size: 22px;
            font-weight: 700;
        }
    </style>
</head>
<body>
    <div class="report-container">
        <!-- رأس التقرير -->
        <header class="report-header">
            <h1 class="report-title">تقرير مبيعات الأسواق</h1>
            <p class="report-subtitle">تم إنشاؤه في: ${currentDateTime}</p>
        </header>

        <!-- معايير البحث -->
        <section class="search-criteria">
            <h2 class="criteria-title">معايير البحث</h2>
            <div class="criteria-grid">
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
                    <div class="criteria-value">${arabicFromDate || 'غير محدد'}</div>
                </div>
                <div class="criteria-item">
                    <div class="criteria-label">تاريخ إلى</div>
                    <div class="criteria-value">${arabicToDate || 'غير محدد'}</div>
                </div>
                <div class="criteria-item">
                    <div class="criteria-label">عدد الأسواق المختارة</div>
                    <div class="criteria-value">${Object.keys(marketGroups).length} سوق</div>
                </div>
                <div class="criteria-item">
                    <div class="criteria-label">إجمالي عدد السجلات</div>
                    <div class="criteria-value">${totalMarkets.recordCount} سجل</div>
                </div>
            </div>
        </section>

        <!-- إحصائيات سريعة -->
        <section class="summary-stats">
            <div class="stat-card">
                <div class="stat-title">إجمالي الكمية الصافية</div>
                <div class="stat-value">${totalMarkets.netQuantity.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">إجمالي القيمة الصافية</div>
                <div class="stat-value">${totalMarkets.netValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">إجمالي الخصم</div>
                <div class="stat-value">${totalMarkets.discountValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</div>
            </div>
            <div class="stat-card">
                <div class="stat-title">الصافي النهائي</div>
                <div class="stat-value">${totalMarkets.netAfterDiscountReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</div>
            </div>
        </section>

        <!-- تقرير الأسواق -->
        <section class="section">
            <h2 class="section-title">🏪 تقرير الأسواق المجمع</h2>
            <table class="data-table">
                <thead>
                    <tr>
                        <th>رقم السوق</th>
                        <th>اسم السوق</th>
                        <th>الكمية الصافية</th>
                        <th>القيمة الصافية</th>
                        <th>قيمة الخصم</th>
                        <th>السعر بعد الخصم</th>
                        <th>المرتجعات</th>
                        <th>السعر بعد المرتجعات</th>
                        <th>الصافي النهائي</th>
                        <th>عدد السجلات</th>
                    </tr>
                </thead>
                <tbody>
                    ${Object.values(marketGroups).map(market => `
                        <tr>
                            <td>${market.marketNumber}</td>
                            <td>${market.marketName}</td>
                            <td class="numeric-cell">${market.netQuantity.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${market.netValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${market.discountValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${market.priceAfterDiscount.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${market.returns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${market.priceAfterReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${market.netAfterDiscountReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${market.recordCount}</td>
                        </tr>
                    `).join('')}
                    <tr class="total-row">
                        <td colspan="2">المجموع الكلي</td>
                        <td class="numeric-cell">${totalMarkets.netQuantity.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalMarkets.netValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalMarkets.discountValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalMarkets.priceAfterDiscount.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalMarkets.returns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalMarkets.priceAfterReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalMarkets.netAfterDiscountReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalMarkets.recordCount}</td>
                    </tr>
                </tbody>
            </table>
        </section>

        ${Object.keys(itemGroups).length > 0 ? `
        <!-- تقرير المواد -->
        <section class="section page-break">
            <h2 class="section-title">📦 تقرير المواد المجمع</h2>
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
                            <td class="numeric-cell">${item.netQuantity.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${item.netValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${item.discountValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${item.priceAfterDiscount.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${item.returns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${item.priceAfterReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td class="numeric-cell">${item.netAfterDiscountReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                            <td>${item.firstSaleDate || ''}</td>
                            <td>${item.lastSaleDate || ''}</td>
                            <td>${Array.from(item.salesTypes).join(', ') || ''}</td>
                            <td class="numeric-cell">${item.recordCount}</td>
                        </tr>
                    `).join('')}
                    <tr class="total-row">
                        <td>المجموع الكلي</td>
                        <td class="numeric-cell">${totalItems.netQuantity.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalItems.netValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalItems.discountValue.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalItems.priceAfterDiscount.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalItems.returns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalItems.priceAfterReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td class="numeric-cell">${totalItems.netAfterDiscountReturns.toLocaleString('ar-EG', { maximumFractionDigits: 2 })}</td>
                        <td colspan="3"></td>
                        <td class="numeric-cell">${Object.keys(itemGroups).length}</td>
                    </tr>
                </tbody>
            </table>
        </section>
        ` : ''}

        <!-- تذييل التقرير -->
        <footer class="report-footer">
            <p>تم إنشاء هذا التقرير بتاريخ: ${currentDateTime}</p>
            <p>نظام إدارة الطلبات الإلكترونية - MCE</p>
        </footer>
    </div>

    <script>
        // طباعة التقرير تلقائياً عند فتحه
        window.onload = function() {
            // إضافة تأخير بسيط للتأكد من تحميل الخطوط والأنماط
            setTimeout(function() {
                window.print();
            }, 500);
        };
    </script>
</body>
</html>
    `;

    // إنشاء نافذة جديدة وكتابة محتوى HTML
    const reportWindow = window.open('', '_blank', 'width=1200,height=800');
    reportWindow.document.write(htmlContent);
    reportWindow.document.close();

    // إعطاء عنوان للتقرير
    const now = new Date();
    const dateStr = now.toLocaleDateString('ar-EG').replace(/\//g, '-');
    const timeStr = now.toLocaleTimeString('ar-EG', { hour12: false }).replace(/:/g, '-');
    reportWindow.document.title = `تقرير_مبيعات_الأسواق_${dateStr}_${timeStr}`;

    console.log('تم إنشاء التقرير بنجاح');
}