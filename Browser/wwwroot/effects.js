// Each source is the exact animation frame with its current arcade palette.
// Cache by frame AND palette so lava can cycle without freezing its highlights.
const cache=new Map();
const source=document.createElement('canvas');
const brush=source.getContext('2d');
const scale=3;
function paint(heap,ptr,w,h,style,blade){
  source.width=w;source.height=h;
  const rgba=brush.createImageData(w,h);
  rgba.data.set(heap.subarray(ptr,ptr+w*h*4));
  brush.putImageData(rgba,0,0);
  const surface=document.createElement('canvas');
  surface.width=w*scale;surface.height=h*scale;
  const ctx=surface.getContext('2d',{willReadFrequently:true});
  ctx.drawImage(source,0,0,surface.width,surface.height);
  const frame=ctx.getImageData(0,0,surface.width,surface.height);
  const pixels=frame.data,stride=surface.width*4;
  // A local height field bevels stone, metal and smoke. Flames use their
  // luminance as temperature, with a bright core and translucent red fringe.
  for(let i=0;i<pixels.length;i+=4){
    const alpha=pixels[i+3];
    if(!alpha)continue;
    const r=pixels[i],g=pixels[i+1],b=pixels[i+2];
    const l=(r+g*2+b)/4;
    let hash=Math.imul(i+1,2654435761);
    hash=Math.imul(hash^(hash>>>16),1274126177);
    const grain=((hash>>>24)-128)/12;
    if(blade){
      // Keep the bevel and the exact attack silhouette for each weapon.
      const tone=.4+l/340;
      pixels[i]=blade[0]*tone;
      pixels[i+1]=blade[1]*tone;
      pixels[i+2]=blade[2]*tone;
    }else if(style==='arc'){
      pixels[i]=34+l*1.1;
      pixels[i+1]=101+l*.93;
      pixels[i+2]=240+l*.3;
      pixels[i+3]=alpha*(.24+l/230);
    }else if(style==='fire' || (style==='camp' && r>g*1.1 && r>148)){
      const heat=(l+grain)/255;
      pixels[i]=95+heat*395;
      pixels[i+1]=Math.pow(Math.max(0,heat),1.6)*340;
      pixels[i+2]=Math.max(0,heat-.52)*475;
      pixels[i+3]=alpha*(.48+heat);
    }else{
      const rim=((pixels[i+stride+3]??alpha)-(pixels[i-stride+3]??alpha))*.23;
      const light=grain+rim+(l-95)*.16;
      pixels[i]=r+light;pixels[i+1]=g+light;pixels[i+2]=b+light;
      pixels[i+3]=alpha*1.35-42;
    }
  }
  ctx.putImageData(frame,0,0);
  return surface;
}

export function lightning(ctx,w,h,seed){
  const paths=new Path2D();
  const segments=Math.max(4,Math.ceil(h/4));
  const spread=Math.min(9,w*.27);
  const noise=i=>Math.sin(i*37.31+seed*3.1)*Math.cos(i*13.81+seed);
  paths.moveTo(0,-h);
  for(let i=1;i<=segments;i++){
    const y=h*(i/segments-1),x=i===segments?0:noise(i)*spread;
    paths.lineTo(x,y);
    if(i%5===2 && i+3<segments){
      const side=noise(i+1)>0?1:-1;
      paths.lineTo(x+side*spread*.5,y+3);
      paths.lineTo(x+side*spread*.4,y+6);
      paths.lineTo(x+side*spread,y+11);
      paths.moveTo(x,y);
    }
  }
  ctx.lineJoin='round';
  for(const [width,color] of [[5,'#6250ff45'],[2.2,'#46bcffab'],[.68,'#f1ffff']]){
    ctx.lineWidth=width;ctx.strokeStyle=color;ctx.stroke(paths);
  }
}

