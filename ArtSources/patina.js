const [iron,patina]=['default_steel_block.png','plate.png'].map(src=>{let i=new Image;i.src=src;return i});
function wash(x,y,w,h,colors){
 let g=c.createLinearGradient(0,y,0,y+h);colors.forEach((v,i)=>g.addColorStop(i/(colors.length-1),v));box(x,y,w,h,g)
}
function brassPlate(x,y,w,h,r){
 c.save();path(x,y,w,h,r);c.clip();
 c.drawImage(patina,55,60,400,386,x,y,w,h);
 wash(x,y,w,h,['#ffdf8bca','#eeae5380','#8846243a','#48231299']);
 c.restore();c.lineWidth=1;c.strokeStyle='#39231a';c.stroke()
}
function fastener(x,y,r){
 dot(x,y+.7,r+.7,'#301d16');dot(x,y,r,'#ffdd8f');dot(x+.25,y+.65,r-.35,'#bd874e');
 c.beginPath();c.moveTo(x-r*.58,y+r*.5);c.lineTo(x+r*.58,y-r*.5);c.lineWidth=.85;c.strokeStyle='#4a2c1c';c.stroke()
}
function emblem(x,y,r){
 dot(x,y+1,r+2.5,'#10232b');dot(x,y,r+1,'#253d40');
 c.beginPath();c.arc(x,y,r*.75,-.1,5.33);c.strokeStyle='#dfac64';c.lineWidth=r*.26;c.lineCap='round';c.stroke();
 for(const a of [-.1,5.33])dot(x+r*.75*Math.cos(a),y+r*.75*Math.sin(a),r*.15,'#9ae5ca')
}
function painted(l,a,W,H,tall,moving,col,i){
 c.save();c.translate(l,a);c.imageSmoothingEnabled=true;c.imageSmoothingQuality='high';
 let R=Math.min(12,H*.32,W*.21);
 c.shadowColor='#030e19dc';c.shadowBlur=7;c.shadowOffsetY=4;
 panel(0,0,W,H,R,'#131f29');c.shadowColor='transparent';
 path(1,1,W-2,H-2,R);c.clip();
 const size=tall?Math.max(83,W*.93):100;
 for(let y=0;y<H;y+=size)for(let x=0;x<W;x+=size)c.drawImage(iron,x,y,size+.2,size+.2);
 box(0,0,W,H,'#1038426b');
 if(tall){
 box(0,0,W,H,band(0,0,W,H,['#091e2ee6','#467a813a','#18485266','#0a1523db']));
 let m=Math.min(10,W*.12),wide=W>90;
 for(let x of [m*.7,W-m*1.7]){
 panel(x,0,m,H,2,band(x,0,m,H,['#162e37','#bf9a64','#ecbf74','#684b31','#102735']))}
 const segments=wide?3:Math.max(1,Math.round(H/160)),sy=wide?206.4:H/segments;
 for(let j=0;j<segments;j++){
 let y=j*sy;
 if(wide){
 c.save();path(24,y+17,W-48,sy-27,20);c.clip();c.drawImage(patina,24,y+17,W-48,sy-27);
 box(24,y+17,W-48,sy-27,'#07303d92');c.restore();c.lineWidth=2;c.strokeStyle='#284048';c.stroke();
 for(let k=-1;k<=1;k++){let x=W/2+k*15;panel(x-4,y+32,8,sy-57,4,'#dfb77750');panel(x-4,y+30,8,sy-57,4,'#0d232ccd')}
 }
 brassPlate(0,y+1,W,Math.min(13,sy*.16),4);
 for(let x of [m+2,W-m-2])fastener(x,y+7,2.6)
 }
 if(W>42)emblem(W/2,sy*.52,Math.min(19,W*.22))
 }else{
 let big=H>30;
 wash(0,0,W,H,['#64979b99','#33596126','#101f2bc4']);
 if(big){
 let n=Math.ceil(W/155),w=W/n;
 for(let j=0;j<n;j++){
 let x=j*w;
 panel(x+6,12,w-12,H-19,8,'#0f282e88');
 for(let k=0;k<3;k++)panel(x+w/2-21+15*k,17,9,H-30,4,'#0e232aab');
 for(let a of [x+14,x+w-14])fastener(a,H*.57,3)
 }
 }
 let cap=Math.min(16,H*.8);
 for(let x of [0,W-cap]){brassPlate(x,0,cap,H,3);fastener(x+cap*.5,H*.54,Math.min(3.1,H*.19))}
 if(moving||col===gold){brassPlate(cap,2,W-2*cap,H-4,3);panel(W*.3,H*.35,W*.4,H*.42,3,'#4a3827');panel(W*.32,H*.43,W*.36,2,1,col)}
 else if(!big){panel(cap+3,H*.43,W-2*cap-6,Math.max(1,H*.16),2,'#152b32b3')}
 }
 let h=Math.min(H*.30,6);
 wash(0,0,W,h,['#fff2bc','#d6a669','#5d4328']);
 if(!tall)panel(5,.25,W-10,Math.min(2.3,H*.2),1,col);
 c.restore()
}

