// Chart.js helpers for the Progress page. Colours come from the CSS tokens so charts follow the theme.
window.minmaxCharts = (function () {
  const charts = {};
  const last = {};

  // Tokens use light-dark(), which only resolves to a real colour when applied to an element.
  function token(name) {
    const probe = document.createElement("i");
    probe.style.color = `var(${name})`;
    document.body.appendChild(probe);
    const color = getComputedStyle(probe).color;
    probe.remove();
    return color;
  }

  function destroy(canvasId) {
    if (charts[canvasId]) {
      charts[canvasId].destroy();
      delete charts[canvasId];
      delete last[canvasId];
    }
  }

  function destroyAll() {
    Object.keys(charts).forEach(destroy);
  }

  function render(canvasId, spec) {
    const canvas = document.getElementById(canvasId);
    if (typeof Chart === "undefined" || !canvas) {
      return false;
    }

    destroy(canvasId);
    last[canvasId] = spec;

    const ink = token("--ink-2");
    const line = token("--line");
    const font = { family: "Archivo, system-ui, sans-serif", size: 12 };
    const stacked = !!spec.stacked;
    const clock = (seconds) => `${Math.floor(seconds / 60)}:${String(Math.round(seconds % 60)).padStart(2, "0")}`;
    const text = (value) => spec.clock ? clock(value) : `${Number(value).toLocaleString()}${spec.unit ? " " + spec.unit : ""}`;

    charts[canvasId] = new Chart(canvas, {
      type: spec.type,
      data: {
        labels: spec.labels,
        datasets: spec.series.map((series) => {
          const color = token(series.color);
          return {
            label: series.label,
            notes: series.notes,
            data: series.data,
            borderColor: color,
            backgroundColor: color,
            borderWidth: spec.type === "line" ? (series.quiet ? 1.5 : 2.5) : 0,
            borderDash: series.quiet ? [4, 4] : [],
            borderRadius: 3,
            maxBarThickness: 44,
            pointRadius: series.quiet ? 0 : 3.5,
            pointHoverRadius: 5,
            tension: 0,
            spanGaps: true
          };
        })
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: false,
        interaction: { mode: "index", intersect: false },
        plugins: {
          legend: {
            display: spec.series.length > 1,
            position: "top",
            align: "start",
            labels: { color: ink, font, boxWidth: 12, boxHeight: 12, padding: 14 }
          },
          tooltip: {
            titleFont: font,
            bodyFont: font,
            filter: (item) => item.raw !== null && item.raw !== 0,
            callbacks: {
              label: (item) => {
                const note = item.dataset.notes?.[item.dataIndex];
                return `${item.dataset.label}: ${text(item.raw)}${note ? ` (${note})` : ""}`;
              }
            }
          }
        },
        scales: {
          x: {
            stacked,
            ticks: { color: ink, font, maxRotation: 0, autoSkipPadding: 14 },
            grid: { display: false },
            border: { color: line }
          },
          y: {
            stacked,
            beginAtZero: spec.type === "bar",
            grace: spec.type === "line" ? "10%" : 0,
            ticks: { color: ink, font, maxTicksLimit: 6, precision: 0, ...(spec.clock ? { callback: clock } : {}) },
            grid: { color: line },
            border: { display: false }
          }
        }
      }
    });
    return true;
  }

  matchMedia("(prefers-color-scheme: dark)").addEventListener("change", () => {
    Object.entries({ ...last }).forEach(([id, spec]) => render(id, spec));
  });

  return { render, destroy, destroyAll };
})();
