import {lightning} from './effects.js';

// Particles and spell warnings follow the simulation clock, including pauses.
export function northernAir(ctx,v,width){
  const stage=v[20],t=v[39],span=v[23];
  const snow=stage>=17 && stage<=20,leaves=stage===15 || stage===16;
  ctx.save();
  ctx.translate(v[21],v[22]);
  ctx.fillStyle=snow?'#e1faff':leaves?'#ffaf3c':stage===21?'#ff7925':'#cfffff';
  if(!leaves)ctx.globalCompositeOperation='lighter';
  for(let i=0;i<140;i++){
    const age=(i*83+t)%220;
    const x=(i*317+age*(snow?-.46:.17)+span)%span+Math.sin((i+t)/24)*5;
    const y=stage===13?112+(i*43)%60:stage===21?156-age*.64:age*.86;
    ctx.globalAlpha=Math.sin(age*Math.PI/220)**2*v[14]/350;
    if(leaves){
      ctx.save();
      ctx.translate(x,y);
      ctx.rotate(Math.sin(i+t/18));
      ctx.fillRect(-1.3,-.45,2.6,.9);
      ctx.restore();
    }else ctx.fillRect(x,y,stage===13?3+i%5:.7,stage===21?1.9:.65);
  }
  ctx.restore();
  if((stage===17 || stage===21) && v[8] && v[15])warning(ctx,v,width);
}

function warning(ctx,v,width){
  const storm=v[20]===17,t=v[8]-1,x=v[9],y=v[10],impact=v[11],r=v[12];
  const progress=Math.min(1,t/impact),after=t-impact;
  const color=storm?'#b777ff':'#ff7628',core=storm?'#f4ecff':'#fff4aa';
  ctx.save();
  ctx.translate(x,y);
  // A unit along the depth axis projects to 3/4 of a screen unit.
  ctx.scale(1,.75);
  const opacity=v[14]/255*Math.min(1,(24-after)/20);
  function trace(size){
    ctx.beginPath();
    if(storm)ctx.arc(0,0,size,0,Math.PI*2);
    else{
      const back=(123-y)/.75,front=(199-y)/.75;
      ctx.moveTo(-x,-size);
      ctx.lineTo(-size,-size);ctx.lineTo(-size,back);ctx.lineTo(size,back);
      ctx.lineTo(size,-size);ctx.lineTo(width-x,-size);ctx.lineTo(width-x,size);
      ctx.lineTo(size,size);ctx.lineTo(size,front);ctx.lineTo(-size,front);
      ctx.lineTo(-size,size);ctx.lineTo(-x,size);ctx.closePath();
    }
  }
  trace(r);
  ctx.globalAlpha=opacity*(after>=0 ? .58 : .32);
  ctx.fillStyle=storm?'#751abc':'#db2a00';
  ctx.fill();
  ctx.globalAlpha=opacity;
  ctx.strokeStyle=color;
  ctx.lineWidth=1.5;
  ctx.stroke();
  trace(r*progress);
  ctx.strokeStyle=core;
  ctx.lineWidth=after>=0?3:1;
  ctx.stroke();
  if(after>=0){
    ctx.globalCompositeOperation='lighter';
    ctx.scale(1,4/3);
    if(storm){
      const glow=ctx.createRadialGradient(0,0,0,0,0,r);
      glow.addColorStop(0,'#e1ffff');glow.addColorStop(1,'#7c18ff00');
      ctx.fillStyle=glow;ctx.fillRect(-r,-r,r*2,r*2);
      lightning(ctx,40,y,Math.floor(t/3));
    }else{
      const flare=ctx.createLinearGradient(0,6,0,-38);
      flare.addColorStop(0,'#fff99f');
      flare.addColorStop(.28,'#ff7605db');
      flare.addColorStop(1,'#f00a0000');
      ctx.fillStyle=flare;
      ctx.beginPath();
      function flame(u,z){
        const seed=u*12.23+z*2.35;
        const h=(21+11*Math.sin(seed+t*.51)+7*Math.cos(seed*2-t*.3))*(1-after/24);
        const tip=u+5*Math.sin(seed-t*.29);
        ctx.moveTo(u-5,z+4);
        ctx.bezierCurveTo(u-8,z-h*.4,tip+4,z-h*.45,tip,z-h);
        ctx.quadraticCurveTo(u+7,z-h*.46,u+5,z+4);
      }
      for(let i=-x;i<width-x;i+=4)flame(i,0);
      ctx.fill();
      ctx.beginPath();
      for(let z=123-y;z<199-y;z+=4)flame(3*Math.sin(z),z);
      ctx.fillStyle='#ff8d1666';ctx.fill();
    }
  }
  ctx.restore();
}
