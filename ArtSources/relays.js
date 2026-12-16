const parts=['default_skeleton_key','doors_item_steel','default_mese_post_light_side','sphere_light_blue','sphere_golden','beams'].map(n=>{let a=new Image;a.src=n+'.png';return a})
function glow(x,y,r,color){
 let g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,color+'90');g.addColorStop(1,color+'00');dot(x,y,r,g)
}
function newKey(x,y,u,t){
 c.save();c.translate(x,y+Math.cos(.092*t)*2);glow(0,0,u*.61,'#ee9a33');c.rotate(-.81);
 c.shadowColor='#391d0c';c.shadowBlur=3;c.shadowOffsetY=1.5;
 c.drawImage(parts[0],-u*.46,-u*.46,u*.92,u*.92);c.shadowColor='transparent';
 dot(.288*u,0,.077*u,'#3b514a');dot(.288*u,0,.05*u,'#8affed');dot(.275*u,-.018*u,.016*u,'#fffbd9');
 c.restore()
}
function portal(x,y,u,q){
 c.save();c.translate(x,y);c.scale(u/100,u/100);
 c.shadowColor='#05131b';c.shadowBlur=8;
 panel(-61,-149,122,149,[43,43,3,3],'#101e26');c.shadowColor='transparent';
 brassPlate(-58,-146,116,143,[40,40,3,3]);
 panel(-53,-141,106,137,[36,36,1,1],band(-53,0,106,1,blue));
 panel(-43,-127,86,123,[28,28,0,0],'#0b1a21');
 c.save();path(-40,-123,80,118,[26,26,0,0]);c.clip();
 wash(-40,-123,80,118,['#0b1d23','#1d484e','#8de9c5']);
 if(q>.5)label('››',0,-48,'#cffff2',29,'center');
 for(let side of [-1,1]){
 c.save();c.translate(side*38*q,0);let l=side<0?-40:0;
 c.drawImage(parts[1],side<0?32:64,2,32,125,l,-123,40,118);
 box(l,-123,40,118,'#15494e75');trim(l+(side<0?36:0),-123,4,118);c.restore()
 }
 c.restore();
 for(let k of [-1,1]){
 trim(k*49-3,-94,6,88);
 for(let h of [-105,-51,-12])fastener(k*49,h,3.4)
 }
 if(q<.6){c.save();c.globalAlpha=1-q/.6;dot(0,-54,18,'#172831');dot(0,-54,15,'#e7ad53');dot(0,-56,5,'#182738');box(-3,-56,6,10,'#182738');c.restore()}
 emblem(0,-129,14);let col=q>.5?cyan:gold;glow(0,-129,23,col);dot(0,-129,4,col);brassPlate(-59,-7,118,7,2);c.restore()
}
function cell(x,y,b,t){
 c.save();c.translate(x,y+Math.sin(t*.095)*2);let col=b?gold:cyan;c.scale(1.12,1.12);
 glow(0,0,36,col);dot(0,0,20,'#112730');
 c.save();c.rotate((b?-1:1)*t*.024);c.lineCap='round';
 for(let i=0;i<(b?3:2);i++){c.rotate(Math.PI*2/(b?3:2));c.beginPath();c.arc(0,0,21,.16,Math.PI*2/(b?3:2)-.22);c.lineWidth=5;c.strokeStyle='#41291b';c.stroke();c.lineWidth=3;c.strokeStyle='#efbe75';c.stroke();dot(21,0,2,col)}
 c.restore();c.save();c.beginPath();c.arc(0,0,16,0,7);c.clip();c.drawImage(parts[b?4:3],-18,-18,36,36);wash(-16,-16,32,32,['#ffffff22','#ffffff00',b?'#bd5d10ba':'#087c8dbb']);c.restore();
 label(b?'B':'A',0,6,'#18252e',18,'center');c.restore()
}
function emitter(x,y,len,state,t,u){
 let col=[cyan,gold,red][state],w=u*.22;
 c.save();c.translate(x,y);
 if(state===1){
 c.globalAlpha=.65+.35*Math.sin(t*.55);
 for(let a=4;a<len-3;a+=15){let h=Math.min(9,len-a);c.drawImage(parts[5],81,316,31,55,-9,a,18,h);panel(-1.5,a,3,h,1.5,gold)}
 }else if(state===2){
 c.shadowBlur=12;c.shadowColor=red;box(-w*.45,0,w*.9,len,'#ef423a');c.shadowColor='transparent';
 c.drawImage(parts[5],210,310,48,89,-w*1.35,0,w*2.7,len);
 box(-1.5,0,3,len,'#fffadd')
 }
 for(let end of [0,len]){
 c.save();c.translate(0,end);if(end)c.rotate(Math.PI);
 panel(-16,-13,32,17,5,'#101d24');brassPlate(-15,-12,30,9,4);
 c.drawImage(parts[2],47,0,34,128,-9,-11,18,11);
 panel(-12,-6,24,7,3,'#25444a');panel(-9,-3,18,4,2,col);
 for(let side of [-1,1])fastener(11*side,-8,2);
 glow(0,0,state===2?17:10,col);c.restore()
 }
 c.restore()
}
function items(modern){
 let {n,z,y0,t,dx,dy,key,kx,ky}=s,u=360/z,X=x=>640+x*u,Y=y=>360+(y0-y)*u;
 if(!modern)return legacy();
 portal(X(dx),Y(dy-.735),u,key?smooth(Math.min(1,s.clock/.42)):0);
 if(n<2&&!key)newKey(X(kx),Y(ky),u,t);
 if(n===2&&!key)cell(X(s.a?4.33:kx),Y(s.a?3.25:ky),s.a,t);
 for(let [lx,ly,w,h,state] of beams(s))emitter(X(lx),Y(ly+h/2),h*u,state,t,u)
}
function kit(){items(true)}
