// Chart.js helpers for MinMax Progress page (Blazor WASM JS interop).
window.minmaxCharts = (function () {
  const charts = {};

  function destroy(canvasId) {
    const existing = charts[canvasId];
    if (existing) {
      existing.destroy();
      delete charts[canvasId];
    }
  }

  function destroyAll() {
    Object.keys(charts).forEach(destroy);
  }

  function baseOptions(yTitle, y2Title) {
    const scales = {
      x: {
        ticks: { color: '#5b6b7c', maxRotation: 45, minRotation: 0 },
        grid: { color: 'rgba(215, 224, 234, 0.6)' }
      },
      y: {
        beginAtZero: true,
        position: 'left',
        title: {
          display: !!yTitle,
          text: yTitle || '',
          color: '#5b6b7c'
        },
        ticks: { color: '#5b6b7c' },
        grid: { color: 'rgba(215, 224, 234, 0.6)' }
      }
    };

    if (y2Title) {
      scales.y1 = {
        beginAtZero: true,
        position: 'right',
        title: {
          display: true,
          text: y2Title,
          color: '#5b6b7c'
        },
        ticks: { color: '#5b6b7c' },
        grid: { drawOnChartArea: false }
      };
    }

    return {
      responsive: true,
      maintainAspectRatio: false,
      interaction: { mode: 'index', intersect: false },
      plugins: {
        legend: {
          labels: {
            color: '#5b6b7c',
            font: { family: 'Helvetica Neue, Helvetica, Arial, sans-serif' }
          }
        },
        tooltip: {
          backgroundColor: '#15202b',
          titleFont: { family: 'Georgia, Times New Roman, serif' },
          bodyFont: { family: 'Helvetica Neue, Helvetica, Arial, sans-serif' }
        }
      },
      scales
    };
  }

  function renderLine(canvasId, labels, datasets, yTitle, y2Title) {
    if (typeof Chart === 'undefined') {
      console.error('Chart.js is not loaded.');
      return { ok: false, reason: 'chartjs-missing' };
    }

    const canvas = document.getElementById(canvasId);
    if (!canvas) {
      return { ok: false, reason: 'canvas-missing' };
    }

    destroy(canvasId);
    charts[canvasId] = new Chart(canvas, {
      type: 'line',
      data: { labels: labels || [], datasets: datasets || [] },
      options: baseOptions(yTitle, y2Title || null)
    });
    return { ok: true };
  }

  return {
    renderLine,
    destroy,
    destroyAll
  };
})();
