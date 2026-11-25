// Provincias -> cantones -> distritos de Costa Rica. No admite texto libre.
// Fuente: ubicaciones.paginasweb.cr (API pública), consumida a través del servidor.
window.EcoGeografia=(()=>{
  const cache=new Map();
  async function load(url){
    if(cache.has(url))return cache.get(url);
    const response=await fetch(url,{credentials:'same-origin'});
    if(!response.ok)throw Error('No se pudieron cargar las ubicaciones. Verificá la conexión e intentá de nuevo.');
    const data=await response.json();cache.set(url,data);return data;
  }
  const norm=s=>String(s??'').normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase().trim();
  const choices=(select,data,placeholder,selected)=>{
    select.replaceChildren(new Option(placeholder,''));
    Object.entries(data).forEach(([id,name])=>{const o=new Option(name,id);o.dataset.name=name;select.add(o);});
    const found=Array.from(select.options).find(o=>norm(o.textContent)===norm(selected)||o.value===String(selected));
    if(found)select.value=found.value;select.disabled=false;
  };
  const saveName=select=>select.options[select.selectedIndex]?.dataset.name||'';
  const controllers=new Map();
  function wire(prov,canton,distrito){
    if(!prov||!canton||!distrito||prov.dataset.ecoGeoReady)return;
    prov.dataset.ecoGeoReady='1';
    const initial={p:prov.value,c:canton.value,d:distrito.value};
    const normalizeSelect=el=>{if(el.tagName==='SELECT')return el;const sel=document.createElement('select');sel.className=el.className.replace('form-control','form-select');sel.id=el.id;sel.name=el.name;sel.required=el.required;sel.dataset.field=el.dataset.field||'';el.replaceWith(sel);return sel;};
    const p=normalizeSelect(prov),c=normalizeSelect(canton),d=normalizeSelect(distrito);
    p.dataset.ecoGeoReady='1';
    const reset=(el,label)=>{el.replaceChildren(new Option(label,''));el.disabled=true;};
    reset(p,'Cargando provincias...');reset(c,'Seleccioná una provincia');reset(d,'Seleccioná un cantón');
    const init=async()=>{
      try {choices(p,await load('/api/ubicaciones/provincias'),'Elegí una provincia',initial.p);if(p.value)await changeProvince(initial.c,initial.d);}
      catch(e){reset(p,'No disponibles; seleccioná Reintentar');p.add(new Option('Reintentar carga', 'retry'));p.disabled=false;p.title=e.message;console.warn(e);}
    };
    async function changeProvince(prefC='',prefD=''){
      reset(c,'Cargando cantones...');reset(d,'Seleccioná un cantón');
      if(!p.value){reset(c,'Seleccioná una provincia');return;}
      try{choices(c,await load('/api/ubicaciones/cantones/'+p.value),'Elegí un cantón',prefC);if(c.value)await changeCanton(prefD);}
      catch(e){reset(c,'No se pudieron cargar cantones');console.warn(e);}
    }
    async function changeCanton(prefD=''){
      reset(d,'Cargando distritos...');
      if(!c.value){reset(d,'Seleccioná un cantón');return;}
      try{choices(d,await load('/api/ubicaciones/distritos/'+p.value+'/'+c.value),'Elegí un distrito',prefD);}
      catch(e){reset(d,'No se pudieron cargar distritos');console.warn(e);}
    }
    p.addEventListener('change',()=>{if(p.value==='retry'){init();return;}changeProvince();});c.addEventListener('change',()=>changeCanton());
    const initialized=init();
    const key=p.id.replace(/(Provincia|Prov)$/,'');
    controllers.set(key,async (province,canton,district)=>{
      await initialized;
      const desired=Array.from(p.options).find(o=>norm(o.textContent)===norm(province));
      if(!desired)return false;
      p.value=desired.value;
      await changeProvince(canton,district);
      return true;
    });
  }
  // Selector de provincia para filtros de consulta (no es un formulario de dirección).
  function filterProvince(id){
    const s=document.getElementById(id);
    if(!s||s.dataset.ecoGeoReady)return;
    s.dataset.ecoGeoReady='1';
    const previous=s.value;
    async function init(){
      try {
        const data=await load('/api/ubicaciones/provincias');
        choices(s,data,'Todas las provincias',previous);
        // El módulo de centros filtra por nombre, no por código de provincia.
        Array.from(s.options).forEach(o=>{if(o.value)o.value=o.textContent;});
        if(previous)s.value=previous;
      } catch(e){
        s.replaceChildren(new Option('Todas las provincias',''));
        s.add(new Option('Reintentar carga de provincias','retry'));
        s.title=e.message;console.warn(e);
      }
    }
    s.addEventListener('change',()=>{if(s.value==='retry'){init();return;}});
    init();
  }
  function scan(){
    for(const [a,b,c] of [['pubProvincia','pubCanton','pubDistrito'],['epProvincia','epCanton','epDistrito'],['pfProvincia','pfCanton','pfDistrito'],['regProv','regCanton','regDistrito'],['acProvincia','acCanton','acDistrito'],['ceProvincia','ceCanton','ceDistrito']]){
      wire(document.getElementById(a),document.getElementById(b),document.getElementById(c));
    }
    filterProvince('ecoCentrosProvinciaFiltro');
  }
  document.readyState==='loading'?document.addEventListener('DOMContentLoaded',scan):scan();
  return {scan,set:async(prefix,province,canton,district)=>{scan();return await controllers.get(prefix)?.(province,canton,district);}};
})();
