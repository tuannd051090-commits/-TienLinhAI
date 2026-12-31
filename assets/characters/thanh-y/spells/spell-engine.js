/* Tiểu Thanh Y — Ultimate spells V1. Deterministic 2D Canvas reference.
   Draw back, then static pose, then front. Coordinates in full sprite H.
   Production state/clock/realm/hit testing remain owned by Windows app. */
(function(root,factory){if(typeof module==="object"&&module.exports)module.exports=factory();else root.ThanhYSpells=factory()})(typeof globalThis!=="undefined"?globalThis:this,function(){
"use strict";
const TAU=Math.PI*2, clamp=(x,a=0,b=1)=>Math.min(b,Math.max(a,x)),mix=(a,b,t)=>a+(b-a)*t,smooth=x=>{x=clamp(x);return x*x*(3-2*x)},ramp=(t,a,b)=>smooth((t-a)/(b-a)),env=(t,a,b,c,d)=>ramp(t,a,b)*(1-ramp(t,c,d)),pulse=(t,a,b)=>Math.sin(Math.PI*clamp((t-a)/(b-a))), fract=x=>x-Math.floor(x),rand=i=>fract(Math.sin((i+1)*127.1+91.13)*43758.5453);
const lerpAngle=(a,b,t)=>a+(((b-a+Math.PI)%TAU+TAU)%TAU-Math.PI)*t;
function getPhase(cfg,id,ms){const p=cfg.spells[id];if(!p)return"";let label=p.phases[0][1];for(const [t,n] of p.phases)if(ms>=t)label=n;return label}
function painter(ctx,assets,opacity){
 function tex(id,x,y,{w,h,scale=1,rot=0,alpha=1,px=.5,py=.5}={}){
  const im=assets[id];if(!im||alpha<=.001)return;
  if(w===undefined)w=h*im.width/im.height;if(h===undefined)h=w*im.height/im.width;
  w*=scale;h*=scale;ctx.save();ctx.globalAlpha=clamp(alpha*opacity);ctx.translate(x,y);ctx.rotate(rot);ctx.drawImage(im,-w*px,-h*py,w,h);ctx.restore()
 }
 function ray(x0,y0,x1,y1,w,alpha,c="#e6fbff"){
  if(alpha<=.001||Math.hypot(x1-x0,y1-y0)<.002)return;
  const g=ctx.createLinearGradient(x0,y0,x1,y1);g.addColorStop(0,'rgba(151,172,255,0)');g.addColorStop(.58,'rgba(152,191,255,.4)');g.addColorStop(1,c);
  const d=Math.hypot(x1-x0,y1-y0),nx=-(y1-y0)/d,ny=(x1-x0)/d;ctx.save();ctx.globalAlpha=clamp(alpha*opacity);ctx.fillStyle=g;ctx.beginPath();ctx.moveTo(x0,y0);ctx.lineTo(x1+nx*w/2,y1+ny*w/2);ctx.lineTo(x1-nx*w/2,y1-ny*w/2);ctx.closePath();ctx.fill();ctx.restore()
 }
 function spark(x,y,size,alpha,gold=false){
  if(alpha<.003)return;ctx.save();ctx.globalAlpha=clamp(alpha*opacity);ctx.fillStyle=gold?'#ffedc6':'#d9edff';ctx.beginPath();ctx.moveTo(x,y-size);ctx.quadraticCurveTo(x+size*.16,y-size*.13,x+size*.68,y);ctx.quadraticCurveTo(x+size*.12,y+size*.10,x,y+size);ctx.quadraticCurveTo(x-size*.11,y+size*.11,x-size*.68,y);ctx.quadraticCurveTo(x-size*.17,y-size*.13,x,y-size);ctx.fill();ctx.restore()
 }
 return {tex,ray,spark}
}
function swordPose(i,n,t,p,wave=0){
 const release=p.releaseStartMs+1450*wave,born=wave===0?620+i*52:release-550+i*16,rel=release+(n-1-i)*p.releaseIntervalMs,flight=p.projectileFlightMs;
 let slot=i/(n-1),theta=mix(-2.91,-.23,slot)+.045*Math.sin(t/540+i*.32),radius=1.07+(i%2)*.085;
 function orbit(at){let a=mix(-2.91,-.23,slot)+.045*Math.sin(at/540+i*.32),r=1.07+(i%2)*.085;return{x:r*Math.cos(a),y:-.49+r*.94*Math.sin(a),rot:a+Math.PI/2}}
 let cur=orbit(Math.min(t,rel)),vis=ramp(t,born,born+490),size=mix(.27,.52,vis),phase=(t-rel)/flight;
 if(t<born||phase>=1)return null;
 if(phase>=0){let u=clamp(phase),turn=smooth(u/.24),e=.14*u+.86*u*u,endpoint=p.projectileRangeH-.07*(i%3);
  cur={x:mix(cur.x,endpoint,e),y:mix(cur.y,-.39-(slot-.5)*.76,smooth(u))-.09*Math.sin(Math.PI*u),rot:lerpAngle(cur.rot,Math.PI/2,turn)};
  vis*=1-ramp(u,.73,1);size*=1-.05*u
 }else{cur.x*=mix(.36,1,vis);cur.y=-.47+(cur.y+.47)*mix(.36,1,vis)}
 return{...cur,alpha:vis,size,phase,rel}
}
function extraStreamPose(i,n,t,p,wave,stream){
 const q=swordPose(i,n,t,p,wave);
 if(!q||q.phase<0||q.x<.55)return null;
 const split=smooth((q.x-.55)/.80),slot=i/(n-1)-.5;
 const destination=(stream<0?-1.43:-.18)-slot*.16;
 return{...q,y:mix(q.y,destination,split),alpha:q.alpha*smooth((q.x-.55)/.34)};
}
const impactTargets=[
 [{x:4.62,y:-1.29},{x:4.89,y:-1.40},{x:5.15,y:-1.27}],
 [{x:4.67,y:-.61},{x:4.96,y:-.47},{x:5.18,y:-.58}],
 [{x:4.58,y:-.10},{x:4.87,y:.05},{x:5.13,y:-.04}]
];
const impactPointFor=(i,stream=0)=>impactTargets[stream+1][i%3];
function convergencePose(i,n,t,p,wave,stream=0){
 const q=stream===0?swordPose(i,n,t,p,wave):extraStreamPose(i,n,t,p,wave,stream);
 if(!q||q.phase<0)return q;
 const u=q.phase,impactPoint=impactPointFor(i,stream);
 const tipX=q.x+Math.sin(q.rot)*q.size*.5,tipY=q.y-Math.cos(q.rot)*q.size*.5;
 const gather=smooth((u-.38)/.62);
 const tx=mix(tipX,impactPoint.x,gather),ty=mix(tipY,impactPoint.y,gather);
 const aim=Math.atan2(impactPoint.y-tipY,impactPoint.x-tipX)+Math.PI/2;
 const rot=lerpAngle(q.rot,aim,smooth((u-.38)/.38));
 const visible=1-ramp(u,.93,1);
 const alpha=u<.62?q.alpha:mix(q.alpha,visible,ramp(u,.62,.77));
 return{...q,x:tx-Math.sin(rot)*q.size*.5,y:ty+Math.cos(rot)*q.size*.5,rot,alpha};
}
function wanJian(layer,a,t,p,reduced){
 const {tex,ray,spark}=a,n=p.swordCount,charge=env(t,0,800,p.durationMs-1250,p.durationMs-100),seal=env(t,310,950,p.durationMs-1350,p.durationMs-200);
 if(layer==='back'){
  tex('gold-formation',0,.035,{w:1.9,h:.57,scale:.9+.12*charge,alpha:.75*charge});
  tex('sword-seal',0,-.58,{w:1.64,rot:t/7600*TAU,alpha:.54*seal});
  // Fan of individual blades, no baked rows of repeated swords.
  for(let wave=0;wave<3;wave++)for(let i=0;i<n;i++){
   let q=convergencePose(i,n,t,p,wave);if(!q)continue;
   if(q.phase>=0){
    // Draw tapered light from prior sampled positions to the current hilt.
    let prev=convergencePose(i,n,Math.max(q.rel,t-195),p,wave);
    if(prev){let x=q.x-Math.sin(q.rot)*q.size*.26,y=q.y+Math.cos(q.rot)*q.size*.26;ray(prev.x-Math.sin(prev.rot)*prev.size*.26,prev.y+Math.cos(prev.rot)*prev.size*.26,x,y,.07,.30*q.alpha);ray(prev.x,prev.y,x,y,.021,.88*q.alpha)}
   }
   tex('immortal-sword',q.x,q.y,{h:q.size,rot:q.rot,alpha:q.alpha})
   if(q.phase>=0)for(const stream of [-1,1]){
    let copy=convergencePose(i,n,t,p,wave,stream);if(!copy||copy.alpha<.003)continue;
    let prev=convergencePose(i,n,Math.max(copy.rel,t-195),p,wave,stream);
    if(prev){
     let x=copy.x-Math.sin(copy.rot)*copy.size*.26,y=copy.y+Math.cos(copy.rot)*copy.size*.26;
     ray(prev.x-Math.sin(prev.rot)*prev.size*.26,prev.y+Math.cos(prev.rot)*prev.size*.26,x,y,.07,.30*copy.alpha);
     ray(prev.x,prev.y,x,y,.021,.88*copy.alpha);
    }
    tex('immortal-sword',copy.x,copy.y,{h:copy.size,rot:copy.rot,alpha:copy.alpha})
   }
  }
 }else{
  tex('gold-glint',.32,-.43,{w:.19,alpha:.85*env(t,40,400,2400,2700),rot:t/1250});
  tex('magic-ribbon',0,-.27,{w:1.30,rot:.11*Math.sin(t/1150),alpha:.24*env(t,650,1350,p.durationMs-1500,p.durationMs-450)});
  for(let wave=0;wave<3;wave++){
   let rel=p.releaseStartMs+1450*wave;
   for(let stream=-1;stream<=1;stream++)for(let slot=0;slot<3;slot++){
    let point=impactPointFor(slot,stream),flash=0,hit=0,spread=0;
    for(let i=slot;i<p.swordCount;i+=3){
     const at=rel+(p.swordCount-1-i)*p.releaseIntervalMs+p.projectileFlightMs,age=t-at;
     if(age<0||age>640)continue;
     flash=Math.max(flash,env(age,0,28,95,220));
     hit=Math.max(hit,env(age,0,45,95,230));spread=Math.max(spread,ramp(age,0,230));
    }
    tex('gold-shockwave',point.x,point.y,{w:.16+.22*spread,h:.12+.17*spread,alpha:.14*hit});
    tex('gold-glint',point.x,point.y,{w:.17,alpha:.95*flash,rot:0});spark(point.x,point.y,.039,flash,true);for(let k=0;k<5;k++){let angle=TAU*(k/5+.07*slot),r=.035+.12*spread;ray(point.x,point.y,point.x+Math.cos(angle)*r,point.y+Math.sin(angle)*r,.008,.72*hit,'#ffe8ac');}
   }
   tex('gold-glint',.32,-.43,{w:.23,alpha:.82*env(t-rel,0,80,180,410),rot:t/1250});
  }
  if(!reduced)for(let i=0;i<22;i++){let b=800+i*146,p0=(t-b)/1600;if(p0<0||p0>1)continue;let angle=TAU*rand(i),rr=.25+.85*p0;let x=rr*Math.cos(angle)+(.4+1.2*ramp(t,2500,4500))*p0,y=-.57+rr*.7*Math.sin(angle);spark(x,y,.011+.012*rand(i+80),Math.sin(Math.PI*p0)*.5,true)}
 }
}
function ziXiao(layer,a,t,p,reduced){
 const {tex,spark}=a,x=p.strikeOffsetH[0],y=p.strikeOffsetH[1],
 cloud=env(t,400,1370,p.durationMs-1150,p.durationMs-200),target=env(t,550,1580,p.durationMs-900,p.durationMs-80);
 if(layer==='back'){
  tex('gold-formation',0,.02,{w:1.28,h:.44,alpha:.46*env(t,0,750,p.durationMs-1250,p.durationMs-100)});
  tex('sword-seal',x,y+.01,{w:1.03+.14*ramp(t,600,1800),h:.35,rot:reduced?0:t/9000*TAU,alpha:.74*target});
  tex('thunder-cloud',x,-1.79+.035*Math.sin(t/690),{w:1.6,scale:.78+.24*cloud,alpha:.86*cloud});
 }else tex('gold-glint',.04,-.45,{w:.18+.06*ramp(t,1550,2060),alpha:.82*env(t,1100,1580,1980,2240),rot:t/900});
 for(let wave=0;wave<3;wave++){
  let age=t-(p.strikeAtMs+1150*wave),strikeX=x+(wave===1?-.18:wave===2?.18:0);
  if(age<0||age>1060)continue;
  let bolt=env(age,0,90,235,580),after=ramp(age,0,1050),shock=env(age,90,180,420,1050);
  if(layer==='back'){
   if(!reduced){tex('thunder-bolt',strikeX+.02,-1.65,{h:1.67,py:0,alpha:.94*bolt});tex('thunder-bolt',strikeX-.22,-1.30,{h:1.31,rot:-.12,py:0,alpha:.22*bolt})}
   else tex('gold-pillar',strikeX,-.84,{h:1.58,alpha:.56*bolt});
   tex('ground-ripple',strikeX,y,{w:.55+2.05*after,h:.16+.52*after,alpha:shock*.78});
  }else{
   tex('gold-glint',.36,-.48,{w:.22,alpha:.78*env(age,0,90,235,550),rot:-t/1100});
   tex('magic-ribbon',strikeX*.55,-.24,{w:.95,alpha:.22*env(age,0,150,450,900),rot:.08});
   tex('gold-glint',strikeX,y-.10,{w:.36+.36*after,alpha:.8*env(age,90,160,340,760)});
   if(!reduced)for(let i=0;i<28;i++){let u=(age-(i%4)*65)/(730+260*rand(i));if(u<0||u>1)continue;let angle=TAU*rand(i+10+wave*23),r=(.14+.84*rand(i+30))*u;spark(strikeX+Math.cos(angle)*r,y-.07-.42*Math.sin(Math.PI*u)*rand(i+55)+Math.sin(angle)*r*.19,.008+.016*rand(i+25),.75*Math.sin(Math.PI*u),i%3===0)}
  }
 }
}
function faXiang(layer,a,t,p,reduced){
 const {tex,spark}=a,h=reduced?p.reducedAvatarHeightH:p.avatarHeightH,show=env(t,750,2480,5480,7150),glow=env(t,0,1580,5660,7310),lift=.025*Math.sin(t/1150),peak=env(t,2600,3450,5300,6550);
 if(layer==='back'){
  tex('gold-pillar',0,-h*.48,{h:h*.98,w:1.20,alpha:.18*glow});
  tex('celestial-halo',0,-h*.51-.24,{w:2.31,rot:reduced?0:t/18000*TAU,alpha:.68*show});
  tex('sword-seal',0,-h*.46-.24,{w:1.90,rot:reduced?0:-t/22000*TAU,alpha:.24*show});
  // Reuse the exact original chibi PNG. Anchor and aspect are unchanged.
  tex('divine-avatar',0,-.25-lift,{h:h,px:p.avatarAnchor[0]/720,py:p.avatarAnchor[1]/840,scale:.94+.06*ramp(t,750,2500),alpha:p.avatarMaxOpacity*show});
  tex('gold-formation',0,.06,{w:2.38,h:.68,alpha:.76*glow});
  tex('divine-lotus',0,.025,{w:1.65+.18*peak,alpha:.66*env(t,3600,4550,5750,7060)});
 }else{
  tex('spirit-spiral',0,-.16,{w:1.12,rot:.06*Math.sin(t/880),alpha:.27*glow});
  tex('gold-glint',0,-.70,{w:.19,alpha:.55*peak});
  if(!reduced){
   // Sparse golden motes give a dissolving impression while the spirit fades.
   for(let i=0;i<p.dissolveParticles;i++){
    let baseTime=5450+550*rand(i+15),u=(t-baseTime)/(1100+400*rand(i+42));if(u<0||u>1)continue;
    let yy=-.25-h*(.08+.67*rand(i+8)),width=.69+.32*(1+yy/h),xx=(rand(i+3)-.5)*width*2;
    xx+=Math.sign(xx||1)*(.35+.65*rand(i+19))*u;yy-=u*(.14+.43*rand(i+30));
    spark(xx,yy,.008+.014*rand(i+66),.70*Math.sin(Math.PI*u),i%4!==0)
   }
   for(let i=0;i<18;i++){let u=fract(t/2400+rand(i)),angle=TAU*rand(i+21)+t/3200,r=.75+.40*rand(i+4);spark(r*Math.cos(angle),-.08-1.6*u+r*.17*Math.sin(angle),.010+.008*rand(i+2),.42*Math.sin(Math.PI*u)*glow,true)}
  }
 }
}
function render(ctx,cfg,assets,id,elapsed,pose,layer,opts={}){
 const p=cfg.spells[id];if(!p||elapsed<0||elapsed>=p.durationMs||opts.hidden)return false;
 const H=pose.H,dir=pose.face<0?-1:1;if(!(H>0))return false;
 ctx.save();ctx.translate(pose.x,pose.y);ctx.scale(H*dir,H);
 let a=painter(ctx,assets,opts.opacity===undefined?1:clamp(opts.opacity)),reduced=!!opts.reducedMotion;
 if(id==='WanJian')wanJian(layer,a,elapsed,p,reduced);
 else if(id==='ZiXiao')ziXiao(layer,a,elapsed,p,reduced);
 else if(id==='FaXiang')faXiang(layer,a,elapsed,p,reduced);
 ctx.restore();return true
}
return {render,getPhase,swordPose};
});
