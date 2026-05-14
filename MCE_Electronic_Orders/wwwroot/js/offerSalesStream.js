async function fetchOfferSalesReportSmart(searchModel, onComplete, onError) {
    const autoStreamDays = 30;
    const from = parseOfferSalesDate(searchModel.FromDate);
    const to = parseOfferSalesDate(searchModel.ToDate);
    const days = (to - from) / (1000 * 60 * 60 * 24);

    if (days > autoStreamDays) {
        await fetchOfferSalesWithStreaming(searchModel, onComplete, onError);
        return;
    }

    await fetchOfferSalesWithAjax(searchModel, onComplete, onError);
}

async function fetchOfferSalesWithStreaming(searchModel, onComplete, onError) {
    showOfferSalesProgress();

    try {
        const response = await fetch('/OfferItemSalesAnalysis/GetReportDataStream', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(searchModel)
        });

        if (!response.ok) {
            throw new Error('HTTP ' + response.status);
        }

        const reader = response.body.getReader();
        const decoder = new TextDecoder();
        let buffer = '';

        while (true) {
            const result = await reader.read();
            if (result.done) break;

            buffer += decoder.decode(result.value, { stream: true });
            const lines = buffer.split('\n');
            buffer = lines.pop();

            for (const line of lines) {
                if (!line.trim()) continue;
                const message = JSON.parse(line);
                handleOfferSalesStreamMessage(message, onComplete, onError);
            }
        }
    } catch (error) {
        hideOfferSalesProgress();
        if (onError) onError(error.message);
    }
}

async function fetchOfferSalesWithAjax(searchModel, onComplete, onError) {
    showOfferSalesProgress();
    updateOfferSalesProgress(20, 'جاري تحميل البيانات...');

    try {
        const response = await fetch('/OfferItemSalesAnalysis/GetReportData', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(searchModel)
        });

        updateOfferSalesProgress(90, 'جاري تجهيز التقرير...');

        if (!response.ok) {
            const text = await response.text();
            throw new Error(text || ('HTTP ' + response.status));
        }

        const html = await response.text();
        updateOfferSalesProgress(100, 'اكتمل التحميل');

        setTimeout(function () {
            hideOfferSalesProgress();
            onComplete(html);
        }, 250);
    } catch (error) {
        hideOfferSalesProgress();
        if (onError) onError(error.message);
    }
}

function handleOfferSalesStreamMessage(message, onComplete, onError) {
    if (message.type === 'start') {
        updateOfferSalesProgress(0, message.message);
        return;
    }

    if (message.type === 'progress') {
        updateOfferSalesProgress(message.percent || 0, message.message);
        return;
    }

    if (message.type === 'complete') {
        updateOfferSalesProgress(100, 'اكتمل التحميل');
        setTimeout(function () {
            hideOfferSalesProgress();
            onComplete(message.html || '');
        }, 300);
        return;
    }

    if (message.type === 'error') {
        hideOfferSalesProgress();
        if (onError) onError(message.message || 'حدث خطأ أثناء تحميل البيانات.');
    }
}

function showOfferSalesProgress() {
    let overlay = document.getElementById('offer-sales-progress-overlay');
    if (!overlay) {
        overlay = document.createElement('div');
        overlay.id = 'offer-sales-progress-overlay';
        overlay.innerHTML =
            '<div class="offer-sales-progress-card">' +
            '<div class="offer-sales-progress-title">جاري تحميل التقرير</div>' +
            '<div class="offer-sales-progress-subtitle" id="offer-sales-progress-msg">جاري الاتصال...</div>' +
            '<div class="offer-sales-progress-bar-track">' +
            '<div class="offer-sales-progress-bar-fill" id="offer-sales-progress-fill"></div>' +
            '</div>' +
            '<div class="offer-sales-progress-percent" id="offer-sales-progress-pct">0%</div>' +
            '</div>';
        document.body.appendChild(overlay);
        injectOfferSalesProgressCss();
    }

    overlay.style.display = 'flex';
    overlay.style.opacity = '1';
}

function hideOfferSalesProgress() {
    const overlay = document.getElementById('offer-sales-progress-overlay');
    if (!overlay) return;

    overlay.style.opacity = '0';
    setTimeout(function () {
        overlay.style.display = 'none';
        overlay.style.opacity = '1';
    }, 300);
}

function updateOfferSalesProgress(percent, message) {
    const normalizedPercent = Math.max(0, Math.min(100, percent || 0));
    const fill = document.getElementById('offer-sales-progress-fill');
    const pct = document.getElementById('offer-sales-progress-pct');
    const msg = document.getElementById('offer-sales-progress-msg');

    if (fill) fill.style.width = normalizedPercent + '%';
    if (pct) pct.textContent = normalizedPercent + '%';
    if (msg) msg.textContent = message || '';
}

