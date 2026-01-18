// charity-card-query.js
// JavaScript للتفاعلات في صفحة استعلامات بطاقات الخيرية

/**
 * تحميل التقرير المطلوب عبر AJAX
 */
function loadReport(reportType) {
    // إظهار شريط التحميل
    $('#loadingBar').show();
    $('#reportResults').html('');

    // جمع البيانات من النموذج
    const formData = {
        companyId: $('#CompanyId').val() || null,
        batchNo: $('#BatchNo').val() || null,
        marketId: $('#MarketId').val() || null,
        cardNo: $('#CardNo').val() || null,
        fromDate: $('#FromDate').val(),
        toDate: $('#ToDate').val(),
        zeroIn: $('#ZeroInOnly').is(':checked')
    };

    // تحديد URL الخاص بكل تقرير
    let url = '';
    let data = {};

    switch (reportType) {
        case 'AllCards':
            url = '/CharityCardQuery/AllCards';
            break;

        case 'CardsByBatch':
            url = '/CharityCardQuery/CardsByBatch';
            data = {
                companyId: formData.companyId,
                zeroIn: formData.zeroIn
            };
            break;

        case 'CardsByBatchAndAmount':
            url = '/CharityCardQuery/CardsByBatchAndAmount';
            data = {
                companyId: formData.companyId,
                batchNo: formData.batchNo
            };
            break;

        case 'NotInCardDetail':
            if (!formData.companyId) {
                alert('الرجاء إدخال رقم الشركة');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/NotInCardDetail';
            data = {
                companyId: formData.companyId,
                batchNo: formData.batchNo
            };
            break;

        case 'NotInCardSummary':
            if (!formData.companyId) {
                alert('الرجاء إدخال رقم الشركة');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/NotInCardSummary';
            data = {
                companyId: formData.companyId,
                batchNo: formData.batchNo
            };
            break;

        case 'SumByBatchNo':
            if (!formData.batchNo) {
                alert('الرجاء إدخال أول خانتين من رقم الدفعة');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/SumByBatchNo';
            data = {
                batchNo: formData.batchNo
            };
            break;

        case 'BetweenDates':
            if (!formData.fromDate || !formData.toDate) {
                alert('الرجاء إدخال التواريخ');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/BetweenDates';
            data = {
                fromDate: formData.fromDate,
                toDate: formData.toDate,
                companyId: formData.companyId,
                batchNo: formData.batchNo
            };
            break;

        case 'MarketsBetweenDates':
            if (!formData.fromDate || !formData.toDate) {
                alert('الرجاء إدخال التواريخ');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/MarketsBetweenDates';
            data = {
                fromDate: formData.fromDate,
                toDate: formData.toDate,
                marketId: formData.marketId
            };
            break;

        case 'ByDate':
            if (!formData.toDate) {
                alert('الرجاء إدخال التاريخ');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/ByDate';
            data = {
                toDate: formData.toDate
            };
            break;

        case 'SalesNotArrivedDetail':
            if (!formData.fromDate || !formData.toDate) {
                alert('الرجاء إدخال التواريخ');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/SalesNotArrivedDetail';
            data = {
                fromDate: formData.fromDate,
                toDate: formData.toDate,
                marketId: formData.marketId
            };
            break;

        case 'SalesNotArrivedSummary':
            if (!formData.fromDate || !formData.toDate) {
                alert('الرجاء إدخال التواريخ');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/SalesNotArrivedSummary';
            data = {
                fromDate: formData.fromDate,
                toDate: formData.toDate,
                marketId: formData.marketId
            };
            break;

        case 'SearchByMarket':
            if (!formData.marketId) {
                alert('الرجاء إدخال رقم السوق');
                $('#loadingBar').hide();
                return;
            }
            url = '/CharityCardQuery/SearchByMarket';
            data = {
                marketId: formData.marketId
            };
            break;

        default:
            alert('نوع التقرير غير معروف');
            $('#loadingBar').hide();
            return;
    }

    // إرسال الطلب عبر AJAX
    $.ajax({
        url: url,
        type: 'POST',
        data: data,
        success: function (response) {
            $('#loadingBar').hide();
            $('#reportResults').html(response);

            // التمرير إلى النتائج
            $('html, body').animate({
                scrollTop: $('#reportResults').offset().top - 100
            }, 500);
        },
        error: function (xhr, status, error) {
            $('#loadingBar').hide();

            let errorMessage = 'حدث خطأ أثناء تحميل التقرير';

            if (xhr.responseJSON && xhr.responseJSON.message) {
                errorMessage = xhr.responseJSON.message;
            }

            $('#reportResults').html(`
                <div class="alert alert-danger alert-dismissible fade show" role="alert">
                    <i class="fas fa-exclamation-triangle"></i> ${errorMessage}
                    <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
                </div>
            `);
        }
    });
}

/**
 * طباعة التقرير
 */
function printReport() {
    const printContents = document.getElementById('printableArea').innerHTML;
    const originalContents = document.body.innerHTML;

    document.body.innerHTML = `
        <html dir="rtl">
        <head>
            <title>طباعة التقرير</title>
            <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css" rel="stylesheet">
            <style>
                @media print {
                    body { direction: rtl; }
                    table { font-size: 12px; }
                    .table-bordered { border: 1px solid #000 !important; }
                    .table-bordered th, .table-bordered td { border: 1px solid #000 !important; }
                }
            </style>
        </head>
        <body>
            ${printContents}
        </body>
        </html>
    `;

    window.print();
    document.body.innerHTML = originalContents;
    location.reload();
}

/**
 * تصدير التقرير إلى Excel
 */
/**
 * تصدير التقرير إلى Excel - يرسل طلب للخادم
 */
function exportToExcel(reportType) {
    // جمع البيانات من النموذج
    const formData = {
        companyId: $('#CompanyId').val() || "",
        batchNo: $('#BatchNo').val() || "",
        marketId: $('#MarketId').val() || "",
        cardNo: $('#CardNo').val() || "",
        fromDate: $('#FromDate').val() || "",
        toDate: $('#ToDate').val() || "",
        zeroIn: $('#ZeroInOnly').is(':checked') ? "true" : "false"
    };

    // إضافة بيانات إضافية لتقرير طباعة الدفتر إذا لزم الأمر
    // (حالياً لا يتم استدعاؤه لهذه الجزئية ولكن للمستقبل)

    const parameters = JSON.stringify(formData);

    // إنشاء نموذج مخفي للإرسال
    var form = document.createElement("form");
    form.method = "POST";
    form.action = "/CharityCardQuery/ExportToExcel";
    form.style.display = "none";

    // إضافة نوع التقرير
    var inputReportType = document.createElement("input");
    inputReportType.type = "hidden";
    inputReportType.name = "reportType";
    inputReportType.value = reportType;
    form.appendChild(inputReportType);

    // إضافة المعاملات
    var inputParams = document.createElement("input");
    inputParams.type = "hidden";
    inputParams.name = "parameters";
    inputParams.value = parameters;
    form.appendChild(inputParams);

    // إضافة النموذج للصفحة وإرساله
    document.body.appendChild(form);
    form.submit();
    document.body.removeChild(form);
}

/**
 * تحميل تقرير طباعة الدفتر
 */
function loadPrintBookReport(marketId, bookNo, bookDate, enterDate) {
    console.log("loadPrintBookReport called", { marketId, bookNo, bookDate, enterDate });
    $('#loadingBar').show();
    $('#reportResults').html('');

    $.ajax({
        url: '/CharityCardQuery/PrintBook',
        type: 'POST',
        data: {
            marketId: marketId,
            bookNo: bookNo,
            bookDate: bookDate,
            enterDate: enterDate
        },
        success: function (response) {
            $('#loadingBar').hide();
            $('#reportResults').html(response);
            $('html, body').animate({
                scrollTop: $('#reportResults').offset().top - 100
            }, 500);
        },
        error: function (xhr) {
            $('#loadingBar').hide();
            let errorMessage = 'حدث خطأ أثناء تحميل التقرير';
            if (xhr.responseJSON && xhr.responseJSON.message) {
                errorMessage = xhr.responseJSON.message;
            }
            $('#reportResults').html(`
                <div class="alert alert-danger alert-dismissible fade show" role="alert">
                    <i class="fas fa-exclamation-triangle"></i> ${errorMessage}
                    <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
                </div>
            `);
        }
    });
}

/**
 * التحقق من صحة المدخلات عند الكتابة
 */
$(document).ready(function () {
    // السماح بالأرقام فقط في حقول الأرقام
    $('#CompanyId, #MarketId').on('input', function () {
        this.value = this.value.replace(/[^0-9]/g, '');
    });

    // تحديد طول رقم الدفعة
    $('#BatchNo').on('input', function () {
        this.value = this.value.replace(/[^0-9]/g, '').substring(0, 2);
    });

    // تعيين التواريخ الافتراضية
    if (!$('#FromDate').val()) {
        const oneMonthAgo = new Date();
        oneMonthAgo.setMonth(oneMonthAgo.getMonth() - 1);
        $('#FromDate').val(oneMonthAgo.toISOString().split('T')[0]);
    }

    if (!$('#ToDate').val()) {
        $('#ToDate').val(new Date().toISOString().split('T')[0]);
    }
});