const bladeTints=[null,[155,229,255],[255,144,61],[255,230,110]];
export function drawEffect(ctx,heap,ptr,sheet,id,palette,w,h,tick){
  if(palette===0x74 && id>=853 && id<=857)return mound(ctx,id,w,h);
  if(palette===0x8e || palette===0x8f)return gaze(ctx,id,h);
  const arc=sheet===-4 || (sheet===-1 && id>=539 && id<=581);
  const fire=sheet===-1 && (palette===0x45 || palette===0x24 || palette===0x26 ||
    palette===0x52 || id===518 || (id>=660 && id<=662));
  const style=arc?'arc':fire?'fire':sheet===-2?'camp':'solid';
  const key=id*1024+palette;
  let img=cache.get(key);
  if(!img){
    const height=id>=518 && id<=521?h*2:h;
    img=paint(heap,ptr,w,height,style,sheet===-5 && bladeTints[palette>>>8]);
    cache.set(key,img);
  }
  const phase=tick*.095+id;
  if(arc || fire || sheet===-2){
    ctx.save();
    ctx.translate(0,-h*.5);
    ctx.scale(w*.84+3,h*.75+2);
    const halo=ctx.createRadialGradient(0,0,0,0,0,1);
    halo.addColorStop(0,arc?'#64baff9c':'#ffb42989');
    halo.addColorStop(.53,arc?'#473cfa4a':'#fa460736');
    halo.addColorStop(1,arc?'#412aff00':'#ff330000');
    ctx.fillStyle=halo;
    ctx.fillRect(-1,-1,2,2);
    ctx.restore();
  }
  ctx.drawImage(img,-w/2,-h,w,h);
  if(arc && h>18)lightning(ctx,w,h,id+Math.floor(tick/3));
  if(fire || sheet===-2){
    ctx.beginPath();
    for(let i=0;i<Math.min(24,w*.38);i++){
      const u=(tick*.019+i*.618)%1;
      const x=Math.sin(i*12.1+id)*w*.42+Math.sin(phase+i)*u*3;
      const y=-u*h;
      ctx.moveTo(x,y);ctx.lineTo(x+.55*Math.cos(i),y-1.6*(1-u));
    }
    ctx.lineWidth=.44;ctx.strokeStyle='#fff5a6de';ctx.stroke();
  }
}

// Use the original gaze timings with the iris centered on each painting.
function gaze(ctx,id,h){
  const eagle=id>=1174,phase=id-(eagle?1174:1079);
  ctx.translate(eagle?-6:1,eagle?-h/2-9:-h/2+1);
  ctx.scale(eagle?9:5.1,eagle?8:5.1);
  const iris=ctx.createRadialGradient(.1,.22,.02,0,0,1);
  iris.addColorStop(0,'#000611');
  iris.addColorStop(.52,eagle?'#164985':'#be5d0c');
  iris.addColorStop(.8,eagle?'#50d5ff':'#ffce61');
  iris.addColorStop(1,'#29100b');
  ctx.beginPath();ctx.arc(0,0,1,0,Math.PI*2);ctx.fillStyle=iris;ctx.fill();
  ctx.translate((phase-1)*.18,0);
  ctx.fillStyle='#06101d';ctx.beginPath();ctx.arc(0,0,.62,0,Math.PI*2);ctx.fill();
  ctx.fillStyle='#fffee6';ctx.beginPath();ctx.arc(-.28,-.35,.17,0,Math.PI*2);ctx.fill();
}

function mound(ctx,id,w,h){
  ctx.translate(0,-h*.44);
  ctx.scale(w*.5,h*.32);
  const open=(id-853)/4;
  const soil=ctx.createRadialGradient(0,0,0,0,0,1);
  soil.addColorStop(0,open?'#120f0a':'#402716c4');
  soil.addColorStop(.64,'#452e17b0');soil.addColorStop(1,'#39241700');
  ctx.fillStyle=soil;ctx.fillRect(-1,-1,2,2);
  for(let i=0;i<32;i++){
    const a=2.4*i,r=.12+.74*((i*.618)%1);
    const spread=r+open*(1-r)*.64;
    const x=Math.cos(a)*spread,y=Math.sin(a)*spread;
    const radius=.035+.09*(.5+.5*Math.sin(i*18));
    ctx.beginPath();ctx.arc(x,y,radius,0,Math.PI*2);
    ctx.fillStyle=i%3?'#57381e':'#8c6632';ctx.fill();
    ctx.beginPath();ctx.arc(x,y,radius,3.8,5.6);
    ctx.strokeStyle='#e7bb7480';ctx.lineWidth=.035;ctx.stroke();
  }
}
