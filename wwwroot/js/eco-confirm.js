// Diálogo accesible y reutilizable con Bootstrap 5. Se mantiene independiente del diseño de Juan Pablo.
window.EcoConfirm = async function({title='Confirmar acción',message='¿Querés continuar?',confirmText='Confirmar',danger=false}={}) {
  return new Promise(resolve=>{
    const overlay=document.createElement('div');overlay.className='modal fade';overlay.tabIndex=-1;
    overlay.setAttribute('aria-hidden','true');
    const dialog=document.createElement('div');dialog.className='modal-dialog modal-dialog-centered';
    const content=document.createElement('div');content.className='modal-content border-0 shadow-lg rounded-4';
    const header=document.createElement('div');header.className='modal-header border-0 pb-0';
    const h=document.createElement('h2');h.className='modal-title fs-5 fw-bold';h.textContent=title;
    const close=document.createElement('button');close.type='button';close.className='btn-close';close.setAttribute('aria-label','Cerrar');close.setAttribute('data-bs-dismiss','modal');header.append(h,close);
    const body=document.createElement('div');body.className='modal-body text-secondary py-4';body.textContent=message;
    const footer=document.createElement('div');footer.className='modal-footer border-0 pt-0';
    const cancel=document.createElement('button');cancel.type='button';cancel.className='btn btn-outline-secondary rounded-pill px-4';cancel.textContent='Cancelar';cancel.setAttribute('data-bs-dismiss','modal');
    const accept=document.createElement('button');accept.type='button';accept.className='btn '+(danger?'btn-danger':'btn-success')+' rounded-pill px-4';accept.textContent=confirmText;
    footer.append(cancel,accept);content.append(header,body,footer);dialog.append(content);overlay.append(dialog);document.body.append(overlay);
    if(!window.bootstrap?.Modal){overlay.remove();resolve(window.confirm(message));return;}
    let result=false;const instance=new bootstrap.Modal(overlay);
    accept.addEventListener('click',()=>{result=true;accept.disabled=true;instance.hide();});
    overlay.addEventListener('hidden.bs.modal',()=>{instance.dispose();overlay.remove();resolve(result);},{once:true});
    instance.show();
  });
};
