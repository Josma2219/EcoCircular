// Panel del ciudadano: elimina KPI, gráficos y actividades ficticias.
(async()=>{
  const root=document.querySelector('[data-eco-user-dashboard]');if(!root||!window.EcoApi)return;
  const $=id=>document.getElementById(id),num=n=>Number(n||0),fmt=n=>num(n).toLocaleString('es-CR',{maximumFractionDigits:2});
  try{
    const r=await EcoApi.request('portal/mi-resumen'),g=r.general;
    const values={
      ecoUserKg:fmt(g.kgAnuales)+' kg',ecoUserKgMonth:fmt(g.kgMes)+' kg',
      ecoUserOffers:fmt(g.ofertasRecibidas),ecoUserPending:fmt(g.ofertasPendientes),
      ecoUserExchanges:fmt(g.intercambiosCompletados),ecoUserPubs:fmt(g.publicacionesActivas),
      ecoUserPickups:fmt(g.recoleccionesProgramadas),ecoUserPubsAll:fmt(g.publicacionesTotales)
    };
    for(const [id,value] of Object.entries(values))if($(id))$(id).textContent=value;
    $('ecoUserAlert').textContent=g.ofertasPendientes>0?`${g.ofertasPendientes} oferta(s) esperan tu respuesta.`:'No tenés ofertas pendientes de respuesta.';
    const month=Array(12).fill(0);for(const m of r.meses||[])month[num(m.mes)-1]=num(m.kg);
    if(window.EcoCharts)EcoCharts.area('chartArea',['Ene','Feb','Mar','Abr','May','Jun','Jul','Ago','Set','Oct','Nov','Dic'],month,'kg');
    const mats=r.materiales||[],total=mats.reduce((a,b)=>a+num(b.kg),0);
    if(window.EcoCharts)EcoCharts.donut('chartDonut',mats.map(x=>x.material),mats.map(x=>num(x.kg)),['#3D7FC1','#B88A4E','#4E9A2B','#8A94A6','#9057A3','#A67C52'].slice(0,mats.length),fmt(total)+' kg','en total');
    const legend=$('ecoUserMaterialLegend');legend.replaceChildren();
    for(const m of mats){const li=document.createElement('li');li.textContent=`${m.material}: ${fmt(m.kg)} kg (${total?fmt(num(m.kg)/total*100):0} %) `;legend.append(li);}
    if(!mats.length)legend.textContent='Aún no hay materiales entregados.';
    const tbody=$('ecoUserPubRows');tbody.replaceChildren();
    for(const p of r.publicaciones||[]){const tr=document.createElement('tr');for(const v of [p.titulo,p.tipoOperacion,p.ofertas,p.estado]){const td=document.createElement('td');td.textContent=v;tr.append(td);}const td=document.createElement('td'),a=document.createElement('a');a.className='act-btn';a.href='/Publicaciones/Detalle/'+p.idPublicacion;a.textContent='Abrir';td.append(a);tr.append(td);tbody.append(tr);}
    if(!(r.publicaciones||[]).length)tbody.innerHTML='<tr><td colspan="5">Aún no tenés publicaciones.</td></tr>';
    const feed=$('ecoUserFeed');feed.replaceChildren();for(const a of r.actividad||[]){const li=document.createElement('li'),link=document.createElement('a');link.href=a.url;link.textContent=a.titulo;const time=document.createElement('small');time.className='d-block text-secondary';time.textContent=a.fecha?new Date(a.fecha).toLocaleString('es-CR'):'';li.append(link,time);feed.append(li);}
    if(!(r.actividad||[]).length)feed.textContent='Sin actividad reciente.';
  }catch(e){$('ecoUserAlert').textContent='No se pudo cargar tu resumen: '+e.message;}
})();