function injectOfferSalesProgressCss() {
    if (document.getElementById('offer-sales-progress-css')) return;

    const style = document.createElement('style');
    style.id = 'offer-sales-progress-css';
    style.textContent = `
        #offer-sales-progress-overlay {
            position: fixed;
            inset: 0;
            z-index: 99999;
            background: rgba(18, 24, 38, 0.62);
            display: flex;
            align-items: center;
            justify-content: center;
            transition: opacity 0.3s ease;
        }
        .offer-sales-progress-card {
            direction: rtl;
            min-width: 340px;
            max-width: min(92vw, 460px);
            padding: 28px 32px;
            border-radius: 8px;
            background: #ffffff;
            border: 1px solid #d8dee9;
            box-shadow: 0 18px 50px rgba(15, 23, 42, 0.28);
            text-align: center;
        }
        .offer-sales-progress-title {
            color: #172033;
            font-size: 1.1rem;
            font-weight: 700;
            margin-bottom: 8px;
        }
        .offer-sales-progress-subtitle {
            color: #667085;
            font-size: 0.9rem;
            min-height: 22px;
            margin-bottom: 20px;
        }
        .offer-sales-progress-bar-track {
            height: 9px;
            border-radius: 99px;
            background: #e7eaf0;
            overflow: hidden;
            margin-bottom: 12px;
        }
        .offer-sales-progress-bar-fill {
            width: 0%;
            height: 100%;
            border-radius: 99px;
            background: linear-gradient(90deg, #0d6efd, #20c997);
            transition: width 0.35s ease;
        }
        .offer-sales-progress-percent {
            color: #0d6efd;
            font-size: 1.25rem;
            font-weight: 800;
        }
    `;
    document.head.appendChild(style);
}

function parseOfferSalesDate(value) {
    const parts = value.split('/');
    return new Date(Number(parts[2]), Number(parts[1]) - 1, Number(parts[0]));
}

function initializeOfferSalesDashboard() {
    initializeOfferSalesCompanyDashboard();
    initializeOfferSalesMarketDashboard();
}
function initializeOfferSalesCompanyDashboard() {
    $('#btnCollapseAll').off('click.offerSales').on('click.offerSales', function () {
        $('.company-card .collapse').collapse('hide');
        $('.toggle-icon').css('transform', 'rotate(-90deg)');
    });

    $('#btnExpandAll').off('click.offerSales').on('click.offerSales', function () {
        $('.company-card .collapse').collapse('show');
        $('.toggle-icon').css('transform', 'rotate(0deg)');
    });

    $('.company-header[data-toggle="collapse"]').off('click.offerSales').on('click.offerSales', function () {
        const icon = $(this).find('.toggle-icon');
        const target = $($(this).data('target'));

        if (target.hasClass('show')) {
            icon.css('transform', 'rotate(-90deg)');
        } else {
            icon.css('transform', 'rotate(0deg)');
        }
    });
}

function initializeOfferSalesMarketDashboard() {
    $('.btn-expand-row').off('click.offerSales').on('click.offerSales', function () {
        const btn = $(this);
        const targetId = btn.data('target');
        const targetRow = $(targetId);
        const offerId = btn.data('offerid');
        const branchNo = btn.data('branchno');
        const container = targetRow.find('.detail-container');

        if (targetRow.hasClass('d-none')) {
            targetRow.removeClass('d-none');
            btn.html('<i class="fas fa-minus"></i> إخفاء');

            if (container.html().indexOf('جاري التحميل') >= 0) {
                const data = {
                    Year: parseInt($('#Year').val()),
                    BranchNo: branchNo,
                    BranchNos: [branchNo],
                    FromDate: $('#FromDate').val(),
                    ToDate: $('#ToDate').val(),
                    OfferId: offerId,
                    ReportType: 2
                };

                $.ajax({
                    url: '/OfferItemSalesAnalysis/GetOfferDetails',
                    type: 'POST',
                    contentType: 'application/json',
                    data: JSON.stringify(data),
                    success: function (html) {
                        container.html(html);
                    },
                    error: function () {
                        container.html('<div class="text-danger">خطأ في تحميل التفاصيل</div>');
                    }
                });
            }
        } else {
            targetRow.addClass('d-none');
            btn.html('<i class="fas fa-plus"></i> تفاصيل');
        }
    });
}

window.exportCompanyToPdf = function () {
    $('#printCompFromDate').text($('#FromDate').val());
    $('#printCompToDate').text($('#ToDate').val());
    $('.company-card .collapse').collapse('show');
    setTimeout(function () { window.print(); }, 500);
};

window.exportToPdf = function () {
    $('#printFromDate').text($('#FromDate').val());
    $('#printToDate').text($('#ToDate').val());
    window.print();
};

window.exportMarketSummariesToPdf = function () {
    window.print();
};
