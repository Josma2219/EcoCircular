document.addEventListener('DOMContentLoaded',()=>{
const notice=document.getElementById('notice');
const show=()=>{if(notice && window.bootstrap)new bootstrap.Toast(notice,{delay:3500}).show();};
document.querySelectorAll('[data-prototype-click]').forEach(x=>x.addEventListener('click',e=>{e.preventDefault();show();}));
document.querySelectorAll('[data-prototype-form]').forEach(x=>x.addEventListener('submit',e=>{e.preventDefault();show();}));
});