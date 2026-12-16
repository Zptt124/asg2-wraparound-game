function path(x,y,w,h,r){c.beginPath();c.roundRect(x,y,w,h,r)}
function panel(x,y,w,h,r,col){path(x,y,w,h,r);c.fillStyle=col;c.fill()}
function dot(x,y,r,col){c.beginPath();c.arc(x,y,r,0,Math.PI*2);c.fillStyle=col;c.fill()}
function band(x,y,w,h,colors){let g=c.createLinearGradient(x,y,x+w,y);colors.forEach((v,i)=>g.addColorStop(i/(colors.length-1),v));return g}
const bronze=['#49301d','#c78f48','#ffe4a0','#ae7137','#523425'],blue=['#182832','#36575a','#587b76','#2b4950','#162933'];
function trim(x,y,w,h){box(x,y,w,h,band(x,y,w,h,bronze))}
