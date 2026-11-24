// Selección validada en el servidor para cuentas asociadas a varias cooperativas.
(async()=>{
  const select=document.getElementById('ecoCoopSelect');if(!select||!window.EcoApi)return;
  try{
    const [items,active]=await Promise.all([EcoApi.request('organizaciones/mis-cooperativas'),EcoApi.request('organizaciones/mi-cooperativa')]);
    select.replaceChildren();
    for(const x of items)select.add(new Option(x.nombre,x.idCooperativa));
    if(!items.length){select.add(new Option('Sin organización activa',''));select.disabled=true;return;}
    select.value=active.idCooperativa;select.classList.toggle('d-none',items.length<2);
    select.addEventListener('change',async()=>{
      select.disabled=true;
      try{await EcoApi.request('organizaciones/seleccionar-cooperativa','POST',{idCooperativa:+select.value});location.reload();}
      catch(e){select.disabled=false;await EcoNotice(e.message,{title:'No fue posible cambiar de cooperativa'});}
    });
  }catch(e){select.replaceChildren(new Option('Error al cargar organizaciones',''));select.disabled=true;console.warn(e);}
})();
