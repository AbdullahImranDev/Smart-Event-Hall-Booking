document.addEventListener('DOMContentLoaded',()=>{
    const menu=document.querySelector('.mobile-toggle'), nav=document.querySelector('.navlinks');
    menu?.addEventListener('click',()=>{const open=nav.classList.toggle('open');menu.setAttribute('aria-expanded',String(open));});
    document.querySelectorAll('[data-confirm]').forEach(form=>form.addEventListener('submit',e=>{if(!confirm(form.dataset.confirm)) e.preventDefault();}));
    const form=document.getElementById('booking-form');
    if(!form)return;
    const money=new Intl.NumberFormat('en-PK',{maximumFractionDigits:2});
    const show=(id,n)=>{document.getElementById(id).textContent='Rs. '+money.format(n);};
    const calculate=()=>{
        const rent=Number(form.dataset.rent)||0;
        const guests=Number(document.getElementById('guests').value)||0;
        const price=Number(document.getElementById('menu').selectedOptions[0]?.dataset.price)||0;
        const extras=[...form.querySelectorAll('.extra-quantity')].reduce((sum,input)=>sum+(Number(input.value)||0)*(Number(input.dataset.price)||0),0);
        const total=rent+guests*price+extras, advance=Math.round(total*.30);
        show('rent-cost',rent);show('menu-cost',guests*price);show('extras-cost',extras);show('total-cost',total);show('advance-cost',advance);show('balance-cost',total-advance);
    };
    form.addEventListener('input',calculate);form.addEventListener('change',calculate);calculate();
});

(() => {
 const reduce = matchMedia('(prefers-reduced-motion: reduce)');
 const stage = document.querySelector('.showcase');
 if(stage){
   const cards = [...stage.querySelectorAll('.arch')], n=cards.length;
   const label = stage.querySelector('.position-label');
   let current=0, start=null;
   function show(step){
     current=(current+step+n)%n;
     cards.forEach((card,i)=>{
       const d=(i-current+n)%n;
       card.dataset.side=d===0?'front':d===1?'right':d===n-1?'left':'back';
       card.tabIndex=d===0?0:-1;
       card.setAttribute('aria-hidden',String(d!==0));
     });
     if(label) label.textContent=(current+1)+' / '+n;
   }
   show(0);
   stage.querySelectorAll('button').forEach((b,i)=>b.addEventListener('click',()=>show(i?1:-1)));
   stage.addEventListener('touchstart',e=>{start=e.touches[0].clientX},{passive:true});
   stage.addEventListener('touchend',e=>{
      if(start===null)return;
      const delta=e.changedTouches[0].clientX-start;start=null;
      if(Math.abs(delta)>45)show(delta<0?1:-1);
   },{passive:true});
   if(n>1)setInterval(()=>{
     if(!document.hidden&&!reduce.matches&&!stage.matches(':hover,:focus-within')&&stage.getBoundingClientRect().bottom>0)show(1);
   },5500);
 }
 document.querySelectorAll('.showcase,.venue-card').forEach(el=>{
   el.addEventListener('pointermove',e=>{
     if(reduce.matches||e.pointerType!=='mouse')return;
     const box=el.getBoundingClientRect(), x=(e.clientX-box.left)/box.width-.5,y=(e.clientY-box.top)/box.height-.5;
     if(el===stage){el.style.setProperty('--turn',x*14+'deg');el.style.setProperty('--pitch',-y*9+'deg');}
     else{el.style.setProperty('--rx',-y*10+'deg');el.style.setProperty('--ry',x*12+'deg');el.classList.add('tilting');}
   });
   el.addEventListener('pointerleave',()=>{el.classList.remove('tilting');el.style.removeProperty('--turn');el.style.removeProperty('--pitch')});
 });
 if(!reduce.matches && 'IntersectionObserver' in window){
   const observer=new IntersectionObserver(entries=>entries.forEach(entry=>{
     if(!entry.isIntersecting)return;
     entry.target.animate([{opacity:0,transform:'perspective(900px) translateY(30px) rotateX(-8deg)'},{opacity:1,transform:'none'}],{duration:650,easing:'ease-out'});
     observer.unobserve(entry.target);
   }));
   document.querySelectorAll('.venue-card,.steps article,.auth-form,.stat,.panel').forEach(el=>observer.observe(el));
 }
})();

// Every password has its own control. Keep the original input and autocomplete settings.
document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('input[type="password"]').forEach((input, index) => {
        const label = input.closest('label');
        if (!label) return;
        const name = label.textContent.trim();
        const group = document.createElement('div');
        group.className = 'password-group';
        label.before(group);
        const field = document.createElement('div');
        field.className = 'password-field';
        group.append(label, field);
        if (!input.id) input.id = 'venue-password-' + index;
        label.htmlFor = input.id;
        const button = document.createElement('button');
        button.type = 'button';
        button.setAttribute('aria-controls', input.id);
        field.append(input, button);

        function reveal(visible) {
            input.type = visible ? 'text' : 'password';
            button.textContent = visible ? 'Hide' : 'Show';
            button.setAttribute('aria-label', button.textContent + ' ' + name.toLowerCase());
        }
        reveal(false);
        button.addEventListener('click', () => reveal(input.type === 'password'));
        input.form?.addEventListener('submit', () => reveal(false));
        input.form?.addEventListener('reset', () => reveal(false));
        window.addEventListener('pagehide', () => reveal(false));
    });
});
