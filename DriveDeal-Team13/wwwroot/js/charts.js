(() => {
  const adminDashboard = document.getElementById('admin-dashboard-data');
  const dataNode = adminDashboard || document.getElementById('dashboard-data') || document.getElementById('sales-data');
  if (!dataNode || typeof Chart === 'undefined') return;
  const data = JSON.parse(dataNode.textContent || '{}');
  if (!Array.isArray(data.months)) return;
  const ink = '#334155';
  const accent = '#2563EB';
  const emerald = '#059669';
  const amber = '#D97706';
  const mid = '#64748b';
  const grid = 'rgba(148, 163, 184, .22)';
  Chart.defaults.font.family = "'Segoe UI', Arial, sans-serif";
  Chart.defaults.font.size = 11;
  Chart.defaults.color = '#475569';
  Chart.defaults.plugins.legend.labels.usePointStyle = true;
  Chart.defaults.plugins.legend.labels.boxWidth = 7;
  Chart.defaults.plugins.legend.labels.padding = 15;
  const money = value => '$' + Number(value).toLocaleString();
  const axisMoney = { ticks: { callback: value => '$' + (value >= 1000 ? Math.round(value / 1000) + 'k' : value), padding: 8 }, grid: { color: grid, borderDash: [3, 4], drawBorder: false, drawTicks: false } };
  const line = (canvasId, labels, values, label, color = accent) => {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    new Chart(canvas, {
      type: 'line',
      data: { labels, datasets: [{ label, data: values, borderColor: color, backgroundColor: 'rgba(37, 99, 235, 0.10)', fill: true, tension: .35, borderWidth: 2.5, pointRadius: 3, pointHoverRadius: 4, pointBackgroundColor: color, pointBorderColor: '#FFFFFF', pointBorderWidth: 2 }] },
      options: {
        animation: { duration: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 650, easing: 'easeOutQuart' },
        responsive: true,
        maintainAspectRatio: false,
        interaction: { intersect: false, mode: 'index' },
        plugins: { legend: { display: false }, tooltip: { callbacks: { label: context => ' ' + label + ': ' + money(context.parsed.y) } } },
        scales: { y: axisMoney, x: { grid: { display: false }, border: { display: false } } }
      }
    });
  };
  const bar = (canvasId, labels, values, label, horizontal = false, verticalOptions = {}) => {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    const chartLabels = verticalOptions.wrapLabels ? labels.map(name => String(name).trim().split(/\s+/)) : labels;
    const verticalScale = {
      ...axisMoney,
      beginAtZero: true,
      ...(verticalOptions.max ? {
        min: 0,
        max: verticalOptions.max,
        ticks: { ...axisMoney.ticks, stepSize: verticalOptions.stepSize, callback: value => '$' + Math.round(value / 1000) + 'k' }
      } : {})
    };
    new Chart(canvas, { type: 'bar', data: { labels: chartLabels, datasets: [{ label, data: values, backgroundColor: [accent, emerald, amber, mid], borderRadius: 4, maxBarThickness: 28, ...(verticalOptions.compact ? { categoryPercentage: .68, barPercentage: .8 } : {}) }] }, options: { animation: { duration: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 500, easing: 'easeOutQuart' }, indexAxis: horizontal ? 'y' : 'x', responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false }, tooltip: { callbacks: { label: context => ' ' + label + ': ' + money(context.parsed[horizontal ? 'x' : 'y']) } } }, scales: { y: { ...(horizontal ? { grid: { display: false }, border: { display: false } } : verticalScale), ticks: { ...(horizontal ? {} : (verticalOptions.max ? verticalScale.ticks : axisMoney.ticks)) } }, x: horizontal ? { grid: axisMoney.grid, border: { display: false }, ticks: { callback: value => '$' + Math.round(value / 1000) + 'k' } } : { grid: { display: false }, border: { display: false }, ...(verticalOptions.wrapLabels ? { ticks: { minRotation: 0, maxRotation: 0, autoSkip: false } } : {}) } } } });
  };
  const doughnut = (canvasId, labels, values, colors) => {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    const chartValues = labels.map((label, index) => {
      let value = Number(values[index]);
      if (!Number.isFinite(value) || value < 0) value = 0;
      return value;
    });
    new Chart(canvas, { type: 'doughnut', data: { labels, datasets: [{ data: chartValues, backgroundColor: colors, borderColor: '#ffffff', borderWidth: 2, hoverOffset: 0 }] }, options: { animation: { duration: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 500, easing: 'easeOutQuart' }, responsive: true, maintainAspectRatio: false, cutout: '68%', plugins: { legend: { display: false }, tooltip: { callbacks: { label: context => ` ${context.label}: ${context.raw}` } } } } });
  };

  if (adminDashboard) {
    doughnut('inventoryStatusChart', ['Available', 'Reserved', 'Sold'], data.inventory, [emerald, amber, accent]);
    line('monthlySalesChart', data.months, data.monthlyRevenue, 'Sales');
    const counts = (id, labels, values, label, colors) => {
      new Chart(document.getElementById(id), {
        type: 'bar',
        data: { labels, datasets: [{ label, data: values, backgroundColor: colors, borderRadius: 4, maxBarThickness: 28 }] },
        options: {
          animation: { duration: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 500 },
          responsive: true,
          maintainAspectRatio: false,
          plugins: { legend: { display: false } },
          scales: {
            y: { beginAtZero: true, ticks: { precision: 0, padding: 8 }, grid: axisMoney.grid },
            x: { grid: { display: false }, border: { display: false } }
          }
        }
      });
    };
    counts('inquiryStatusChart', ['Unassigned', 'Assigned', 'Replied'], data.inquiries, 'Inquiries', [amber, accent, emerald]);
    counts('brandsChart', data.brandNames, data.brandCounts, 'Cars', [accent, emerald, amber, mid]);
  } else if (document.getElementById('dashboard-data')) {
    line('revenueChart', data.months, data.revenue, 'Revenue');
    const agents = data.agentNames.map((name, index) => ({ name, value: data.agentRevenue[index] })).sort((a, b) => b.value - a.value);
    bar('agentChart', agents.map(agent => agent.name), agents.map(agent => agent.value), 'Sales value', false, { wrapLabels: true, compact: true });
    doughnut('paymentMixChart', ['Cash', 'Installment'], [data.cashSales, data.installmentSales], [accent, emerald]);
    doughnut('inventoryChart', ['Available', 'Reserved', 'Sold'], data.inventory, [emerald, amber, accent]);
    const paymentsCanvas = document.getElementById('paymentsChart');
    if (paymentsCanvas) new Chart(paymentsCanvas, { type: 'bar', data: { labels: data.months, datasets: [{ label: 'Collected', data: data.paymentsCollected, backgroundColor: emerald, borderRadius: 4 }, { label: 'Outstanding', data: data.paymentsOutstanding, backgroundColor: amber, borderRadius: 4 }] }, options: { animation: { duration: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 500 }, responsive: true, maintainAspectRatio: false, plugins: { tooltip: { callbacks: { label: c => ' ' + c.dataset.label + ': ' + money(c.parsed.y) } } }, scales: { x: { stacked: true, grid: { display: false }, border: { display: false } }, y: { stacked: true, ...axisMoney } } } });
  } else {
    line('revenueChart', data.months, data.revenue, 'Revenue');
    doughnut('paymentMixChart', ['Cash', 'Installment'], [data.cashSales, data.installmentSales], [accent, emerald]);
    bar('agentChart', data.agentNames, data.agentRevenue, 'Sales value');
    line('averagePriceChart', data.months, data.averagePrice, 'Average price', mid);
  }
  const bottomNode = document.getElementById('dashboard-extra-data');
  if (bottomNode) {
    const bottom = JSON.parse(bottomNode.textContent || '{}');
    doughnut('collectedOutstandingChart', ['Collected', 'Outstanding'], [bottom.collected, bottom.outstanding], [emerald, amber]);
  }})();
