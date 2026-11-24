// Diálogos reutilizables: confirmaciones, solicitudes de texto y avisos.
// Mantiene los estilos Bootstrap del sitio y no utiliza alert/confirm/prompt nativos.
(() => {
  let queue = Promise.resolve();
  function escapeText(x){return x==null?'':String(x);}
  function dialog(options) {
    const work = () => new Promise(resolve => {
      const {title='Confirmar acción',message='',confirmText='Confirmar',danger=false,
        cancelText='Cancelar',mode='confirm',placeholder='',minLength=0,maxLength=500,
        initialValue='',inputLabel='Motivo'}=options||{};
      const overlay=document.createElement('div');overlay.className='modal fade';overlay.tabIndex=-1;
      overlay.setAttribute('aria-labelledby','ecoDialogTitle');
      const shell=document.createElement('div');shell.className='modal-dialog modal-dialog-centered';
      const card=document.createElement('div');card.className='modal-content border-0 shadow-lg rounded-4';
      const header=document.createElement('div');header.className='modal-header border-0 pb-0';
      const heading=document.createElement('h2');heading.id='ecoDialogTitle';heading.className='modal-title fs-5 fw-bold text-dark';heading.textContent=title;
      const close=document.createElement('button');close.type='button';close.className='btn-close';close.setAttribute('aria-label','Cerrar');header.append(heading,close);
      const body=document.createElement('div');body.className='modal-body py-3 text-secondary';
      const description=document.createElement('p');description.className='mb-2';description.textContent=escapeText(message);body.append(description);
      let input=null,feedback=null;
      if(mode==='input'){
        const label=document.createElement('label');label.className='form-label fw-semibold';label.textContent=inputLabel;label.htmlFor='ecoDialogInput';
        input=document.createElement('textarea');input.id='ecoDialogInput';input.className='form-control';input.rows=3;
        input.placeholder=placeholder;input.maxLength=maxLength;input.value=initialValue;
        feedback=document.createElement('div');feedback.className='invalid-feedback';
        body.append(label,input,feedback);
      }
      const footer=document.createElement('div');footer.className='modal-footer border-0 pt-0';
      const cancel=document.createElement('button');cancel.type='button';cancel.className='btn btn-outline-secondary rounded-pill px-4';cancel.textContent=cancelText;
      const accept=document.createElement('button');accept.type='button';accept.className='btn '+(danger?'btn-danger':'btn-success')+' rounded-pill px-4';accept.textContent=confirmText;
      if(mode!=='notice')footer.append(cancel);footer.append(accept);
      card.append(header,body,footer);shell.append(card);overlay.append(shell);document.body.append(overlay);
      let answered=false;let modal=null;let fallback=false;
      const finish=result=>{
        if(answered)return;answered=true;
        if(modal)modal.hide();else{overlay.remove();resolve(result);}
        if(modal)overlay.addEventListener('hidden.bs.modal',()=>{modal.dispose();overlay.remove();resolve(result);},{once:true});
      };
      cancel.onclick=()=>finish(mode==='input'?null:false);
      close.onclick=()=>finish(mode==='input'?null:false);
      accept.onclick=()=>{
        if(mode==='input'){
          const v=input.value.trim();if(v.length<minLength){input.classList.add('is-invalid');feedback.textContent=`Ingresá al menos ${minLength} caracteres.`;input.focus();return;}
          finish(v);
        }else finish(true);
      };
      overlay.addEventListener('keydown',e=>{if(e.key==='Escape'){e.preventDefault();finish(mode==='input'?null:false);}else if(e.key==='Enter'&&mode==='confirm'){e.preventDefault();accept.click();}});
      if(window.bootstrap?.Modal){modal=new bootstrap.Modal(overlay,{backdrop:'static',keyboard:false});modal.show();}
      else{
        // Diálogo visual de respaldo si Bootstrap no cargó; nunca usa ventanas nativas.
        fallback=true;overlay.classList.add('show');overlay.style.display='block';
        overlay.style.background='rgba(0,0,0,.55)';overlay.style.zIndex='2100';
        overlay.addEventListener('click',e=>{if(e.target===overlay)finish(mode==='input'?null:false);});
      }
      if(input)setTimeout(()=>input.focus(),150);else setTimeout(()=>accept.focus(),150);
    });
    // Evita superposición de cuadros cuando se producen avisos sucesivos.
    const result=queue.then(work,work);queue=result.then(()=>undefined,()=>undefined);return result;
  }
  // Native validation bubbles vary by browser/OS; show consistent EcoCircular feedback.
  // The browser still prevents invalid form submission; server-side validation is unchanged.
  let invalidOpen=false;
  document.addEventListener('invalid',event=>{
    const field=event.target;
    if(!(field instanceof HTMLInputElement||field instanceof HTMLSelectElement||field instanceof HTMLTextAreaElement))return;
    event.preventDefault();field.classList.add('is-invalid');
    if(invalidOpen)return;invalidOpen=true;
    const label=field.closest('.col-md-2,.col-md-3,.col-md-4,.col-md-5,.col-md-6,.col-md-8,.col-12,.mb-3')?.querySelector('label')?.textContent?.trim()||field.getAttribute('aria-label')||'Campo';
    const validity=field.validity;
    let detail='Revisá el valor ingresado.';
    if(validity.valueMissing)detail='Completá este campo obligatorio.';
    else if(validity.rangeUnderflow)detail=`El valor debe ser igual o mayor a ${field.min}.`;
    else if(validity.rangeOverflow)detail=`El valor debe ser igual o menor a ${field.max}.`;
    else if(validity.stepMismatch)detail=`Ingresá un valor que respete el intervalo de ${field.step}.`;
    else if(validity.typeMismatch)detail='Ingresá un valor con formato válido.';
    else if(validity.tooLong)detail=`Máximo ${field.maxLength} caracteres.`;
    else if(validity.patternMismatch)detail='Revisá el formato solicitado.';
    setTimeout(()=>window.EcoNotice(`${label}: ${detail}`,{title:'Revisá el formulario'}).finally(()=>{invalidOpen=false;field.focus();}),0);
  },true);
  document.addEventListener('input',event=>{const f=event.target;if(f?.classList?.contains('is-invalid')&&f.validity?.valid)f.classList.remove('is-invalid');},true);
  document.addEventListener('change',event=>{const f=event.target;if(f?.classList?.contains('is-invalid')&&f.validity?.valid)f.classList.remove('is-invalid');},true);
  window.EcoConfirm=options=>dialog({...options,mode:'confirm'});
  window.EcoPrompt=options=>dialog({...options,mode:'input'});
  window.EcoNotice=(message,options={})=>dialog({...options,title:options.title||'Información',message,confirmText:options.confirmText||'Entendido',mode:'notice'});
})();
