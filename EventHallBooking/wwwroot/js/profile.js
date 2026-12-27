(()=>{
 const id=document.body.dataset.customer;
 if(!id)return;
 const key='venuora:'+id+':', grid=document.querySelector('#saved-grid'), buttons=[...document.querySelectorAll('[data-save]')];
 function draw(){
  let count=0;
  buttons.forEach(b=>{
   const saved=localStorage.getItem(key+b.dataset.save)==='1';
   b.setAttribute('aria-pressed',String(saved)); b.textContent=saved?'♥':'♡';
   if(grid)b.closest('article').hidden=!saved;
   if(saved)count++;
  });
  if(grid){grid.hidden=false;document.querySelector('#no-saved').hidden=count>0;}
 }
 function warn(){alert('Cannot save on this device. Check browser storage and photo size.');}
 buttons.forEach(b=>b.onclick=()=>{try{
  const k=key+b.dataset.save;
  if(localStorage.getItem(k))localStorage.removeItem(k);else localStorage.setItem(k,'1');
  draw();
 }catch{warn();}});
 try{draw();}catch{warn();}
 const photo=document.querySelector('#avatar');if(!photo)return;
 const remove=document.querySelector('#remove-photo');
 function display(){const v=localStorage.getItem(key+'avatar');photo.hidden=remove.hidden=!v;if(v)photo.src=v;}
 remove.onclick=()=>{localStorage.removeItem(key+'avatar');display();};
 document.querySelector('#portrait-file').onchange=async e=>{
  const f=e.target.files[0];if(!f)return;
  if(!['image/jpeg','image/png'].includes(f.type)||f.size>3145728)return alert('Choose a JPEG or PNG under 3 MB.');
  try{
   const img=await createImageBitmap(f), c=document.createElement('canvas'),s=Math.min(img.width,img.height);
   c.width=c.height=192;c.getContext('2d').drawImage(img,(img.width-s)/2,(img.height-s)/2,s,s,0,0,192,192);
   localStorage.setItem(key+'avatar',c.toDataURL('image/jpeg',.85));display();
  }catch{warn();}
 };
 try{display();}catch{warn();}
})();
