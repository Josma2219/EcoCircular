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
    const type = res.headers.get('content-type') || '';
    const result = type.includes('application/json') ? await res.json() : null;
    if (!res.ok) {
      if (res.status === 401) throw Error('Tu sesión terminó. Iniciá sesión para continuar.');
      if (res.status === 403) throw Error('No tenés permisos para esta acción.');
      if (res.status === 409) throw Error(result?.mensaje || 'No se pudo realizar la operación debido al estado actual de los datos.');
      const details = result?.errors ? Object.values(result.errors).flat().join(' ') : null;
      throw Error(result?.mensaje || details || `No se completó la operación (${res.status}).`);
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
