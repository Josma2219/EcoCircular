(async()=>{
 const q=(new URLSearchParams(location.search).get('q')||'').trim();const root=document.getElementById('ecoGlobalResults');
 const err=document.getElementById('ecoGlobalError');const form=document.getElementById('ecoGlobalForm');
 if(form)form.querySelector('input').value=q;
 if(!q){root.textContent='Escribí un término para buscar.';return;}
 if(q.length>120){root.textContent='La búsqueda es demasiado larga.';return;}
 const normalize=s=>String(s||'').normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLocaleLowerCase('es');
 const match=(...fields)=>fields.some(x=>normalize(x).includes(normalize(q)));
 const section=(name,entries,urlOf,labelOf,extra)=>{
   const block=document.createElement('section');block.className='card border-0 shadow-sm p-4 mb-3';
   const h=document.createElement('h2');h.className='h4';h.textContent=name+' ('+entries.length+')';block.append(h);
   if(!entries.length){const p=document.createElement('p');p.textContent='No se encontraron coincidencias.';block.append(p);}
   for(const x of entries){const a=document.createElement('a');a.href=urlOf(x);a.textContent=labelOf(x);a.className='d-block py-2 border-bottom';block.append(a);}
   if(extra)block.append(extra);
   root.append(block);
 };
 try{
   const [publications,centers,coops,materials]=await Promise.all([
     EcoApi.request('intercambios/publicaciones?pagina=1&tamano=50&buscar='+encodeURIComponent(q)),
     EcoApi.request('organizaciones/centros'),EcoApi.request('organizaciones/cooperativas'),EcoApi.request('catalogos/materiales')]);
   root.replaceChildren();
   const pubSection=()=>{
     const wrapper=document.createElement('div');const count=Number(publications.total||0);
     const list=publications.elementos||[];
     const all=document.createElement('div');
     for(const p of list){const a=document.createElement('a');a.className='d-block py-2 border-bottom';a.href='/Publicaciones/Detalle/'+p.idPublicacion;a.textContent=`${p.titulo} — ${p.material||''} (${p.canton||''})`;all.append(a);}
     wrapper.append(all);
     let page=1;
     if(count>list.length){const b=document.createElement('button');b.type='button';b.className='btn btn-outline-success mt-3';b.textContent='Mostrar más publicaciones';
       b.addEventListener('click',async()=>{b.disabled=true;try{const next=await EcoApi.request('intercambios/publicaciones?pagina='+(page+1)+'&tamano=50&buscar='+encodeURIComponent(q));
         for(const p of next.elementos||[]){const a=document.createElement('a');a.className='d-block py-2 border-bottom';a.href='/Publicaciones/Detalle/'+p.idPublicacion;a.textContent=`${p.titulo} — ${p.material||''} (${p.canton||''})`;all.append(a);}page++;
         if(all.childElementCount>=count || !(next.elementos||[]).length)b.remove();else b.disabled=false;
       }catch(e){err.textContent=e.message;err.classList.remove('d-none');b.disabled=false;}});wrapper.append(b);}
     const heading=document.createElement('h2');heading.className='h4';heading.textContent=`Publicaciones (${count})`;
     const block=document.createElement('section');block.className='card border-0 shadow-sm p-4 mb-3';block.append(heading,wrapper);root.append(block);
   };pubSection();
   section('Centros de acopio',centers.filter(x=>match(x.nombre,x.provincia,x.canton,x.distrito,x.direccion)),x=>'/CentrosAcopio/Detalle/'+x.idCentro,x=>`${x.nombre} — ${x.canton}, ${x.provincia}`);
   section('Cooperativas',coops.filter(x=>match(x.nombre,x.provincia,x.canton,x.descripcion)),x=>'/Cooperativas/Detalle/'+x.idCooperativa,x=>`${x.nombre} — ${x.provincia}`);
   section('Materiales',materials.filter(x=>match(x.nombre,x.descripcion,x.categoria)),x=>'/Publicaciones?buscar='+encodeURIComponent(x.nombre),x=>`${x.nombre} (${x.categoria})`);
 }catch(e){root.textContent='';err.textContent='No fue posible completar la búsqueda: '+e.message;err.classList.remove('d-none');}
})();
