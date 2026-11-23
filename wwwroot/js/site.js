/* EcoCircular · interacciones generales de interfaz */
document.addEventListener('DOMContentLoaded', () => {

  /* Mostrar u ocultar contraseña */
  document.querySelectorAll('[data-toggle-pass]').forEach(b => b.addEventListener('click', () => {
    const input = document.getElementById(b.dataset.togglePass);
    if (!input) return;
    const show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    b.innerHTML = show ? '<i class="bi bi-eye-slash"></i>' : '<i class="bi bi-eye"></i>';
    b.setAttribute('aria-label', show ? 'Ocultar contraseña' : 'Mostrar contraseña');
  }));

  /* Menú del usuario: se abre al pasar el cursor (CSS); con clic o toque también */
  document.querySelectorAll('.eco-user').forEach(u => {
    const b = u.querySelector('.eco-user-btn');
    if (!b) return;
    b.addEventListener('click', e => {
      e.stopPropagation();
      const open = !u.classList.contains('open');
      document.querySelectorAll('.eco-user.open').forEach(x => x.classList.remove('open'));
      u.classList.toggle('open', open);
      b.setAttribute('aria-expanded', String(open));
    });
  });
  document.addEventListener('click', () => document.querySelectorAll('.eco-user.open').forEach(x => {
    x.classList.remove('open');
    x.querySelector('.eco-user-btn')?.setAttribute('aria-expanded', 'false');
  }));

  /* Indicadores en lista: cada barra compara su valor con el mayor de la lista.
     Se recalcula cuando el JavaScript de la página llena los números. */
  const numero = t => { const n = parseFloat(String(t || '').replace(/[^\d,.-]/g, '').replace(',', '.')); return isFinite(n) ? n : 0; };
  const pintar = list => {
    const rows = [...list.querySelectorAll('.kpi-row')];
    const vals = rows.map(r => numero(r.querySelector('.kpi-val')?.textContent));
    const max = Math.max(0, ...vals);
    rows.forEach((r, i) => { const f = r.querySelector('.kpi-bar i'); if (f) f.style.width = (max > 0 && vals[i] > 0 ? Math.max(4, vals[i] / max * 100) : 0) + '%'; });
  };
  document.querySelectorAll('.kpi-list').forEach(list => {
    pintar(list);
    new MutationObserver(() => pintar(list)).observe(list, { subtree: true, childList: true, characterData: true });
  });

  /* Selector segmentado (Semana / Mes / Año) */
  document.querySelectorAll('.seg').forEach(s => s.addEventListener('click', e => {
    const b = e.target.closest('button');
    if (!b) return;
    s.querySelectorAll('button').forEach(x => x.classList.toggle('on', x === b));
  }));
});

/* =====================================================================
   EcoCharts: gráficos con Chart.js usando el estilo de EcoCircular.
   Uso desde una vista:
     EcoCharts.area('canvasId', etiquetas, datos, 'kg');
     EcoCharts.donut('canvasId', etiquetas, datos, colores, 'Texto centro', 'subtexto');
   ===================================================================== */
window.EcoCharts = (() => {
  const css = (name) => getComputedStyle(document.body).getPropertyValue(name).trim();
  const navy = '#14275A';
  const ready = () => {
    if (!window.Chart) { console.warn('Chart.js no se cargó.'); return false; }
    Chart.defaults.font.family = 'Figtree, system-ui, sans-serif';
    Chart.defaults.color = '#8A94A6';
    return true;
  };
  const tooltip = {
    backgroundColor: navy, padding: 10, cornerRadius: 8, displayColors: false,
    titleFont: { weight: '600' }, bodyFont: { weight: '700', size: 14 }
  };
  const hexAlpha = (hex, a) => {
    const h = hex.replace('#', '');
    const n = parseInt(h.length === 3 ? h.split('').map(c => c + c).join('') : h, 16);
    return `rgba(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255}, ${a})`;
  };
  const centerText = {
    id: 'ecoCenterText',
    afterDraw(chart, args, opts) {
      if (!opts || !opts.title) return;
      const { ctx, chartArea: { left, right, top, bottom } } = chart;
      const x = (left + right) / 2, y = (top + bottom) / 2;
      ctx.save();
      ctx.textAlign = 'center';
      ctx.fillStyle = navy;
      ctx.font = '800 26px "Bricolage Grotesque", sans-serif';
      ctx.fillText(opts.title, x, y + 4);
      ctx.fillStyle = '#5B6878';
      ctx.font = '12px Figtree, sans-serif';
      ctx.fillText(opts.sub || '', x, y + 24);
      ctx.restore();
    }
  };

  function area(id, labels, data, unit, color) {
    const el = document.getElementById(id);
    if (!el || !ready()) return null;
    const c = color || css('--role-chart') || '#4E9A2B';
    return new Chart(el, {
      type: 'line',
      data: {
        labels,
        datasets: [{
          data, borderColor: c, borderWidth: 3.5, tension: .4, fill: true,
          backgroundColor: (ctx) => {
            const { ctx: g, chartArea } = ctx.chart;
            if (!chartArea) return 'transparent';
            const grad = g.createLinearGradient(0, chartArea.top, 0, chartArea.bottom);
            grad.addColorStop(0, hexAlpha(c, .28));
            grad.addColorStop(1, hexAlpha(c, 0));
            return grad;
          },
          pointRadius: 0, pointHoverRadius: 7, pointHoverBackgroundColor: '#fff',
          pointHoverBorderColor: c, pointHoverBorderWidth: 4
        }]
      },
      options: {
        responsive: true, maintainAspectRatio: false,
        interaction: { mode: 'index', intersect: false },
        plugins: {
          legend: { display: false },
          tooltip: { ...tooltip, callbacks: { label: (i) => `${i.parsed.y.toLocaleString('es-CR')} ${unit || ''}` } }
        },
        scales: {
          x: { grid: { display: false }, border: { display: false } },
          y: { beginAtZero: true, grid: { color: '#EDF0F4' }, border: { display: false }, ticks: { maxTicksLimit: 5 } }
        }
      }
    });
  }

  function donut(id, labels, data, colors, title, sub) {
    const el = document.getElementById(id);
    if (!el || !ready()) return null;
    const total = data.reduce((a, b) => a + b, 0);
    return new Chart(el, {
      type: 'doughnut',
      data: { labels, datasets: [{ data, backgroundColor: colors, borderColor: '#fff', borderWidth: 3, hoverOffset: 6 }] },
      options: {
        responsive: true, maintainAspectRatio: false, cutout: '70%',
        plugins: {
          legend: { display: false },
          ecoCenterText: { title, sub },
          tooltip: { ...tooltip, displayColors: true, callbacks: { label: (i) => ` ${i.label}: ${Math.round(i.parsed / total * 100)} %` } }
        }
      },
      plugins: [centerText]
    });
  }

  return { area, donut };
})();
