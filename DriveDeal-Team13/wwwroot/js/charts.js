(() => {
  const dataNode = document.getElementById('dashboard-data') || document.getElementById('sales-data');
  if (!dataNode || typeof Chart === 'undefined') return;
  const data = JSON.parse(dataNode.textContent || '{}');
  if (!Array.isArray(data.months)) return;
  const ink = '#25231f';
  const accent = '#a74432';
  const mid = '#8d8880';
  const neutral = '#c9c3b7';
  const grid = '#ded8cd';
  Chart.defaults.font.family = "'IBM Plex Sans', Arial, sans-serif";
  Chart.defaults.font.size = 11;
  Chart.defaults.color = '#77736b';
  Chart.defaults.plugins.legend.labels.usePointStyle = true;
  Chart.defaults.plugins.legend.labels.boxWidth = 7;
  Chart.defaults.plugins.legend.labels.padding = 15;
  const money = value => '$' + Number(value).toLocaleString();
  const axisMoney = { ticks: { callback: value => '$' + (value >= 1000 ? Math.round(value / 1000) + 'k' : value), padding: 8 }, grid: { color: grid, drawBorder: false, drawTicks: false } };
  const line = (canvasId, labels, values, label, color = ink) => {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    new Chart(canvas, { type: 'line', data: { labels, datasets: [{ label, data: values, borderColor: color, backgroundColor: 'transparent', fill: false, tension: .2, borderWidth: 2, pointRadius: 2, pointHoverRadius: 4, pointBackgroundColor: color, pointBorderWidth: 0 }] }, options: { responsive: true, maintainAspectRatio: false, interaction: { intersect: false, mode: 'index' }, plugins: { legend: { display: false }, tooltip: { callbacks: { label: context => ' ' + label + ': ' + money(context.parsed.y) } } }, scales: { y: axisMoney, x: { grid: { display: false }, border: { display: false } } } } });
  };
  const bar = (canvasId, labels, values, label, horizontal = false, verticalOptions = {}) => {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    const chartLabels = verticalOptions.wrapLabels ? labels.map(name => String(name).trim().split(/\s+/)) : labels;
    const verticalScale = {
      ...axisMoney,
      ...(verticalOptions.max ? {
        min: 0,
        max: verticalOptions.max,
        ticks: { ...axisMoney.ticks, stepSize: verticalOptions.stepSize, callback: value => '$' + Math.round(value / 1000) + 'k' }
      } : {})
    };
    new Chart(canvas, { type: 'bar', data: { labels: chartLabels, datasets: [{ label, data: values, backgroundColor: [accent, ink, mid, neutral], borderRadius: 0, maxBarThickness: 28, ...(verticalOptions.compact ? { categoryPercentage: .68, barPercentage: .8 } : {}) }] }, options: { indexAxis: horizontal ? 'y' : 'x', responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false }, tooltip: { callbacks: { label: context => ' ' + label + ': ' + money(context.parsed[horizontal ? 'x' : 'y']) } } }, scales: { y: { ...(horizontal ? { grid: { display: false }, border: { display: false } } : verticalScale), ticks: { ...(horizontal ? {} : (verticalOptions.max ? verticalScale.ticks : axisMoney.ticks)) } }, x: horizontal ? { grid: axisMoney.grid, border: { display: false }, ticks: { callback: value => '$' + Math.round(value / 1000) + 'k' } } : { grid: { display: false }, border: { display: false }, ...(verticalOptions.wrapLabels ? { ticks: { minRotation: 0, maxRotation: 0, autoSkip: false } } : {}) } } } });
  };
  const doughnut = (canvasId, labels, values, colors, showLegend = true) => {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    new Chart(canvas, { type: 'doughnut', data: { labels, datasets: [{ data: values, backgroundColor: colors, borderColor: '#f5f1e8', borderWidth: 2, hoverOffset: 0 }] }, options: { responsive: true, maintainAspectRatio: false, cutout: '76%', plugins: { legend: { display: showLegend, position: 'bottom' }, tooltip: { callbacks: { label: context => ` ${context.label}: ${context.raw}` } } } } });
  };

  if (document.getElementById('dashboard-data')) {
    line('revenueChart', data.months, data.revenue, 'Revenue');
    const agents = data.agentNames.map((name, index) => ({ name, value: data.agentRevenue[index] })).sort((a, b) => b.value - a.value);
    bar('agentChart', agents.map(agent => agent.name), agents.map(agent => agent.value), 'Sales value', false, { wrapLabels: true, max: 350000, stepSize: 50000, compact: true });
    doughnut('inventoryChart', ['Available', 'Reserved', 'Sold'], data.inventory, [neutral, mid, accent], false);
    const paymentsCanvas = document.getElementById('paymentsChart');
    if (paymentsCanvas) new Chart(paymentsCanvas, { type: 'bar', data: { labels: data.months, datasets: [{ label: 'Collected', data: data.paymentsCollected, backgroundColor: ink, borderRadius: 0 }, { label: 'Outstanding', data: data.paymentsOutstanding, backgroundColor: accent, borderRadius: 0 }] }, options: { responsive: true, maintainAspectRatio: false, plugins: { tooltip: { callbacks: { label: c => ' ' + c.dataset.label + ': ' + money(c.parsed.y) } } }, scales: { x: { stacked: true, grid: { display: false }, border: { display: false } }, y: { stacked: true, ...axisMoney } } } });
  } else {
    line('revenueChart', data.months, data.revenue, 'Revenue');
    doughnut('paymentMixChart', ['Installment', 'Cash'], [data.installmentSales, data.cashSales], [accent, neutral]);
    bar('agentChart', data.agentNames, data.agentRevenue, 'Sales value');
    line('averagePriceChart', data.months, data.averagePrice, 'Average price', mid);
  }
})();
