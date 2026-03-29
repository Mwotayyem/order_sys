/* ═══════════════════════════════════════════════════════════
   Dashboard Pro — Dark Financial Terminal JS
   ═══════════════════════════════════════════════════════════ */
(() => {
    "use strict";

    // ── Financial Color Palette ────────────────────────────
    const PALETTE = {
        vibrant: [
            'rgba(0, 212, 170, 0.85)',    // Teal/Green (primary)
            'rgba(167, 139, 250, 0.85)',  // Violet
            'rgba(251, 191, 36, 0.85)',   // Gold
            'rgba(244, 114, 182, 0.85)',  // Pink
            'rgba(96, 165, 250, 0.85)',   // Blue
            'rgba(52, 211, 153, 0.85)',   // Emerald
            'rgba(251, 146, 60, 0.85)',   // Orange
            'rgba(148, 163, 184, 0.85)',  // Slate
        ],
    };

    // ── DOM ────────────────────────────────────────────────
    const $ = (sel) => document.querySelector(sel);
    const $$ = (sel) => document.querySelectorAll(sel);

    const els = {
        wrap: $('#dbWrap'),
        fromDate: $('#dbFromDate'),
        toDate: $('#dbToDate'),
        refreshBtn: $('#dbRefreshBtn'),
        themeToggle: $('#dbThemeToggle'),
        error: $('#dbError'),
        loader: $('#dbLoader'),
        kpiTotalReceipts: $('#kpiTotalReceipts'),
        kpiTotalInvoices: $('#kpiTotalInvoices'),
        kpiTotalCompanies: $('#kpiTotalCompanies'),
        kpiTotalItems: $('#kpiTotalItems'),
        kpiReceiptValue: $('#kpiReceiptValue'),
        kpiInvoiceValue: $('#kpiInvoiceValue'),
        topCompaniesTbody: $('#topCompaniesTbody'),
        topItemsTbody: $('#topItemsTbody'),
        recentReceiptsTbody: $('#recentReceiptsTbody'),
        recentInvoicesTbody: $('#recentInvoicesTbody'),
        recentReceiptsCount: $('#recentReceiptsCount'),
        recentInvoicesCount: $('#recentInvoicesCount'),
        miniStatsGrid: $('#miniStatsGrid'),
    };

    // ── State ──────────────────────────────────────────────
    const state = {
        charts: {},
        overview: null,
        trend: null,
        monthly: null,
        topItems: null,
        recentReceipts: null,
        recentInvoices: null,
        activeTab: 'overview',
        chartTypes: {
            receiptStatus: 'doughnut',
            invoiceDoc: 'doughnut',
        },
    };

    // ── Utilities ──────────────────────────────────────────
    function toISODate(d) {
        const pad = (n) => String(n).padStart(2, '0');
        return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
    }

    function fmtNum(n) {
        try { return new Intl.NumberFormat('ar-JO').format(n); } catch { return String(n); }
    }

    function fmtMoney(n) {
        try { return new Intl.NumberFormat('ar-JO', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(n); } catch { return String(n); }
    }

    function fmtCompact(n) {
        if (n >= 1000000) return (n / 1000000).toFixed(1) + 'M';
        if (n >= 1000) return (n / 1000).toFixed(1) + 'K';
        return fmtNum(n);
    }

    function showError(msg) {
        if (!els.error) return;
        els.error.textContent = msg || '';
        els.error.classList.toggle('visible', !!msg);
    }

    async function getJson(url) {
        const res = await fetch(url, { headers: { Accept: 'application/json' } });
        if (!res.ok) {
            let payload = null;
            try { payload = await res.json(); } catch { }
            if (payload?.error === 'ORACLE_ERROR') {
                const code = payload.code != null ? `ORA-${String(payload.code).padStart(5, '0')}` : 'ORA-?????';
                throw new Error(`${code} - ${payload.message ?? 'Oracle error'}`);
            }
            if (payload?.message) throw new Error(payload.message);
            throw new Error(`HTTP ${res.status}`);
        }
        return res.json();
    }

    // ── Animated Counter ───────────────────────────────────
    function animateCounter(el, target, duration = 1200, isMoney = false) {
        if (!el) return;
        const startTime = performance.now();
        const fmt = isMoney ? fmtMoney : fmtNum;

        function step(now) {
            const elapsed = now - startTime;
            const progress = Math.min(elapsed / duration, 1);
            const eased = 1 - Math.pow(1 - progress, 3);
            const current = Math.round(target * eased);
            el.textContent = fmt(current);
            if (progress < 1) requestAnimationFrame(step);
            else el.textContent = fmt(target);
        }

        requestAnimationFrame(step);
    }

    // ── Theme ──────────────────────────────────────────────
    function getTheme() {
        try { return localStorage.getItem('db_theme') || 'dark'; } catch { return 'dark'; }
    }

    function setTheme(theme) {
        if (els.wrap) els.wrap.setAttribute('data-theme', theme);
        document.documentElement.setAttribute('data-theme', theme);
        try { localStorage.setItem('db_theme', theme); } catch { }
        if (els.themeToggle) {
            els.themeToggle.textContent = theme === 'dark' ? '☀️' : '🌙';
        }
        updateChartDefaults(theme);
    }

    function updateChartDefaults(theme) {
        if (typeof Chart === 'undefined') return;
        const isDark = theme === 'dark';
        Chart.defaults.color = isDark ? '#8b8b9e' : '#6b7280';
        Chart.defaults.borderColor = isDark ? 'rgba(255,255,255,0.04)' : 'rgba(0,0,0,0.06)';
    }

    // ── Tabs ───────────────────────────────────────────────
    function initTabs() {
        $$('.db-tab').forEach(tab => {
            tab.addEventListener('click', () => {
                const target = tab.dataset.tab;
                if (target === state.activeTab) return;
                state.activeTab = target;
                $$('.db-tab').forEach(t => t.classList.toggle('active', t.dataset.tab === target));
                $$('.db-tab-panel').forEach(p => p.classList.toggle('active', p.dataset.panel === target));
                renderTabCharts(target);
            });
        });
    }

    // ── Chart Switchers ────────────────────────────────────
    function initChartSwitchers() {
        document.querySelectorAll('.db-chart-switch').forEach(switchGroup => {
            switchGroup.querySelectorAll('.db-chart-switch-btn').forEach(btn => {
                btn.addEventListener('click', () => {
                    const type = btn.dataset.type;
                    const switchId = switchGroup.id;
                    switchGroup.querySelectorAll('.db-chart-switch-btn').forEach(b => b.classList.remove('active'));
                    btn.classList.add('active');

                    if (switchId === 'receiptChartSwitch') {
                        state.chartTypes.receiptStatus = type;
                        renderChartGeneric('receiptStatusChart', type, state.overview?.receiptStatusCounts || []);
                    } else if (switchId === 'invoiceChartSwitch') {
                        state.chartTypes.invoiceDoc = type;
                        renderChartGeneric('invoiceDocChart', type, state.overview?.invoiceDocTypeCounts || []);
                    }
                });
            });
        });
    }

    // ── Chart Helpers ──────────────────────────────────────
    function destroyChart(key) {
        if (state.charts[key]) {
            try { state.charts[key].destroy(); } catch { }
            state.charts[key] = null;
        }
    }

    function getBaseOpts(type) {
        const base = {
            responsive: true,
            maintainAspectRatio: true,
            animation: { duration: 700, easing: 'easeOutQuart' },
            plugins: {
                legend: {
                    position: 'bottom',
                    labels: {
                        boxWidth: 10,
                        padding: 14,
                        font: { size: 11, weight: '600', family: "'Inter', sans-serif" },
                        usePointStyle: true,
                        pointStyle: 'circle',
                    },
                },
                tooltip: {
                    backgroundColor: 'rgba(10,10,15,0.95)',
                    titleFont: { size: 12, weight: '700', family: "'Inter', sans-serif" },
                    bodyFont: { size: 11, family: "'Inter', monospace" },
                    padding: 10,
                    cornerRadius: 6,
                    borderColor: 'rgba(255,255,255,0.08)',
                    borderWidth: 1,
                    displayColors: true,
                    boxPadding: 4,
                },
            },
        };

        if (type === 'doughnut') base.cutout = '68%';
        if (type === 'bar') {
            base.plugins.legend.display = false;
            base.scales = {
                y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: 'rgba(255,255,255,0.03)' } },
                x: { grid: { display: false } },
            };
        }
        if (type === 'line') {
            base.scales = {
                y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: 'rgba(255,255,255,0.03)' } },
                x: { grid: { display: false } },
            };
        }
        return base;
    }

    // ── Generic Chart Renderer ─────────────────────────────
    function renderChartGeneric(canvasId, type, data) {
        if (!data.length) return;
        const key = canvasId;
        destroyChart(key);
        const ctx = document.getElementById(canvasId);
        if (!ctx) return;
     
        const labels = data.map(x => x.name);
        const values = data.map(x => x.value);
        const colors = PALETTE.vibrant.slice(0, data.length);
        const total  = values.reduce((a, b) => a + b, 0);
     
        // ── للدائري والقطبي: نضيف legend مخصص تحت الـ canvas ──
        const isRound = type === 'doughnut' || type === 'polarArea';
     
        // إذا كانت دائرة، نخفي legend الـ Chart.js ونبني واحد يدوي
        const legendDisplay = !isRound;
     
        state.charts[key] = new Chart(ctx, {
            type,
            data: {
                labels,
                datasets: [{
                    data: values,
                    backgroundColor: colors,
                    borderWidth: type === 'bar' ? 0 : 2,
                    borderColor: type === 'bar' ? 'transparent' : 'rgba(5,5,9,0.6)',
                    borderRadius: type === 'bar' ? 6 : 0,
                    hoverOffset: type === 'doughnut' ? 10 : 0,
                }],
            },
            options: {
                ...getBaseOpts(type),
                plugins: {
                    ...getBaseOpts(type).plugins,
                    legend: {
                        display: legendDisplay,   // مخفي للدائري — نعرضه يدوياً
                        position: 'bottom',
                        labels: {
                            boxWidth: 10,
                            padding: 14,
                            font: { size: 11, weight: '600', family: "'JetBrains Mono', sans-serif" },
                            usePointStyle: true,
                            pointStyle: 'circle',
                            // في الـ bar نضيف العدد بجانب الاسم
                            generateLabels: (chart) => {
                                const ds = chart.data.datasets[0];
                                return chart.data.labels.map((label, i) => ({
                                    text: `${label}  ${fmtNum(ds.data[i])}`,
                                    fillStyle: ds.backgroundColor[i],
                                    strokeStyle: ds.backgroundColor[i],
                                    lineWidth: 0,
                                    pointStyle: 'circle',
                                    index: i,
                                    hidden: false,
                                }));
                            },
                        },
                    },
                    tooltip: {
                        ...getBaseOpts(type).plugins.tooltip,
                        callbacks: {
                            label: (c) => {
                                const pct = total > 0 ? ((c.raw / total) * 100).toFixed(1) : 0;
                                return `  ${c.label}: ${fmtNum(c.raw)}  (${pct}%)`;
                            },
                        },
                    },
                },
            },
            // بعد رسم الدائرة نكتب الإجمالي في المنتصف
            plugins: isRound ? [{
                id: 'centerText_' + canvasId,
                afterDraw(chart) {
                    const { ctx: c, width, height, chartArea } = chart;
                    if (!chartArea) return;
                    const cx = (chartArea.left + chartArea.right)  / 2;
                    const cy = (chartArea.top  + chartArea.bottom) / 2;
                    c.save();
                    // الرقم الكبير
                    c.font = `700 ${Math.round(width * 0.09)}px 'JetBrains Mono', monospace`;
                    c.fillStyle = '#e2e2f0';
                    c.textAlign = 'center';
                    c.textBaseline = 'middle';
                    c.fillText(fmtNum(total), cx, cy - 7);
                    // كلمة "إجمالي"
                    c.font = `500 ${Math.round(width * 0.046)}px 'Noto Kufi Arabic', sans-serif`;
                    c.fillStyle = '#555570';
                    c.fillText('إجمالي', cx, cy + 14);
                    c.restore();
                },
            }] : [],
        });
     
        // ── بناء legend يدوي أسفل الدائرة ──────────────────────────
        if (isRound) {
            buildDonutLegend(canvasId, data, colors, total);
        }
    }
     
    // ══════════════════════════════════════════════════════════════════
    //  دالة مساعدة: تبني legend جدولي تحت أي canvas دائري
    // ══════════════════════════════════════════════════════════════════
    function buildDonutLegend(canvasId, data, colors, total) {
        // نبحث عن div أخ باسم canvasId + '-legend' أو ننشئه
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;
     
        // أزل legend قديم إن وجد
        const oldLegend = document.getElementById(canvasId + '-legend');
        if (oldLegend) oldLegend.remove();
     
        const legend = document.createElement('div');
        legend.id = canvasId + '-legend';
        legend.style.cssText = `
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
            gap: 6px;
            margin-top: 14px;
        `;
     
        data.forEach((item, i) => {
            const pct = total > 0 ? ((item.value / total) * 100).toFixed(1) : '0.0';
            const color = colors[i] || 'rgba(99,220,180,0.85)';
     
            const row = document.createElement('div');
            row.style.cssText = `
                display: flex;
                align-items: center;
                gap: 8px;
                background: rgba(255,255,255,0.03);
                border: 1px solid rgba(255,255,255,0.055);
                border-radius: 7px;
                padding: 8px 11px;
                cursor: default;
                transition: background 0.15s;
            `;
     
            row.innerHTML = `
                <div style="
                    width: 10px; height: 10px; border-radius: 50%;
                    background: ${color}; flex-shrink: 0;
                    box-shadow: 0 0 6px ${color};
                "></div>
                <div style="flex:1; min-width:0;">
                    <div style="
                        font-size: 11px; font-weight: 700;
                        color: var(--db-text, #e2e2f0);
                        white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
                    ">${item.name}</div>
                    <div style="
                        display: flex; align-items: center; gap: 6px; margin-top: 2px;
                    ">
                        <span style="
                            font-family: 'JetBrains Mono', monospace;
                            font-size: 12px; font-weight: 700;
                            color: ${color};
                        ">${fmtNum(item.value)}</span>
                        <span style="
                            font-family: 'JetBrains Mono', monospace;
                            font-size: 10px; color: var(--db-text-3, #555570);
                        ">${pct}%</span>
                    </div>
                </div>
            `;
     
            // hover effect
            row.addEventListener('mouseenter', () => {
                row.style.background = 'rgba(255,255,255,0.06)';
                row.style.borderColor = color.replace('0.85', '0.3');
            });
            row.addEventListener('mouseleave', () => {
                row.style.background = 'rgba(255,255,255,0.03)';
                row.style.borderColor = 'rgba(255,255,255,0.055)';
            });
     
            legend.appendChild(row);
        });
     
        // أدخل الـ legend بعد الـ canvas مباشرة
        canvas.parentNode.insertBefore(legend, canvas.nextSibling);
    }

    // ── Trend Line Chart ───────────────────────────────────
    function renderTrendChart(canvasId, data, label, color) {
        destroyChart(canvasId);
        const ctx = document.getElementById(canvasId);
        if (!ctx || !data?.length) return;

        const context = ctx.getContext('2d');
        const gradient = context.createLinearGradient(0, 0, 0, ctx.height || 300);
        gradient.addColorStop(0, color.replace('0.85', '0.2'));
        gradient.addColorStop(1, color.replace('0.85', '0.01'));

        state.charts[canvasId] = new Chart(ctx, {
            type: 'line',
            data: {
                labels: data.map(p => p.date || p.month),
                datasets: [{
                    label,
                    data: data.map(p => p.value || p.count),
                    tension: 0.4,
                    fill: true,
                    borderColor: color,
                    backgroundColor: gradient,
                    pointRadius: 2,
                    pointBackgroundColor: color,
                    pointBorderColor: 'transparent',
                    pointHoverRadius: 5,
                    pointHoverBorderColor: '#fff',
                    pointHoverBorderWidth: 2,
                    borderWidth: 2.5,
                }],
            },
            options: {
                ...getBaseOpts('line'),
                plugins: {
                    ...getBaseOpts('line').plugins,
                    legend: { display: false },
                    tooltip: {
                        ...getBaseOpts('line').plugins.tooltip,
                        callbacks: { label: (c) => `${label}: ${fmtNum(c.raw)}` },
                    },
                },
            },
        });
    }

    // ── Monthly Bar+Line Combo ─────────────────────────────
    function renderMonthlyChart(canvasId, data) {
        destroyChart(canvasId);
        const ctx = document.getElementById(canvasId);
        if (!ctx || !data?.length) return;

        state.charts[canvasId] = new Chart(ctx, {
            type: 'bar',
            data: {
                labels: data.map(p => p.month),
                datasets: [
                    {
                        label: 'عدد الفواتير',
                        data: data.map(p => p.count),
                        backgroundColor: PALETTE.vibrant[0],
                        borderRadius: 6,
                        borderSkipped: false,
                        order: 2,
                        yAxisID: 'y',
                    },
                    {
                        label: 'القيمة الإجمالية',
                        data: data.map(p => p.totalValue),
                        type: 'line',
                        borderColor: PALETTE.vibrant[2],
                        backgroundColor: 'transparent',
                        borderWidth: 2.5,
                        tension: 0.4,
                        pointRadius: 3,
                        pointBackgroundColor: PALETTE.vibrant[2],
                        pointBorderColor: 'transparent',
                        order: 1,
                        yAxisID: 'y1',
                    },
                ],
            },
            options: {
                responsive: true,
                maintainAspectRatio: true,
                animation: { duration: 700, easing: 'easeOutQuart' },
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: {
                        position: 'top',
                        labels: { boxWidth: 10, padding: 14, font: { size: 11, weight: '600' }, usePointStyle: true },
                    },
                    tooltip: {
                        ...getBaseOpts('bar').plugins.tooltip,
                        callbacks: {
                            label: (c) => c.datasetIndex === 0 ? `العدد: ${fmtNum(c.raw)}` : `القيمة: ${fmtMoney(c.raw)} د.أ`,
                        },
                    },
                },
                scales: {
                    y: { beginAtZero: true, position: 'right', ticks: { precision: 0 }, grid: { color: 'rgba(255,255,255,0.03)' }, title: { display: true, text: 'العدد', font: { size: 10 } } },
                    y1: { beginAtZero: true, position: 'left', grid: { drawOnChartArea: false }, title: { display: true, text: 'القيمة', font: { size: 10 } }, ticks: { callback: (v) => fmtCompact(v) } },
                    x: { grid: { display: false } },
                },
            },
        });
    }

    // ── Horizontal Bar (Companies) ─────────────────────────
    function renderCompaniesBar(canvasId, data) {
        destroyChart(canvasId);
        const ctx = document.getElementById(canvasId);
        if (!ctx || !data?.length) return;

        state.charts[canvasId] = new Chart(ctx, {
            type: 'bar',
            data: {
                labels: data.map(c => c.companyName || c.companyCode),
                datasets: [{
                    label: 'إجمالي القيمة',
                    data: data.map(c => c.value),
                    backgroundColor: PALETTE.vibrant.slice(0, data.length),
                    borderRadius: 6,
                    borderSkipped: false,
                }],
            },
            options: {
                indexAxis: 'y',
                responsive: true,
                maintainAspectRatio: true,
                animation: { duration: 700, easing: 'easeOutQuart' },
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        ...getBaseOpts('bar').plugins.tooltip,
                        callbacks: { label: (c) => `${fmtMoney(c.raw)} د.أ` },
                    },
                },
                scales: {
                    x: { beginAtZero: true, ticks: { callback: (v) => fmtCompact(v) }, grid: { color: 'rgba(255,255,255,0.03)' } },
                    y: { grid: { display: false } },
                },
            },
        });
    }

    // ── Tables ─────────────────────────────────────────────
    function renderTopCompanies(data) {
        if (!els.topCompaniesTbody) return;
        els.topCompaniesTbody.innerHTML = '';
        if (!data.length) {
            els.topCompaniesTbody.innerHTML = '<tr><td colspan="3" class="db-empty"><div class="db-empty-text">لا توجد بيانات</div></td></tr>';
            return;
        }
        const maxVal = Math.max(...data.map(c => c.value), 1);
        data.forEach((c, i) => {
            const pct = Math.round((c.value / maxVal) * 100);
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td style="font-weight:800;color:var(--db-accent);">${i + 1}</td>
                <td>
                    <div style="font-weight:700;">${c.companyName || '-'}</div>
                    <div style="font-size:10px;color:var(--db-text-muted);font-family:monospace;">${c.companyCode || '-'}</div>
                </td>
                <td class="text-left">
                    <div class="db-progress-wrap">
                        <div class="db-progress"><div class="db-progress-bar" style="width:${pct}%"></div></div>
                        <div class="db-progress-val">${fmtMoney(c.value)}</div>
                    </div>
                </td>`;
            els.topCompaniesTbody.appendChild(tr);
        });
    }

    function renderTopItems(data) {
        if (!els.topItemsTbody) return;
        els.topItemsTbody.innerHTML = '';
        if (!data.length) {
            els.topItemsTbody.innerHTML = '<tr><td colspan="3" class="db-empty"><div class="db-empty-text">لا توجد بيانات</div></td></tr>';
            return;
        }
        const maxQty = Math.max(...data.map(i => i.totalQty), 1);
        data.forEach((item, i) => {
            const pct = Math.round((item.totalQty / maxQty) * 100);
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td style="font-weight:800;color:var(--db-warning);">${i + 1}</td>
                <td>
                    <div style="font-weight:700;">${item.itemName || '-'}</div>
                    <div style="font-size:10px;color:var(--db-text-muted);font-family:monospace;">${item.itemCode || '-'}</div>
                </td>
                <td class="text-left">
                    <div class="db-progress-wrap">
                        <div class="db-progress"><div class="db-progress-bar" style="width:${pct}%;background:var(--db-warning);"></div></div>
                        <div class="db-progress-val">${fmtNum(item.totalQty)}</div>
                    </div>
                </td>`;
            els.topItemsTbody.appendChild(tr);
        });
    }

    function renderRecentReceipts(data) {
        if (!els.recentReceiptsTbody) return;
        els.recentReceiptsTbody.innerHTML = '';
        if (els.recentReceiptsCount) els.recentReceiptsCount.textContent = data.length;
        if (!data.length) {
            els.recentReceiptsTbody.innerHTML = '<tr><td colspan="7" class="db-empty"><div class="db-empty-text">لا توجد بيانات</div></td></tr>';
            return;
        }
        data.forEach(r => {
            const badgeClass = r.flag === 1 ? 'db-badge--success' : r.flag === 2 ? 'db-badge--warning' : 'db-badge--danger';
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td style="font-weight:700;font-family:monospace;color:var(--db-accent);">${r.receiptNo || '-'}</td>
                <td>${r.companyName || '-'}</td>
                <td style="font-family:monospace;">${r.entDate || '-'}</td>
                <td>${r.store || '-'}</td>
                <td style="text-align:center;">${r.itemCount}</td>
                <td><span class="db-badge ${badgeClass}"><span class="db-badge-dot"></span>${r.flagName || '-'}</span></td>
                <td class="text-left" style="font-weight:700;font-family:monospace;">${fmtMoney(r.totalValue)}</td>`;
            els.recentReceiptsTbody.appendChild(tr);
        });
    }

    function renderRecentInvoices(data) {
        if (!els.recentInvoicesTbody) return;
        els.recentInvoicesTbody.innerHTML = '';
        if (els.recentInvoicesCount) els.recentInvoicesCount.textContent = data.length;
        if (!data.length) {
            els.recentInvoicesTbody.innerHTML = '<tr><td colspan="7" class="db-empty"><div class="db-empty-text">لا توجد بيانات</div></td></tr>';
            return;
        }
        data.forEach(inv => {
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td style="font-weight:700;font-family:monospace;color:var(--db-info);">${inv.voucherNo || '-'}</td>
                <td>${inv.companyName || '-'}</td>
                <td style="font-family:monospace;">${inv.entDate || '-'}</td>
                <td>${inv.marketName || '-'}</td>
                <td><span class="db-badge db-badge--info"><span class="db-badge-dot"></span>${inv.docType || '-'}</span></td>
                <td style="text-align:center;">${inv.itemCount}</td>
                <td class="text-left" style="font-weight:700;font-family:monospace;">${fmtMoney(inv.totalValue)}</td>`;
            els.recentInvoicesTbody.appendChild(tr);
        });
    }

    // ── Mini Stats ─────────────────────────────────────────
    function renderMiniStats(overview) {
        if (!els.miniStatsGrid) return;
        const stats = [
            { value: fmtNum(overview.totalReceipts || 0), label: 'وصولات' },
            { value: fmtNum(overview.totalInvoices || 0), label: 'فواتير' },
            { value: fmtNum(overview.totalCompanies || 0), label: 'شركات' },
            { value: fmtNum(overview.totalItems || 0), label: 'مواد' },
        ];
        els.miniStatsGrid.innerHTML = stats.map(s => `
            <div class="db-mini-stat">
                <div class="db-mini-stat-value">${s.value}</div>
                <div class="db-mini-stat-label">${s.label}</div>
            </div>
        `).join('');
    }

    // ── Tab Lazy Render ────────────────────────────────────
    function renderTabCharts(tab) {
        requestAnimationFrame(() => {
            if (tab === 'receipts') {
                renderChartGeneric('receiptStatusChart2', 'bar', state.overview?.receiptStatusCounts || []);
                renderTrendChart('receiptTrendChart2', state.trend, 'الوصولات', PALETTE.vibrant[3]);
            } else if (tab === 'invoices') {
                renderChartGeneric('invoiceDocChart2', 'bar', state.overview?.invoiceDocTypeCounts || []);
                renderMonthlyChart('monthlyTrendChart2', state.monthly);
            } else if (tab === 'companies') {
                renderCompaniesBar('companiesBarChart', state.overview?.topCompaniesByInvoices || []);
            } else if (tab === 'markets') {
                renderMarketsTab(state.topMarkets);
            }
        });
    }

    // ── Query String ───────────────────────────────────────
    function buildQS() {
        const qs = new URLSearchParams();
        if (els.fromDate?.value) qs.set('fromDate', els.fromDate.value);
        if (els.toDate?.value) qs.set('toDate', els.toDate.value);
        return qs.toString();
    }

    // ── Main Refresh ───────────────────────────────────────
    async function refresh() {
        showError(null);
        const qs = buildQS();

        if (els.loader) els.loader.classList.add('active');
        if (els.refreshBtn) els.refreshBtn.classList.add('loading');

        try {
            const [overview, trend, monthly, topItems, recentReceipts, recentInvoices, topMarkets, expiryAlert] = await Promise.all([
                getJson(`/Dashboard/Overview?${qs}`),
                getJson(`/Dashboard/ReceiptTrend?${qs}`),
                getJson(`/Dashboard/MonthlyTrend?${qs}`),
                getJson(`/Dashboard/TopItems?${qs}`),
                getJson(`/Dashboard/RecentReceipts?count=8`),
                getJson(`/Dashboard/RecentInvoices?count=8`),
                getJson(`/Dashboard/TopMarkets?${qs}`),
                getJson(`/Dashboard/ExpiryAlert?days=60`)
            ]);

            state.overview = overview;
            state.trend = trend;
            state.monthly = monthly;
            state.topItems = topItems;
            state.recentReceipts = recentReceipts;
            state.recentInvoices = recentInvoices;
            state.topMarkets = topMarkets;
            state.expiryAlert = expiryAlert;

            // KPI
            animateCounter(els.kpiTotalReceipts, overview.totalReceipts || 0);
            animateCounter(els.kpiTotalInvoices, overview.totalInvoices || 0);
            animateCounter(els.kpiTotalCompanies, overview.totalCompanies || 0);
            animateCounter(els.kpiTotalItems, overview.totalItems || 0);
            animateCounter(els.kpiReceiptValue, overview.totalReceiptValue || 0, 1500, true);
            animateCounter(els.kpiInvoiceValue, overview.totalInvoiceValue || 0, 1500, true);

            // Charts
            renderChartGeneric('receiptStatusChart', state.chartTypes.receiptStatus, overview.receiptStatusCounts || []);
            renderChartGeneric('invoiceDocChart', state.chartTypes.invoiceDoc, overview.invoiceDocTypeCounts || []);
            renderTrendChart('receiptTrendChart', trend, 'الوصولات', PALETTE.vibrant[0]);
            renderMonthlyChart('monthlyTrendChart', monthly);
            renderMiniStats(overview);

            // Tables
            renderTopCompanies(overview.topCompaniesByInvoices || []);
            renderTopItems(topItems || []);
            renderRecentReceipts(recentReceipts || []);
            renderRecentInvoices(recentInvoices || []);
            renderExpiryAlert(expiryAlert || []);

            // Active tab charts
            renderTabCharts(state.activeTab);

        } catch (e) {
            showError(`تعذر تحميل بيانات لوحة التحكم. ${e?.message ?? ''}`);
        } finally {
            if (els.loader) els.loader.classList.remove('active');
            if (els.refreshBtn) els.refreshBtn.classList.remove('loading');
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  Markets Tab Renderers
    // ══════════════════════════════════════════════════════════════════
    function renderMarketsTab(markets) {
        if (!markets) return;

        // Render invoice bar chart
        renderMarketsBar('marketsInvoicesChart', markets.byInvoices || [], 'عدد الفواتير', 'count');
        renderMarketsBar('marketsReceiptsChart', markets.byReceipts || [], 'عدد الوصولات', 'count');

        // Render table: invoices by market
        renderMarketsTable('marketInvoicesTbody', markets.byInvoices || [], 'invoice');
        renderMarketsTable('marketReceiptsTbody', markets.byReceipts || [], 'receipt');
    }

    function renderMarketsBar(canvasId, data, label, mode) {
        destroyChart(canvasId);
        const ctx = document.getElementById(canvasId);
        if (!ctx || !data.length) return;

        const values = data.map(m => mode === 'count' ? m.count : m.totalValue);
        const colors = PALETTE.vibrant.slice(0, data.length);

        state.charts[canvasId] = new Chart(ctx, {
            type: 'bar',
            data: {
                labels: data.map(m => m.marketName || m.marketCode),
                datasets: [{
                    label,
                    data: values,
                    backgroundColor: colors,
                    borderRadius: 6,
                    borderSkipped: false,
                }],
            },
            options: {
                indexAxis: 'y',
                responsive: true,
                maintainAspectRatio: true,
                animation: { duration: 700, easing: 'easeOutQuart' },
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        ...getBaseOpts('bar').plugins.tooltip,
                        callbacks: {
                            label: (c) => mode === 'count'
                                ? `العدد: ${fmtNum(c.raw)}`
                                : `القيمة: ${fmtMoney(c.raw)} د.أ`
                        },
                    },
                },
                scales: {
                    x: {
                        beginAtZero: true,
                        ticks: { callback: (v) => fmtCompact(v) },
                        grid: { color: 'rgba(255,255,255,0.03)' }
                    },
                    y: { grid: { display: false } },
                },
            },
        });
    }

    function renderMarketsTable(tbodyId, data, type) {
        const tbody = document.getElementById(tbodyId);
        if (!tbody) return;
        tbody.innerHTML = '';

        if (!data.length) {
            tbody.innerHTML = `<tr><td colspan="4" class="db-empty"><div class="db-empty-text">لا توجد بيانات</div></td></tr>`;
            return;
        }

        const maxCount = Math.max(...data.map(m => m.count), 1);

        data.forEach((m, i) => {
            const pct = Math.round((m.count / maxCount) * 100);
            const gradClass = type === 'invoice' ? 'var(--g2)' : 'var(--g5)';
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td style="font-weight:800;color:var(--acc);font-family:var(--font-mono);">${i + 1}</td>
                <td>
                    <div style="font-weight:700;">${m.marketName || '-'}</div>
                    <div style="font-size:10px;color:var(--db-text-3);font-family:var(--font-mono);">كود: ${m.marketCode || '-'}</div>
                </td>
                <td>
                    <div class="db-progress-wrap">
                        <div class="db-progress">
                            <div class="db-progress-bar" style="width:${pct}%;background:${gradClass};"></div>
                        </div>
                        <div class="db-progress-val">${fmtNum(m.count)}</div>
                    </div>
                </td>
                <td class="text-left" style="font-weight:700;font-family:var(--font-mono);">${fmtMoney(m.totalValue)} <span style="font-size:10px;opacity:.6;">د.أ</span></td>`;
            tbody.appendChild(tr);
        });
    }

    // ══════════════════════════════════════════════════════════════════
    //  Expiry Alert Renderer
    // ══════════════════════════════════════════════════════════════════
    function renderExpiryAlert(data) {
        const tbody = document.getElementById('expiryTbody');
        const badge = document.getElementById('expiryCount');
        if (!tbody) return;

        tbody.innerHTML = '';
        if (badge) badge.textContent = data.length;

        if (!data.length) {
            tbody.innerHTML = '<tr><td colspan="6" class="db-empty"><div class="db-empty-text">✅ لا توجد مواد قريبة الانتهاء</div></td></tr>';
            return;
        }

        data.forEach(item => {
            let urgencyClass = 'db-badge--success';
            let urgencyLabel = 'آمن';
            if (item.daysLeft <= 14) { urgencyClass = 'db-badge--danger'; urgencyLabel = 'عاجل'; }
            else if (item.daysLeft <= 30) { urgencyClass = 'db-badge--warning'; urgencyLabel = 'تنبيه'; }

            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td>
                    <div style="font-weight:700;">${item.itemName || '-'}</div>
                    <div style="font-size:10px;color:var(--db-text-3);font-family:var(--font-mono);">${item.itemCode || ''}</div>
                </td>
                <td style="font-family:var(--font-mono);">${item.expiryDate || '-'}</td>
                <td>
                    <span style="font-family:var(--font-mono);font-weight:800;font-size:15px;color:${item.daysLeft <= 14 ? 'var(--clr-danger)' : item.daysLeft <= 30 ? 'var(--clr-warning)' : 'var(--acc)'};">
                        ${item.daysLeft}
                    </span>
                    <span style="font-size:10px;color:var(--db-text-3);margin-right:3px;">يوم</span>
                </td>
                <td style="text-align:center;font-family:var(--font-mono);">${fmtNum(item.totalQty)}</td>
                <td style="text-align:center;color:var(--db-text-2);">${item.store || '-'}</td>
                <td><span class="db-badge ${urgencyClass}"><span class="db-badge-dot"></span>${urgencyLabel}</span></td>`;
            tbody.appendChild(tr);
        });
    }

    // ── Init ───────────────────────────────────────────────
    function init() {
        const now = new Date();
        const ago = new Date();
        ago.setDate(now.getDate() - 30);
        if (els.fromDate && !els.fromDate.value) els.fromDate.value = toISODate(ago);
        if (els.toDate && !els.toDate.value) els.toDate.value = toISODate(now);

        setTheme(getTheme());
        els.refreshBtn?.addEventListener('click', refresh);
        els.themeToggle?.addEventListener('click', () => {
            setTheme(getTheme() === 'dark' ? 'light' : 'dark');
            setTimeout(refresh, 100);
        });

        initTabs();
        initChartSwitchers();
        refresh();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
