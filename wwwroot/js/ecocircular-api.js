// Cliente de APIs: cookies de sesión + CSRF antifalsificación. No guarda claves ni tokens en localStorage.
window.EcoApi = (() => {
  let csrf = null;
  const url = '/api/';
  async function token() {
    if (csrf) return csrf;
    const r = await fetch('/api/seguridad/csrf', {credentials:'same-origin', cache:'no-store'});
    if (!r.ok) throw Error('No fue posible preparar una solicitud segura.');
    csrf = (await r.json()).token;
    return csrf;
  }
  async function request(path, method='GET', data=null) {
    const headers = {'Accept':'application/json'};
    if (method !== 'GET') headers['X-CSRF-TOKEN'] = await token();
    const opts = {method, credentials:'same-origin', headers};
    if (data instanceof FormData) opts.body = data;
    else if(data !== null) {headers['Content-Type']='application/json';opts.body=JSON.stringify(data);}
    const res = await fetch(url + path.replace(/^\//,''), opts);
    const type = (res.headers.get('content-type') || '').toLowerCase();
    let result = null;
    // Las APIs responden JSON o ProblemDetails (application/problem+json).
    // No mostrar HTML de excepciones ni trazas internas a los usuarios.
    if (type.includes('json')) {
      try { result = await res.json(); } catch (_) { result = null; }
    }
    if (!res.ok) {
      const clean = value => typeof value === 'string' ? value.trim() : '';
      const details = result?.errors && typeof result.errors === 'object'
        ? Object.entries(result.errors).flatMap(([field, errors]) =>
            (Array.isArray(errors) ? errors : [errors])
              .map(clean).filter(Boolean)
              .map(message => field && field !== '$' && field !== 'request' ? `${field}: ${message}` : message)
          ).join(' ') : '';
      // Evitar mostrar títulos genéricos de ProblemDetails como si fueran la causa.
      const title = clean(result?.title);
      const usefulTitle = title && !/^(one or more validation errors occurred\.|bad request|an error occurred while processing your request\.)$/i.test(title)
        ? title : '';
      let message = clean(result?.mensaje) || clean(result?.message) || details || clean(result?.detail) || usefulTitle;
      if (res.status === 401 && !message) message = 'Correo o contraseña incorrectos. Revisá tus datos e intentá de nuevo.';
      else if (res.status === 403 && !message) message = 'No tenés permisos para realizar esta acción.';
      else if (!message) {
        switch (res.status) {
          case 400: message = 'Revisá los datos del formulario. Completá los campos obligatorios y verificá los valores.'; break;
          case 404: message = 'No se encontró el registro solicitado. Puede que haya sido eliminado o ya no esté disponible.'; break;
          case 409: message = 'La operación entra en conflicto con el estado actual del registro. Actualizá la información e intentá nuevamente.'; break;
          case 413: message = 'El archivo o los datos enviados superan el tamaño permitido.'; break;
          case 415: message = 'El formato del archivo o de los datos no es compatible.'; break;
          case 422: message = 'La información enviada no cumple los requisitos de esta operación.'; break;
          case 429: message = 'Se realizaron demasiadas solicitudes. Intentá nuevamente más tarde.'; break;
          case 503: message = 'El servicio no está disponible temporalmente. Intentá nuevamente.'; break;
          default: message = res.status >= 500
            ? 'Ocurrió un problema interno al procesar la operación. Intentá nuevamente o avisá al administrador.'
            : 'No se pudo completar la operación. Revisá los datos e intentá nuevamente.';
        }
      }
      if (res.status >= 500 && result?.referencia) message += ` (Referencia: ${String(result.referencia).slice(0,80)})`;
      const error = new Error(message);
      error.status = res.status;
      error.details = result;
      throw error;
    }
    return result;
  }
  function alert(box, text, success=false) {
    if (!box) { if(window.EcoNotice) return window.EcoNotice(text,{title:success?'Operación correcta':'Aviso'}); console.warn(text); return; }
    box.textContent = text; box.classList.remove('d-none','alert-danger','alert-success');
    box.classList.add(success ? 'alert-success' : 'alert-danger');
    box.setAttribute('role','alert');
  }
  function text(el, value) {if(el) el.textContent = value == null ? '' : String(value);}
  const esc = s => String(s??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  return {request,alert,text,esc};
})();
