(() => {
  'use strict';
  const root = document.querySelector('[data-eco-detail]');
  if (!root || !window.EcoApi) return;

  const id = Number(root.dataset.id);
  const type = root.dataset.ecoDetail;
  const area = root.querySelector('[data-fields]');
  const message = root.querySelector('[data-error]');
  if (!Number.isInteger(id) || id <= 0) {
    message.textContent = 'Identificador inválido.';
    message.classList.remove('d-none');
    return;
  }

  // Las fechas del backend pueden llegar como "YYYY-MM-DD", con hora, o como ISO con zona.
  // Las fechas sin hora se mantienen como fecha de calendario (sin cambios por huso horario).
  const formatDate = (value) => {
    if (value == null || value === '') return 'Sin registrar';
    const raw = String(value).trim();
    const m = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::(\d{2})(?:\.\d+)?)?(Z|[+-]\d{2}:?\d{2})?)?$/.exec(raw);
    if (!m) return raw;
    const [, ys, mos, ds, hh, mm, , zone] = m;
    const year = Number(ys), month = Number(mos), day = Number(ds);
    const validDay = new Date(Date.UTC(year, month - 1, day));
    if (validDay.getUTCFullYear() !== year || validDay.getUTCMonth() !== month - 1 || validDay.getUTCDate() !== day) return raw;
    const calendar = `${ds}/${mos}/${ys}`;
    if (hh === undefined) return calendar;
    const hour = Number(hh), minute = Number(mm);
    if (hour > 23 || minute > 59) return raw;
    // Si se declara Z u offset, convertir a horario de Costa Rica; con fecha sin zona,
    // respetar la hora guardada para no inventar una conversión de UTC.
    if (zone) {
      const iso = raw.replace(' ', 'T');
      const parsed = new Date(iso);
      if (!Number.isNaN(parsed.getTime())) {
        return new Intl.DateTimeFormat('es-CR', {
          timeZone: 'America/Costa_Rica', day: '2-digit', month: '2-digit', year: 'numeric',
          hour: 'numeric', minute: '2-digit', hour12: true
        }).format(parsed);
      }
    }
    const twelve = hour % 12 || 12;
    return `${calendar} — ${twelve}:${mm} ${hour < 12 ? 'a. m.' : 'p. m.'}`;
  };

  const fields = type === 'oferta'
    ? [['publicacion', 'Publicación'], ['ofertante', 'Ofertante'], ['cantidadSolicitada', 'Cantidad solicitada'],
       ['mensaje', 'Mensaje'], ['estado', 'Estado'], ['fechaOferta', 'Fecha de oferta'],
       ['fechaPropuestaEntrega', 'Entrega propuesta']]
    : [['publicacion', 'Publicación'], ['estado', 'Estado'], ['fechaAcuerdo', 'Acuerdo'],
       ['fechaEntrega', 'Entrega'], ['cantidadEntregada', 'Cantidad entregada']];
  const dateKeys = new Set(['fechaOferta', 'fechaPropuestaEntrega', 'fechaAcuerdo', 'fechaEntrega']);
  const line = (value, label) => {
    const row = document.createElement('div');
    row.className = 'row border-bottom py-2';
    const title = document.createElement('strong');
    title.className = 'col-sm-4';
    title.textContent = label;
    const content = document.createElement('span');
    content.className = 'col-sm-8';
    content.textContent = value ?? 'Sin registrar';
    row.append(title, content);
    return row;
  };
  const path = type === 'oferta' ? `intercambios/ofertas/${id}` : `intercambios/acuerdos/${id}`;
  EcoApi.request(path).then(x => {
    area.replaceChildren();
    for (const [key, label] of fields) {
      area.append(line(dateKeys.has(key) ? formatDate(x[key]) : x[key], label));
    }
    if (x.idPublicacion) {
      const link = document.createElement('a');
      link.href = `/Publicaciones/Detalle/${encodeURIComponent(x.idPublicacion)}`;
      link.className = 'btn btn-outline-success mt-3';
      link.textContent = 'Ver publicación';
      area.append(link);
    }
  }).catch(e => {
    area.textContent = '';
    message.textContent = e.message || 'No se pudo consultar el registro.';
    message.classList.remove('d-none');
  });
})();
