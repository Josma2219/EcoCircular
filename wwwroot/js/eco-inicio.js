// Inicio público: todos los números y fichas provienen de endpoints reales.
(async()=>{
  if(!window.EcoApi)return;
  const $=id=>document.getElementById(id),fmt=n=>Number(n||0).toLocaleString('es-CR',{maximumFractionDigits:1});
  const safe=s=>EcoApi.esc(s);
  try{
    const [materials,centers,coops,publications,impact]=await Promise.all([
      EcoApi.request('catalogos/materiales'),EcoApi.request('organizaciones/centros'),EcoApi.request('organizaciones/cooperativas'),
      EcoApi.request('intercambios/publicaciones?pagina=1&tamano=4'),EcoApi.request('impacto/resumen?desde='+new Date().getFullYear()+'-01-01')]);
    const select=$('ecoFinderMaterial');
    (materials||[]).filter(x=>x.activo).forEach(m=>select.add(new Option(m.nombre,m.idMaterial)));
    if(centers.length){
      const c=centers[0];$('ecoFeaturedCenter').textContent=c.nombre;
      $('ecoFeaturedLocation').textContent=[c.distrito,c.canton,c.provincia].filter(Boolean).join(', ');
      $('ecoFeaturedLink').href='/CentrosAcopio/Detalle/'+c.idCentro;
    }else{$('ecoFeaturedCenter').textContent='No hay centros registrados';}
    $('ecoStatKg').textContent=fmt(impact?.general?.totalKg)+' kg';
    $('ecoStatCenters').textContent=fmt(centers.length);
    $('ecoStatCoops').textContent=fmt(coops.length);
    const box=$('ecoFeaturedPubs');box.replaceChildren();
    const pubs=publications?.elementos||[];
    if(!pubs.length){box.textContent='No hay publicaciones disponibles en este momento.';return;}
    for(const p of pubs){
      const col=document.createElement('div');col.className='col-sm-6 col-lg-3';
      const a=document.createElement('a');a.className='pub';a.href='/Publicaciones/Detalle/'+p.idPublicacion;
      const ph=document.createElement('div');ph.className='ph';
      if(p.imagenPrincipal&&p.imagenPrincipal.startsWith('/'))ph.style.backgroundImage=`url("${p.imagenPrincipal.replace(/["\\]/g,'')}")`;
      const tag=document.createElement('span');tag.className='tag tag-don';tag.textContent=p.tipoOperacion||'Material';ph.append(tag);
      const body=document.createElement('div');body.className='body';
      const title=document.createElement('h4');title.textContent=p.titulo;
      const meta=document.createElement('div');meta.className='meta';meta.textContent=`${p.cantidad} ${p.unidad} · ${p.canton}, ${p.provincia}`;
      body.append(title,meta);a.append(ph,body);col.append(a);box.append(col);
    }
  }catch(err){
    if($('ecoFeaturedPubs'))$('ecoFeaturedPubs').textContent='No fue posible consultar publicaciones: '+err.message;
    if($('ecoFeaturedCenter'))$('ecoFeaturedCenter').textContent='No se pudieron cargar los centros';
    console.error('Inicio EcoCircular',err);
  }
})();
