(() => {
 const root=document.querySelector('[data-eco-detail]');if(!root||!window.EcoApi)return;
 const id=Number(root.dataset.id), type=root.dataset.ecoDetail;
 const area=root.querySelector('[data-fields]'),message=root.querySelector('[data-error]');
 if(!Number.isInteger(id)||id<=0){message.textContent='Identificador inválido.';message.classList.remove('d-none');return;}
 const fields=type==='oferta'?[['publicacion','Publicación'],['ofertante','Ofertante'],['cantidadSolicitada','Cantidad solicitada'],['mensaje','Mensaje'],['estado','Estado'],['fechaOferta','Fecha de oferta'],['fechaPropuestaEntrega','Entrega propuesta']]:[['publicacion','Publicación'],['estado','Estado'],['fechaAcuerdo','Acuerdo'],['fechaEntrega','Entrega'],['cantidadEntregada','Cantidad entregada']];
 const line=(a,b)=>{const row=document.createElement('div');row.className='row border-bottom py-2';const title=document.createElement('strong');title.className='col-sm-4';title.textContent=b;const value=document.createElement('span');value.className='col-sm-8';value.textContent=a??'Sin registrar';row.append(title,value);return row;};
 const path=type==='oferta'?`intercambios/ofertas/${id}`:`intercambios/acuerdos/${id}`;
 EcoApi.request(path).then(x=>{area.replaceChildren();for(const [key,label] of fields)area.append(line(x[key],label));if(x.idPublicacion){const link=document.createElement('a');link.href=`/Publicaciones/Detalle/${x.idPublicacion}`;link.className='btn btn-outline-success mt-3';link.textContent='Ver publicación';area.append(link);}}).catch(e=>{area.textContent='';message.textContent=e.message||'No se pudo consultar el registro.';message.classList.remove('d-none');});
})();
