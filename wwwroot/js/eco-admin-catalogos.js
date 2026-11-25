// Administración: interfaces reales, sin valores estáticos ni botones de prototipo.
(async()=>{
 const root=document.querySelector('[data-eco-admin]');if(!root||!window.EcoApi)return;
 const mode=root.dataset.ecoAdmin,notice=document.getElementById('ecoAdminNotice');
 const list=document.getElementById('ecoAdminData'),editor=document.getElementById('ecoAdminEdit');
 const el=(tag,cls,text)=>{const x=document.createElement(tag);if(cls)x.className=cls;if(text!==undefined)x.textContent=text==null?'':String(text);return x;};
 const api=EcoApi.request,esc=EcoApi.esc;
 const msg=(text,success=false)=>{notice.textContent=text;notice.className='alert '+(success?'alert-success':'alert-danger');};
 const data={usuarios:{url:'administracion/usuarios',cols:[['idUsuario','ID'],['nombre','Nombre'],['apellidos','Apellidos'],['correo','Correo'],['rol','Rol'],['activo','Activo']]},
 categorias:{url:'catalogos/categorias/todas',cols:[['idCategoria','ID'],['nombre','Categoría'],['descripcion','Descripción'],['activa','Activa']]},
 materiales:{url:'catalogos/materiales/todos',cols:[['idMaterial','ID'],['nombre','Material'],['categoria','Categoría'],['descripcion','Descripción'],['activo','Activo']]},
 unidades:{url:'catalogos/unidades',cols:[['idUnidad','ID'],['nombre','Unidad'],['simbolo','Símbolo'],['esMasa','Es masa']]},
 publicaciones:{url:'administracion/supervision/publicaciones',cols:[['idPublicacion','ID'],['titulo','Publicación'],['material','Material'],['provincia','Provincia'],['estado','Estado']]}};
 let records=[],roles=[],cats=[];
 // Cada tipo de catálogo tiene su propia llave primaria. Materiales incluye
 // idCategoria como clave foránea: nunca usarla como identificador del material.
 const recordId=(kind,item)=>{
   const field={categorias:'idCategoria',materiales:'idMaterial',unidades:'idUnidad'}[kind];
   const id=field==null?null:Number(item?.[field]);
   if(!Number.isInteger(id)||id<=0)throw Error('No se pudo identificar el registro seleccionado.');
   return id;
 };
 const btn=(title,fn,css='btn-outline-success')=>{const b=el('button','btn btn-sm '+css,title);b.type='button';b.onclick=()=>Promise.resolve(fn()).catch(e=>msg(e.message));return b;};
 function makeField(label,name,value='',type='text'){
   const wrap=el('div','col-md-6 mb-3');const l=el('label','form-label',label),f=el('input','form-control');f.name=name;f.value=value??'';f.type=type;f.required=true;wrap.append(l,f);return wrap;
 }
 function makeSelect(label,name,choices,value){const wrap=el('div','col-md-6 mb-3'),l=el('label','form-label',label),select=el('select','form-select');select.name=name;select.required=true;
  for(const x of choices){const o=new Option(x.label,x.value);select.add(o);}if(value!==undefined)select.value=String(value);wrap.append(l,select);return wrap;}
 function checkbox(label,name,checked){const wrap=el('label','form-check mb-3'),input=el('input','form-check-input me-2');input.type='checkbox';input.name=name;input.checked=Boolean(checked);wrap.append(input,document.createTextNode(label));return wrap;}
 function openForm(item=null){
   editor.replaceChildren();const card=el('div','card border-0 shadow-sm p-4'),h=el('h2','h5 mb-3',item?'Editar registro':'Agregar registro'),form=el('form','row');card.append(h,form);
   if(mode==='categorias'){
      form.append(makeField('Nombre','nombre',item?.nombre),makeField('Descripción','descripcion',item?.descripcion));
   }else if(mode==='materiales'){
      form.append(makeField('Nombre','nombre',item?.nombre),makeField('Descripción','descripcion',item?.descripcion),makeSelect('Categoría','idCategoria',cats.map(x=>({label:x.nombre,value:x.idCategoria})),item?.idCategoria));
      form.append(checkbox('Material reciclable','reciclable',item?.reciclable??true));
   }else if(mode==='unidades'){
      form.append(makeField('Nombre','nombre',item?.nombre),makeField('Símbolo','simbolo',item?.simbolo));form.append(checkbox('Unidad de masa','esMasa',item?.esMasa));
   }
   const footer=el('div','col-12 d-flex gap-2');const save=el('button','btn btn-success','Guardar'),cancel=btn('Cancelar',()=>editor.replaceChildren());save.type='submit';footer.append(save,cancel);form.append(footer);
   form.onsubmit=async e=>{e.preventDefault();const fd=new FormData(form);const payload=Object.fromEntries(fd.entries());
     if(mode==='materiales'){payload.idCategoria=+payload.idCategoria;payload.reciclable=form.elements.reciclable.checked;}
     if(mode==='unidades')payload.esMasa=form.elements.esMasa.checked;
     try{const id=item?recordId(mode,item):null;
       await api('catalogos/'+mode+(item?'/'+id:''),item?'PUT':'POST',payload);msg('Registro guardado correctamente.',true);editor.replaceChildren();await load();
     }catch(error){msg(error.message);}
   };
   editor.append(card);form.querySelector('input')?.focus();
 }
 async function editUser(id){
   const users=await api('administracion/usuarios'),u=users.find(x=>x.idUsuario===id);if(!u)throw Error('No se encontró el usuario.');
   roles=await api('administracion/usuarios/roles');editor.replaceChildren();const form=el('form','row');
   form.append(makeField('Nombre','nombre',u.nombre),makeField('Apellidos','apellidos',u.apellidos),makeField('Correo','correo',u.correo,'email'),makeSelect('Rol','idRol',roles.map(x=>({label:x.nombre,value:x.idRol})),roles.find(x=>x.nombre===u.rol)?.idRol),checkbox('Cuenta activa','activo',u.activo));
   const save=el('button','btn btn-success','Guardar cambios');form.append(save);editor.append(form);
   form.onsubmit=async e=>{e.preventDefault();const fd=Object.fromEntries(new FormData(form));const payload={nombre:fd.nombre,apellidos:fd.apellidos,correo:fd.correo,idRol:+fd.idRol,activo:form.elements.activo.checked};try{await api('administracion/usuarios/'+id,'PUT',payload);msg('Usuario actualizado.',true);if(mode==='editar-usuario')location.assign('/Administracion/Usuarios');else await load();}catch(error){msg(error.message);}};
 }
 function render(){
   if(!list)return;list.replaceChildren();let q=(document.getElementById('ecoAdminFilter')?.value||'').toLocaleLowerCase('es');const subset=records.filter(x=>Object.values(x).some(v=>String(v??'').toLocaleLowerCase('es').includes(q)));
   const table=el('table','table table-hover align-middle'),thead=el('thead'),h=el('tr');for(const [,label] of data[mode].cols)h.append(el('th','',label));h.append(el('th','','Acción'));thead.append(h);table.append(thead);
   const tbody=el('tbody');for(const item of subset){const row=el('tr');for(const [key] of data[mode].cols){const v=item[key];row.append(el('td','',typeof v==='boolean'?(v?'Sí':'No'):v));}
     const td=el('td');
     if(mode==='usuarios')td.append(btn('Editar',()=>location.assign('/Administracion/EditarUsuario/'+item.idUsuario)));
     else if(mode==='publicaciones'){
       td.append(btn('Ver',()=>location.assign('/Publicaciones/Detalle/'+item.idPublicacion)));
       if(item.estado==='Disponible')td.append(btn('Retirar',async()=>{
         const motivo=await EcoPrompt({title:'Retirar publicación',message:'Ingresá el motivo de la moderación. Esta acción se registrará en auditoría.',inputLabel:'Motivo de retiro',placeholder:'Describí por qué se retira...',minLength:8,confirmText:'Retirar publicación',danger:true});
         if(motivo===null)return;if(motivo.trim().length<8){msg('Ingresá un motivo de al menos 8 caracteres.');return;}
         await api('administracion/supervision/publicaciones/'+item.idPublicacion+'/retirar','PATCH',{motivo:motivo.trim()});msg('Publicación retirada y auditada.',true);await load();
       },'btn-outline-danger'));
     }
     else{
       td.append(btn('Editar',()=>openForm(item)));
       if(mode!=='unidades'){
         const active=mode==='categorias'?item.activa:item.activo;
         td.append(btn(active?'Desactivar':'Activar',async()=>{
           const id=recordId(mode,item);
           const nuevoEstado=!active;
           const accion=nuevoEstado?'activar':'desactivar';
           if(!await EcoConfirm({title:'Cambiar estado',message:`¿Querés ${accion} «${item.nombre}»?`,confirmText:nuevoEstado?'Activar':'Desactivar',danger:!nuevoEstado}))return;
           await api(`catalogos/${mode}/${id}/estado`,'PATCH',{activo:nuevoEstado});
           // No anunciar éxito hasta comprobar el estado actualizado del registro correcto.
           if(!await load())return;
           const actualizado=records.find(x=>Number(recordId(mode,x))===id);
           const estadoActual=mode==='categorias'?actualizado?.activa:actualizado?.activo;
           if(estadoActual!==nuevoEstado){msg('No se pudo verificar el cambio de estado. Actualizá la lista y revisá el registro.');return;}
           msg(`«${item.nombre}» ${nuevoEstado?'activado':'desactivado'} correctamente.`,true);
         },'btn-outline-secondary'));
       }
     }
     row.append(td);tbody.append(row);
   }
   table.append(tbody);list.append(table);if(!subset.length)list.append(el('p','text-muted','No hay registros que coincidan.'));
 }
 async function load(){try{if(mode==='editar-usuario'){await editUser(+root.dataset.id);return;}
   const x=await api(data[mode].url);records=x;
   if(mode==='materiales')cats=await api('catalogos/categorias/todas');
   render();
   if(['categorias','materiales','unidades'].includes(mode)&&!document.getElementById('ecoAdminNew')){
      const b=btn('Agregar nuevo',()=>openForm(), 'btn-success');b.id='ecoAdminNew';const host=document.getElementById('ecoAdminFilter')?.parentElement;host?.append(b);
   }
   return true;
 }catch(e){msg('No fue posible cargar los datos: '+e.message);return false;}}
 document.getElementById('ecoAdminFilter')?.addEventListener('input',render);
 document.getElementById('ecoAdminReload')?.addEventListener('click',load);
 await load();
})();
