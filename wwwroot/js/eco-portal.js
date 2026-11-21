// Campanita: eventos reales, persistencia de lecturas en SQL Server.
(() => {
  const bell=document.getElementById('ecoBell'),panel=document.getElementById('ecoNotifications');
  if(!bell||!panel||!window.EcoApi)return;
  const counter=document.getElementById('ecoBellCount'), list=document.getElementById('ecoNotificationList');
  const esc=EcoApi.esc;
  let events=[];
  async function load(){
    try{
      events=await EcoApi.request('portal/notificaciones');
      const unread=events.filter(x=>!x.leida).length;
      counter.textContent=unread>99?'99+':String(unread);
      counter.classList.toggle('d-none',unread===0);
      list.replaceChildren();
      if(!events.length){list.textContent='Todavía no hay actividad para tu cuenta.';return;}
      for(const e of events){
        const row=document.createElement('div');row.className='py-2 border-bottom';
        const a=document.createElement('a');a.href=e.url||'#';a.className='text-decoration-none '+(e.leida?'text-secondary':'fw-bold');a.textContent=e.titulo;
        const time=document.createElement('small');time.className='d-block text-secondary';time.textContent=e.fecha?new Date(e.fecha).toLocaleString('es-CR'):'';
        a.addEventListener('click',async ev=>{
          if(e.leida)return;
          ev.preventDefault();try{await EcoApi.request('portal/notificaciones/leer','POST',{clave:e.clave});}catch(error){console.warn(error);}location.assign(a.href);
        });
        row.append(a,time);list.append(row);
      }
    }catch(e){list.textContent='No fue posible cargar las notificaciones: '+e.message;}
  }
  bell.addEventListener('click',()=>{
    const opening=panel.classList.contains('d-none');panel.classList.toggle('d-none',!opening);
    bell.setAttribute('aria-expanded',String(opening));if(opening)load();
  });
  document.getElementById('ecoReadAll')?.addEventListener('click',async()=>{
    try{await EcoApi.request('portal/notificaciones/leidas','POST');await load();}catch(e){list.textContent=e.message;}
  });
  document.addEventListener('click',e=>{if(!panel.contains(e.target)&&!bell.contains(e.target)){panel.classList.add('d-none');bell.setAttribute('aria-expanded','false');}});
  load();
})();
