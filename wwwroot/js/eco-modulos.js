// Módulos restantes: cada vista coloca data-eco-module en su contenedor.
// Todas las operaciones de escritura usan EcoApi (cookie + antifalsificación).
(() => {
const root=document.querySelector('[data-eco-module]');if(!root||!window.EcoApi)return;
const mode=root.dataset.ecoModule, qs=(s)=>root.querySelector(s);
const el=(tag,cls,text)=>{const e=document.createElement(tag);if(cls)e.className=cls;if(text!=null)e.textContent=String(text);return e;};
const box=qs('[data-feedback]');const err=e=>EcoApi.alert(box,e.message||String(e));
const api=(path,method='GET',data)=>EcoApi.request(path,method,data);
const display=(x)=>x==null?'':typeof x==='boolean'?(x?'Sí':'No'):String(x);
const date=(x)=>x?String(x).slice(0,10):'';
function table(items,columns,actions){const target=qs('[data-list]');if(!target)return;target.replaceChildren();if(!items.length){target.append(el('p','text-muted py-3','No hay registros para mostrar.'));return;}const tbl=el('table','table table-sm table-hover align-middle');const head=el('thead');const tr=el('tr');for(const [key,label] of columns)tr.append(el('th','',label));if(actions)tr.append(el('th','','Acciones'));head.append(tr);tbl.append(head);const body=el('tbody');for(const item of items){const row=el('tr');for(const [key] of columns){row.append(el('td','',display(item[key])));}if(actions){const cell=el('td');actions(item,cell);row.append(cell);}body.append(row);}tbl.append(body);target.append(tbl);}
function btn(text,fn,style='btn-outline-success'){const b=el('button','btn btn-sm '+style,text);b.type='button';b.onclick=async()=>{try{await fn();}catch(e){err(e);}};return b;}
function link(text,url){const a=el('a','btn btn-sm btn-outline-success',text);a.href=url;return a;}
function fillSelect(select,items,id,name){select.replaceChildren(new Option('Seleccione...',''));for(const x of items){const o=el('option','',x[name]);o.value=x[id];select.append(o);}}
const formData=()=>{const f=qs('form'),data=Object.fromEntries(new FormData(f).entries());
 for(const key of ['provincia','canton','distrito']){
   const field=f.elements.namedItem(key);
   if(field?.tagName==='SELECT'){
     if(!field.value||field.value==='retry')throw Error('Seleccioná provincia, cantón y distrito antes de guardar.');
     data[key]=field.selectedOptions[0]?.dataset.name||field.selectedOptions[0]?.textContent||'';
   }
 }return data;};
function attachSubmit(fn){const f=qs('form');if(!f)return;f.addEventListener('submit',async e=>{e.preventDefault();try{await fn(f);EcoApi.alert(box,'Operación realizada correctamente.',true);}catch(ex){err(ex);}});}
// Indicadores en formato de lista con barra: la barra compara cada valor con el mayor de la lista.
function renderCards(data){const d=qs('[data-stats]');if(!d)return;d.className='kpi-list kpi-cols mb-4';d.replaceChildren();const look=[['arrow-repeat','g'],['clipboard-data','b'],['cloud-check','y'],['check2-circle','b']];const vals=Object.values(data).map(x=>Number(x||0));const max=Math.max(0,...vals);let i=0;for(const [name,v] of Object.entries(data)){const [icon,tone]=look[i%look.length];const n=Number(v||0);const row=el('div','kpi-row kpi-'+tone),lbl=el('span','kpi-lbl'),bar=el('span','kpi-bar'),fill=el('i');lbl.append(el('i','bi bi-'+icon),document.createTextNode(name));fill.style.width=(max>0&&n>0?Math.max(4,n/max*100):0)+'%';bar.append(fill);row.append(lbl,bar,el('b','kpi-val',n.toLocaleString('es-CR')));d.append(row);i++;}}
function solicitarPeso(){return new Promise(resolve=>{
 const overlay=el('div','modal fade');overlay.tabIndex=-1;overlay.setAttribute('aria-labelledby','ecoPesoTitulo');
 const dialog=el('div','modal-dialog modal-dialog-centered'),content=el('form','modal-content border-0 shadow-lg rounded-4');
 const header=el('div','modal-header border-0 pb-0'),title=el('h2','modal-title fs-5 fw-bold','Completar recolección');title.id='ecoPesoTitulo';
 const body=el('div','modal-body'),footer=el('div','modal-footer border-0');
 header.append(title);body.append(el('p','text-secondary small','Registrá el peso real recuperado y, si corresponde, una observación.'));
 const label=el('label','form-label fw-semibold','Peso recuperado (kg)');const input=el('input','form-control mb-3');input.type='number';input.min='0.001';input.step='0.001';input.required=true;label.append(input);
 const obslabel=el('label','form-label fw-semibold','Observaciones (opcional)'),obs=el('textarea','form-control');obs.rows=3;obs.maxLength=500;obslabel.append(obs);body.append(label,obslabel);
 const cancel=el('button','btn btn-outline-secondary rounded-pill px-4','Cancelar');cancel.type='button';const save=el('button','btn btn-success rounded-pill px-4','Confirmar entrega');save.type='submit';footer.append(cancel,save);
 content.append(header,body,footer);dialog.append(content);overlay.append(dialog);document.body.append(overlay);
 const modal=window.bootstrap?.Modal?new bootstrap.Modal(overlay,{backdrop:'static',keyboard:false}):null;
 let decided=false;const done=value=>{if(decided)return;decided=true;if(modal){overlay.addEventListener('hidden.bs.modal',()=>{modal.dispose();overlay.remove();resolve(value);},{once:true});modal.hide();}else{overlay.remove();resolve(value);}};
 cancel.onclick=()=>done(null);
 content.onsubmit=e=>{e.preventDefault();const pesoKg=Number(input.value);if(!Number.isFinite(pesoKg)||pesoKg<0.001){input.classList.add('is-invalid');return;}done({pesoKg,observaciones:obs.value.trim()});};
 if(modal)modal.show();else{overlay.classList.add('show');overlay.style.cssText='display:block;background:rgba(0,0,0,.55);z-index:2100';}
 setTimeout(()=>input.focus(),150);
 });}
const refresh=()=>main().catch(err);
async function main(){
if(mode==='centros'||mode==='mapa'||mode==='cercanos'){
 const materiales=await api('catalogos/materiales');
 const select=qs('[name=material]'), locationField=qs('[name=ubicacion]');
 const query=new URLSearchParams(window.location.search);
 if(select){const previous=select.value||query.get('material')||'';fillSelect(select,materiales,'idMaterial','nombre');select.options[0].text='Todos los materiales';select.value=previous;}
 if(locationField && !locationField.dataset.ready){locationField.value=query.get('ubicacion')||'';locationField.dataset.ready='1';}
 const form=qs('#ecoMapFilters');if(form&&!form.dataset.ready){form.dataset.ready='1';form.addEventListener('submit',e=>{e.preventDefault();history.replaceState(null,'','/CentrosAcopio/Mapa?'+new URLSearchParams(new FormData(form)));refresh();});}
 const nearbyForm=qs('#ecoNearbyFilters');if(nearbyForm&&!nearbyForm.dataset.ready){nearbyForm.dataset.ready='1';nearbyForm.addEventListener('submit',e=>{e.preventDefault();refresh();});}
 const prov=qs('[name=provincia]');if(prov&&!prov.dataset.wired){prov.dataset.wired='1';prov.addEventListener('change',refresh);}
 const normalize=s=>String(s||'').normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLocaleLowerCase('es');
 const selected=Number(select?.value||0),provincia=prov?.value||'',term=normalize((locationField?.value||'').trim());
 const centros=await api('organizaciones/centros'+(selected?'?material='+encodeURIComponent(selected):''));
 let items=centros.filter(c=>(!provincia||normalize(c.provincia).includes(normalize(provincia)))&&(!term||[c.nombre,c.provincia,c.canton,c.distrito,c.direccion].some(v=>normalize(v).includes(term))));

 if(qs('#ecoMapCount'))qs('#ecoMapCount').textContent=`${items.length} centro(s) coinciden con los filtros.`;
 const mapDiv=qs('[data-map]');if(mapDiv&&window.L){if(root._map){root._map.remove();}const map=L.map(mapDiv).setView([9.93,-84.09],8);root._map=map;L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:18,attribution:'© OpenStreetMap contributors'}).addTo(map);for(const c of items){if(Number.isFinite(+c.latitud)&&Number.isFinite(+c.longitud)){const marker=L.marker([+c.latitud,+c.longitud]).addTo(map);const div=document.createElement('div');div.append(el('strong','',c.nombre),document.createElement('br'),el('span','',c.direccion));const a=el('a','','Cómo llegar');a.href=`https://www.google.com/maps?q=${c.latitud},${c.longitud}`;a.target='_blank';a.rel='noopener noreferrer';div.append(document.createElement('br'),a);marker.bindPopup(div);}}setTimeout(()=>map.invalidateSize(),150);}
 table(items,[['nombre','Centro'],['provincia','Provincia'],['canton','Cantón'],['direccion','Dirección'],['horario','Horario']],(c,td)=>td.append(link('Ver centro',`/CentrosAcopio/Detalle/${c.idCentro}`)));
 const centerId=Number(root.dataset.id);if(centerId){const c=items.find(x=>x.idCentro===centerId);const detail=qs('[data-detail]');if(detail&&c){detail.textContent=`${c.nombre} — ${c.direccion}. Horario: ${c.horario??'No especificado'}.`;}}
 if(mode==='cercanos'&&qs('[data-locate]'))qs('[data-locate]').onclick=()=>{
   if(!navigator.geolocation){err(new Error('Este navegador no permite acceder a la ubicación. Podés buscar por provincia o dirección.'));return;}
   navigator.geolocation.getCurrentPosition(pos=>{
     const toRad=n=>n*Math.PI/180,lat=pos.coords.latitude,lon=pos.coords.longitude;
     const km=c=>{const clat=Number(c.latitud),clon=Number(c.longitud);if(!Number.isFinite(clat)||!Number.isFinite(clon))return Infinity;
       const dLat=toRad(clat-lat),dLon=toRad(clon-lon);const z=Math.sin(dLat/2)**2+Math.cos(toRad(lat))*Math.cos(toRad(clat))*Math.sin(dLon/2)**2;return 12742*Math.asin(Math.min(1,Math.sqrt(z)));};
     items=items.map(c=>({...c,distanciaKm:Number.isFinite(km(c))?km(c).toFixed(1):'Sin coordenadas'}))
       .sort((a,b)=>(Number.parseFloat(a.distanciaKm)||Infinity)-(Number.parseFloat(b.distanciaKm)||Infinity));
     table(items,[['nombre','Centro'],['provincia','Provincia'],['direccion','Dirección'],['distanciaKm','Distancia (km)']],
       (c,t)=>t.append(link('Ver',`/CentrosAcopio/Detalle/${c.idCentro}`)));
   },()=>err(new Error('No se pudo obtener la ubicación. Podés utilizar los filtros manuales.')),
   {enableHighAccuracy:false,timeout:12000,maximumAge:300000});
 };return;
}
if(mode==='cooperativas'){const list=await api('organizaciones/cooperativas');table(list,[['nombre','Cooperativa'],['provincia','Provincia'],['telefono','Teléfono'],['totalCentros','Centros']],(c,t)=>t.append(link('Ver',`/Cooperativas/Detalle/${c.idCooperativa}`)));return;}
if(mode==='cooperativa-detalle'){const id=root.dataset.id,coops=await api('organizaciones/cooperativas'),c=coops.find(x=>x.idCooperativa==id);if(!c)throw Error('Cooperativa no encontrada.');qs('[data-detail]').textContent=`${c.nombre}: ${c.descripcion||''} · ${c.provincia||''} · ${c.correo||''}`;const mats=await api(`organizaciones/cooperativas/${id}/materiales`);table(mats,[['nombre','Material'],['observaciones','Observaciones']]);return;}
if(mode==='solicitar'){const [centros,mats,units]=await Promise.all([api('organizaciones/centros'),api('catalogos/materiales'),api('catalogos/unidades')]);fillSelect(qs('[name=idCentro]'),centros,'idCentro','nombre');fillSelect(qs('[name=idMaterial]'),mats,'idMaterial','nombre');fillSelect(qs('[name=idUnidad]'),units,'idUnidad','nombre');const requestedCenter=new URLSearchParams(location.search).get('centro');if(requestedCenter && centros.some(x=>String(x.idCentro)===requestedCenter))qs('[name=idCentro]').value=requestedCenter;attachSubmit(async()=>{const v=formData();await api('recolecciones/solicitudes','POST',{...v,idCentro:+v.idCentro,idMaterial:+v.idMaterial,idUnidad:+v.idUnidad,cantidadEstimada:+v.cantidadEstimada,fechaSolicitada:v.fechaSolicitada||null});qs('form').reset();});return;}
if(mode==='mis-solicitudes'){const list=await api('recolecciones/mis-solicitudes');table(list,[['centro','Centro'],['material','Material'],['cantidadEstimada','Cantidad'],['estado','Estado'],['fechaCreacion','Registro']],(x,t)=>{if(x.estado==='Pendiente')t.append(btn('Cancelar',async()=>{if(!await EcoConfirm({title:'Cancelar solicitud',message:'¿Querés cancelar esta solicitud de recolección?',confirmText:'Cancelar solicitud',danger:true}))return;await api(`recolecciones/solicitudes/${x.idSolicitud}/cancelar`,'PATCH');refresh();},'btn-outline-danger'));});return;}
if(mode==='cooperativa-recolecciones'){const items=await api('recolecciones/cooperativa');table(items,[['solicitante','Solicitante'],['centro','Centro'],['material','Material'],['cantidadEstimada','Cantidad'],['estado','Estado']],(x,t)=>{if(x.estado==='Pendiente'){for(const estado of ['Aceptada','Rechazada'])t.append(btn(estado,async()=>{await api(`recolecciones/solicitudes/${x.idSolicitud}/estado`,'PATCH',{estado});refresh();}));}if(x.estado==='Aceptada')t.append(btn('Completar',async()=>{const datos=await solicitarPeso();if(!datos)return;await api(`recolecciones/solicitudes/${x.idSolicitud}/completar`,'POST',datos);refresh();}));});return;}
if(mode==='entrega-directa'){const co=await api('organizaciones/mi-cooperativa'),[centros,mats]=await Promise.all([api(`organizaciones/centros?cooperativa=${co.idCooperativa}`),api('catalogos/materiales')]);fillSelect(qs('[name=idCentro]'),centros,'idCentro','nombre');fillSelect(qs('[name=idMaterial]'),mats,'idMaterial','nombre');qs('[name=fecha]').value=new Date().toISOString().slice(0,10);attachSubmit(async()=>{const v=formData();await api('recolecciones/entrega-directa','POST',{...v,idCentro:+v.idCentro,idMaterial:+v.idMaterial,pesoKg:+v.pesoKg});qs('form').reset();});return;}
if(mode==='mis-centros'){const co=await api('organizaciones/mi-cooperativa'),centros=await api(`organizaciones/centros?cooperativa=${co.idCooperativa}`);table(centros,[['nombre','Centro'],['direccion','Dirección'],['horario','Horario']],(c,t)=>t.append(link('Editar',`/PanelCooperativa/EditarCentro/${c.idCentro}`)));return;}
if(mode==='editar-centro-coop'){const id=Number(root.dataset.id),centros=await api('organizaciones/centros'),actual=centros.find(c=>c.idCentro===id);if(!actual)throw Error('Centro no encontrado.');qs('[name=horario]').value=actual.horario||'';const [mats,accepted]=await Promise.all([api('catalogos/materiales'),api(`organizaciones/centros/${id}/materiales`)]);const allowed=new Set(accepted.map(x=>x.idMaterial));const list=qs('[data-checkboxes]');for(const m of mats){const wrap=el('label','d-block mb-2');const cb=el('input','form-check-input me-2');cb.type='checkbox';cb.value=m.idMaterial;cb.checked=allowed.has(m.idMaterial);wrap.append(cb,document.createTextNode(m.nombre));list.append(wrap);}attachSubmit(async()=>{await api(`organizaciones/centros/${id}/datos-cooperativa`,'PUT',{horario:qs('[name=horario]').value,materiales:[...list.querySelectorAll('input:checked')].map(x=>+x.value)});});return;}
if(mode==='impacto'||mode==='reporte'||mode==='coop-reporte'||mode==='admin-resumen'||mode==='coop-resumen'){
 let endpoint=mode.includes('coop-')?'impacto/mi-cooperativa':'impacto/resumen';
 // Catálogos para filtros: se cargan una sola vez y se mantienen en posteriores búsquedas.
 const f=qs('form');
 if(f && !f.dataset.impactFiltersReady && (mode==='impacto'||mode==='reporte'||mode==='coop-reporte')){
   f.dataset.impactFiltersReady='1';
   const category=f.elements.namedItem('categoria'),material=f.elements.namedItem('material'),center=f.elements.namedItem('centro'),cooperativa=f.elements.namedItem('cooperativa');
   try{
     const [cats,mats,centers]=await Promise.all([api('catalogos/categorias'),api('catalogos/materiales'),api('organizaciones/centros')]);
     if(category){cats.filter(x=>x.activa).forEach(x=>category.add(new Option(x.nombre,x.idCategoria)));}
     if(material){const active=mats.filter(x=>x.activo);const populate=()=>{const old=material.value;material.replaceChildren(new Option('Todos los materiales',''));active.filter(x=>!category?.value||Number(x.idCategoria)===Number(category.value)).forEach(x=>material.add(new Option(x.nombre,x.idMaterial)));if([...material.options].some(x=>x.value===old))material.value=old;};category?.addEventListener('change',populate);populate();}
     if(cooperativa){const organizations=await api('organizaciones/cooperativas');organizations.forEach(x=>cooperativa.add(new Option(x.nombre,x.idCooperativa)));}
     if(center){let allowed=centers;if(mode==='coop-reporte'){
       const coop=await api('organizaciones/mi-cooperativa');allowed=centers.filter(x=>Number(x.idCooperativa)===Number(coop.idCooperativa));
     }const populateCenters=()=>{const old=center.value;center.replaceChildren(new Option('Todos los centros',''));allowed.filter(x=>!cooperativa?.value||Number(x.idCooperativa)===Number(cooperativa.value)).forEach(x=>center.add(new Option(x.nombre,x.idCentro)));if([...center.options].some(x=>x.value===old))center.value=old;};cooperativa?.addEventListener('change',populateCenters);populateCenters();}
   }catch(e){err(e);}
 }

 const v=formData();const params=new URLSearchParams();for(const k of ['desde','hasta','categoria','material','centro','cooperativa'])if(v[k])params.set(k,v[k]);const response=await api(endpoint+'?'+params.toString());
 const {general,categorias,meses,origenes,estimaciones}=response;
 renderCards({'Kg recuperados':general.totalKg,'Movimientos':general.totalMovimientos,'CO₂e estimado (kg)':estimaciones.co2eEstimadoKg??0,'Movimientos con factor':estimaciones.movimientosConFactor});
 table(categorias,[['categoria','Categoría'],['kilogramos','Kg recuperados'],['movimientos','Movimientos']]);
 const output=qs('[data-graph]');if(output&&window.Chart){if(root._chart)root._chart.destroy();
   // Alto fijo: el gráfico mide lo mismo antes y después de filtrar (antes Chart.js recalculaba la proporción al recrearlo).
   if(!output.parentElement.classList.contains('eco-chart-box')){const box=el('div','eco-chart-box');output.removeAttribute('height');output.replaceWith(box);box.append(output);}
   const barColor=getComputedStyle(document.body).getPropertyValue('--role-chart').trim()||'#4E9A2B';
   root._chart=new Chart(output,{type:'bar',data:{labels:meses.map(x=>`${x.mes}/${x.anio}`),datasets:[{label:'Kg recuperados',data:meses.map(x=>x.kilogramos),backgroundColor:barColor,borderRadius:8,maxBarThickness:56}]},options:{responsive:true,maintainAspectRatio:false,plugins:{legend:{display:false},tooltip:{backgroundColor:'#14275A',padding:10,cornerRadius:8,displayColors:false,callbacks:{label:c=>`${Number(c.parsed.y).toLocaleString('es-CR')} kg`}}},scales:{x:{grid:{display:false},border:{display:false}},y:{beginAtZero:true,grid:{color:'#EDF0F4'},border:{display:false},ticks:{maxTicksLimit:5}}}}});}
 // Botón Filtrar con ícono y menú "Exportar" (Imprimir y Descargar PDF) en lugar de dos botones sueltos.
 const filterBtn=qs('form button:not([type=button])');if(filterBtn&&!filterBtn.dataset.styled){filterBtn.dataset.styled='1';filterBtn.classList.remove('btn-success');filterBtn.classList.add('btn-eco');filterBtn.insertAdjacentHTML('afterbegin','<i class="bi bi-funnel me-1"></i>');filterBtn.parentElement.classList.add('d-flex','flex-wrap','gap-2','align-items-end');}
 const print=qs('[data-print]');if(print&&!qs('[data-export]')){
   const wrap=el('div','dropdown eco-export');wrap.dataset.export='1';
   const toggle=el('button','btn btn-navy dropdown-toggle');toggle.type='button';toggle.setAttribute('data-bs-toggle','dropdown');toggle.setAttribute('aria-expanded','false');toggle.innerHTML='<i class="bi bi-download me-1"></i>Exportar';
   const menu=el('ul','dropdown-menu dropdown-menu-end eco-export-menu');
   const item=(icon,text,fn)=>{const li=el('li'),b=el('button','dropdown-item');b.type='button';b.innerHTML=`<i class="bi bi-${icon} me-2"></i>`;b.append(document.createTextNode(text));b.onclick=fn;li.append(b);return li;};
   menu.append(item('printer','Imprimir reporte',()=>window.print()),item('file-earmark-pdf','Descargar PDF',()=>{const filters=new URLSearchParams();const v=formData();for(const k of ['desde','hasta','categoria','material','centro','cooperativa'])if(v[k])filters.set(k,v[k]);
       if(mode==='coop-reporte')filters.set('cooperativa','true');if(filters.has('cooperativa')&&mode!=='coop-reporte'){filters.set('organizacion',filters.get('cooperativa'));filters.delete('cooperativa');}location.assign('/Reportes/Descargar?'+filters.toString());}));
   wrap.append(toggle,menu);print.replaceWith(wrap);}
 const filter=qs('form');if(filter&&!filter.dataset.wired){filter.dataset.wired='1';filter.addEventListener('submit',e=>{e.preventDefault();refresh()});}return;
}
if(mode==='admin-cooperativas'){const items=await api('organizaciones/administracion/cooperativas');table(items,[['idCooperativa','ID'],['nombre','Nombre'],['provincia','Provincia'],['activa','Activa'],['totalCentros','Centros']],(x,t)=>{t.append(link('Editar',`/Administracion/EditarCooperativa/${x.idCooperativa}`));t.append(btn(x.activa?'Desactivar':'Activar',async()=>{if(!await EcoConfirm({title:'Cambiar estado de cooperativa',message:'¿Querés modificar el estado de esta cooperativa?',confirmText:'Cambiar estado',danger:true}))return;await api(`organizaciones/cooperativas/${x.idCooperativa}/estado`,'PATCH',{activo:!x.activa});refresh();},'btn-outline-warning'));});return;}
if(mode==='admin-centros'){const items=await api('organizaciones/administracion/centros');table(items,[['idCentro','ID'],['nombre','Centro'],['provincia','Provincia'],['cooperativa','Cooperativa'],['activo','Activo']],(x,t)=>{t.append(link('Editar',`/Administracion/EditarCentro/${x.idCentro}`));t.append(btn(x.activo?'Desactivar':'Activar',async()=>{if(!await EcoConfirm({title:'Cambiar estado del centro',message:'¿Querés modificar el estado de este centro de acopio?',confirmText:'Cambiar estado',danger:true}))return;await api(`organizaciones/centros/${x.idCentro}/estado`,'PATCH',{activo:!x.activo});refresh();},'btn-outline-warning'));});return;}
if(mode==='admin-editar-cooperativa'){const id=Number(root.dataset.id);
 if(id){for(const x of root.querySelectorAll('[data-responsable-section]'))x.hidden=true;
  const item=(await api('organizaciones/administracion/cooperativas')).find(x=>x.idCooperativa===id);
  if(item){for(const i of qs('form').elements)if(i.name&&!['provincia','canton','distrito'].includes(i.name)&&item[i.name]!=null)i.value=item[i.name];await EcoGeografia.set('ac',item.provincia,item.canton,item.distrito);}}
 attachSubmit(async()=>{const data=formData();const responsable=Number(data.idResponsable||0);
  delete data.idResponsable;delete data.cargo;
  if(!id && responsable){await api('organizaciones/cooperativas/con-responsable','POST',
     {cooperativa:data,idResponsable:responsable,cargo:qs('[name=cargo]').value||null});}
  else{await api('organizaciones/cooperativas'+(id?'/'+id:''),id?'PUT':'POST',data);}
  location.assign('/Administracion/Cooperativas');});return;}
if(mode==='admin-editar-centro'){const id=Number(root.dataset.id),coops=await api('organizaciones/cooperativas');fillSelect(qs('[name=idCooperativa]'),coops,'idCooperativa','nombre');if(id){const item=(await api('organizaciones/administracion/centros')).find(x=>x.idCentro===id);if(item){for(const i of qs('form').elements)if(i.name&&!['provincia','canton','distrito'].includes(i.name)&&item[i.name]!=null)i.value=item[i.name];await EcoGeografia.set('ce',item.provincia,item.canton,item.distrito);}}attachSubmit(async()=>{const v=formData();await api('organizaciones/centros'+(id?'/'+id:''),id?'PUT':'POST',{...v,idCooperativa:v.idCooperativa?+v.idCooperativa:null,latitud:+v.latitud,longitud:+v.longitud});location.assign('/Administracion/Centros');});return;}
if(mode==='admin-factores'){table(await api('impacto/factores'),[['material','Material'],['kgCO2eEvitadosPorKg','Factor CO₂e/kg'],['fuente','Fuente'],['fechaInicioVigencia','Desde'],['fechaFinVigencia','Hasta']],
 (f,td)=>td.append(link('Editar',`/Administracion/EditarFactor/${f.idFactor}`)));return;}
if(mode==='admin-factor-crear'){const id=Number(root.dataset.id),mats=await api('catalogos/materiales');fillSelect(qs('[name=idMaterial]'),mats,'idMaterial','nombre');
 if(id){const f=(await api('impacto/factores')).find(x=>x.idFactor===id);if(!f)throw Error('Factor inexistente.');
  for(const input of qs('form').elements)if(input.name && f[input.name]!=null)input.value=input.type==='date'?date(f[input.name]):f[input.name];}
 attachSubmit(async()=>{const v=formData();await api('impacto/factores'+(id?'/'+id:''),id?'PUT':'POST',
 {...v,idMaterial:+v.idMaterial,kgCO2eEvitadosPorKg:+v.kgCO2eEvitadosPorKg,fechaFinVigencia:v.fechaFinVigencia||null});
 location.assign('/Administracion/Factores');});return;}
if(mode==='auditoria'||mode==='errores'||mode==='movimientos'){const paths={auditoria:'impacto/auditoria',errores:'impacto/errores',movimientos:'impacto/movimientos'};const cols={auditoria:[['fecha','Fecha'],['correo','Usuario'],['tablaAfectada','Tabla'],['accion','Acción'],['detalle','Detalle']],errores:[['fecha','Fecha'],['modulo','Módulo'],['mensaje','Mensaje']],movimientos:[['fechaMovimiento','Fecha'],['material','Material'],['centro','Centro'],['origen','Origen'],['pesoKg','Kg']]};table(await api(paths[mode]),cols[mode]);return;}
if(mode==='coop-organizacion'){
 const o=await api('organizaciones/mi-organizacion'),target=qs('[data-organizacion]');target.replaceChildren();
 for(const [key,title] of [['nombre','Nombre'],['cedulaJuridica','Cédula jurídica'],['correo','Correo'],['telefono','Teléfono'],['descripcion','Descripción'],['provincia','Provincia'],['canton','Cantón'],['distrito','Distrito'],['direccion','Dirección']]){const row=el('p','mb-2');row.append(el('strong','',title+': '),document.createTextNode(display(o[key])||'Sin registrar'));target.append(row);}return;
}
if(mode==='coop-editar-organizacion'){
 const o=await api('organizaciones/mi-organizacion');for(const input of qs('form').elements)if(input.name && o[input.name]!=null)input.value=o[input.name];
 attachSubmit(async()=>{await api('organizaciones/mi-organizacion','PUT',formData());location.assign('/PanelCooperativa/MiOrganizacion');});return;
}
if(mode==='coop-materiales'){const co=await api('organizaciones/mi-cooperativa');const [items,mats]=await Promise.all([api(`organizaciones/cooperativas/${co.idCooperativa}/materiales`),api('catalogos/materiales')]);fillSelect(qs('[name=idMaterial]'),mats,'idMaterial','nombre');table(items,[['nombre','Material'],['observaciones','Observaciones']],(m,t)=>t.append(btn('Quitar',async()=>{if(!await EcoConfirm({title:'Quitar material',message:'¿Querés quitar este material de la cooperativa?',confirmText:'Quitar material',danger:true}))return;await api(`organizaciones/cooperativas/${co.idCooperativa}/materiales/${m.idMaterial}`,'DELETE');refresh();},'btn-outline-danger')));attachSubmit(async()=>{const v=formData();
  const materialId=Number(v.idMaterial);
  if(!Number.isInteger(materialId)||materialId<=0)throw Error('Seleccioná un material antes de presionar Agregar.');
  if(items.some(x=>Number(x.idMaterial)===materialId))throw Error('Este material ya está asociado a la cooperativa.');
  await api(`organizaciones/cooperativas/${co.idCooperativa}/materiales`,'POST',{idMaterial:materialId,observaciones:v.observaciones});
  refresh();});return;}
if(mode==='admin-miembros'){const coops=await api('organizaciones/administracion/cooperativas');const selected=qs('[name=idCooperativa]');
 fillSelect(selected,coops,'idCooperativa','nombre');
 const load=async()=>{const id=Number(selected.value);if(!id){table([],[]);return;}
   const members=await api(`organizaciones/cooperativas/${id}/miembros`);
   table(members,[['idUsuario','Usuario'],['nombre','Nombre'],['apellidos','Apellidos'],['cargo','Cargo'],['activo','Activo']],
     (m,t)=>t.append(btn(m.activo?'Desactivar':'Activar',async()=>{await api(`organizaciones/cooperativas/${id}/miembros/${m.idMiembro}/estado`,'PATCH',{activo:!m.activo});await load();},'btn-outline-warning')));};
 selected.addEventListener('change',()=>load().catch(err));
 attachSubmit(async()=>{const v=formData();await api('organizaciones/miembros','POST',
   {idCooperativa:+v.idCooperativa,idUsuario:+v.idUsuario,cargo:v.cargo});await load();});return;}
}
refresh();
})();
