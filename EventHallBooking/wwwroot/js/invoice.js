// Render the authorized invoice locally. JPEG pages preserve browser fonts.
document.querySelector('#download').onclick=()=>{
 try{
 const bill=document.querySelector('#invoice'), canvas=document.createElement('canvas');
 canvas.width=1190;canvas.height=1684;
 const c=canvas.getContext('2d'),pages=[];
 let y;
 function page(){
  c.fillStyle='white';c.fillRect(0,0,1190,1684);
  c.fillStyle='#102138';c.fillRect(0,0,1190,175);
  c.fillStyle='#e4bf76';c.font='bold 32px Georgia';c.fillText('V E N U O R A',78,102);
  c.textAlign='right';c.font='32px Georgia';c.fillStyle='white';
  c.fillText(bill.querySelector('h1').textContent,1112,102);
  c.textAlign='left';y=245;
 }
 function finish(){
  c.fillStyle='#556070';c.font='22px sans-serif';c.fillText('Venuora    /    Page '+(pages.length+1),78,1620);
  pages.push(atob(canvas.toDataURL('image/jpeg',.94).split(',')[1]));
 }
 page();
 for(const row of bill.querySelectorAll('p,tr')){
  const bold=!!row.querySelector('th'), font=(bold?'bold ':'')+'27px sans-serif';
  c.font=font;
  const lines=[''];
  for(const ch of (row.cells?row.cells[0]:row).textContent.trim()){
   if(c.measureText(lines.at(-1)+ch).width>(row.cells?700:1020))lines.push('');
   lines[lines.length-1]+=ch;
  }
  const height=lines.length*38+32;
  if(y+height>1550){finish();page();c.font=font;}
  if(bold){c.fillStyle='#f5eddf';c.fillRect(64,y-42,1062,height);}
  c.fillStyle='#142539';
  lines.forEach((s,i)=>c.fillText(s,78,y+i*38));
  if(row.cells){c.textAlign='right';c.fillText(row.cells[1].textContent,1112,y,300);c.textAlign='left';}
  y+=height;c.fillStyle='#dfd9cf';c.fillRect(64,y-42,1062,1);
 }
 finish();
 const objects=['','<< /Type /Catalog /Pages 2 0 R >>',''];
 const kids=[];
 for(const jpg of pages){
  const n=objects.length,cmd='q 595 0 0 842 0 0 cm /Img Do Q';
  kids.push(n+' 0 R');
  objects.push('<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /XObject << /Img '+(n+1)+' 0 R >> >> /Contents '+(n+2)+' 0 R >>',
    '<< /Type /XObject /Subtype /Image /Width 1190 /Height 1684 /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length '+jpg.length+' >>\nstream\n'+jpg+'\nendstream',
    '<< /Length '+cmd.length+' >>\nstream\n'+cmd+'\nendstream');
 }
 objects[2]='<< /Type /Pages /Count '+kids.length+' /Kids ['+kids.join(' ')+'] >>';
 let pdf='%PDF-1.4\n',xref='xref\n0 '+objects.length+'\n0000000000 65535 f \n';
 for(let i=1;i<objects.length;i++){
  xref+=String(pdf.length).padStart(10,'0')+' 00000 n \n';
  pdf+=i+' 0 obj\n'+objects[i]+'\nendobj\n';
 }
 pdf+=xref+'trailer\n<< /Size '+objects.length+' /Root 1 0 R >>\nstartxref\n'+pdf.length+'\n%%EOF';
 const a=document.createElement('a');
 a.href=URL.createObjectURL(new Blob([Uint8Array.from(pdf,ch=>ch.charCodeAt(0))],{type:'application/pdf'}));
 a.download='Venuora-VN-'+bill.dataset.number+'.pdf';a.click();setTimeout(()=>URL.revokeObjectURL(a.href),30000);
 }catch{window.print();}
};
