// The mask and the figures share the same world-space projection.
// Composite at display resolution so the backdrop never goes through the sprite palette.
import {drawHud,drawActors,drawPrompts,goSword,measurePoses} from './detail.js';
import {drawLoot} from './equipment.js';
import {collectPhoto,drawAlbum} from './album.js';
import {drawSurf} from './surf.js';
import {northernAir} from './north.js';
import {voyage,riftAir} from './rift.js';
import {parchment} from './parchment.js';
const paper=new Image();
paper.src='art/parchment.jpg';
const [quay,ledge,village,eagle,harbor,camps,rift,chart,north,eclipse,nights,northChart]=['quay','map0','early','late','harbor','camps','rift','rift-map','north','eclipse','north-camps','north-map'].map(file=>{
  const img=new Image();
  img.src='art/'+file+'.jpg';
  return img;
});
const detail=document.getElementById('detail').getContext('2d');
const images = [
  'forest.jpg', 'realms.jpg', 'intro.jpg', 'title.jpg', 'select.jpg', 'figures.png', 'ground.jpg',
  'walk.png', 'strikes.png', 'enemies.png', 'combos.png', 'recovery.png', 'running.png', 'special.png', 'throws.png',
  'beasts.png', 'saddles.png', 'amazon.png', 'giants.png', 'bones.png', 'armor.png', 'warlord.png', 'town.png', 'others.png', 'spells.png', 'summon.png', 'finale.png',
  'rift-foes.png', 'north-foes.png', 'fallen.webp', 'ax-rider.webp', 'dragon-stride.webp', 'dragon-combat.webp'
].map(name => {
  const img = new Image();
  img.src = 'art/' + name;
  return img;
});
export const ready = Promise.all([...images,goSword,quay,ledge,village,eagle,harbor,camps,paper,rift,chart,north,eclipse,nights,northChart].map(img => img.decode())).then(()=>measurePoses(images.slice(7)));
const background=document.getElementById('landscape').getContext('2d',{alpha:false});
let lastPainting = '', raster, pixels;

// The original cards occupy 320 x 224 units, centered in a wider viewport.
function menu(ctx,view,width){
  const scale=ctx.canvas.width/width;
  ctx.save();
  ctx.setTransform(scale,0,0,scale,0,0);
  ctx.fillStyle='black';
  ctx.fillRect(0,0,width,224);
  ctx.translate((width-320)/2,0);
  ctx.imageSmoothingQuality='high';
  ctx.drawImage(images[1+view[0]],0,0,320,224);
  ctx.textAlign='center';
  ctx.textBaseline='middle';
  ctx.lineJoin='round';
  ctx.lineWidth=1.6;
  ctx.strokeStyle='#170f0b';
  function label(text,x,y,color='#ffe8b6'){
    ctx.fillStyle=color;
    ctx.strokeText(text,x,y);
    ctx.fillText(text,x,y);
  }
  if(view[0]===2 && view[2]){
    ctx.globalAlpha=view[2]/255;
    ctx.font='italic 1000 13px sans-serif';
    const chrome=ctx.createLinearGradient(0,189,0,201);
    ['#fff','#58afff','#fff','#1741b6','#8feeff'].forEach((color,i)=>chrome.addColorStop(i/4,color));
    label('REVISITED',160,195,chrome);
  }
  if(view[0]===3){
    const sheet=images[5], sw=sheet.width/3;
    for(let i=3;i<18;i+=5){
      const size=85*view[i+3]/1000, w=size*sw/sheet.height;
      ctx.globalAlpha=view[i+4]/255;
      ctx.drawImage(sheet,view[i]*sw,0,sw,sheet.height,view[i+1]/100-w/2,view[i+2]/100-size,w,size);
    }
    ctx.globalAlpha=1;
    if(view[2]>=0){
      ctx.font='bold 12px monospace';
      label('DIFFICULTY',240,87);
      const gold='#ffdc50';
      ['EASY','ARCADE','HARD'].forEach((word,row)=>{
        const y=112+row*22;
        if(row===view[2])label('>',204,y,gold);
        label(word,240,y,row===view[2]?gold:undefined);
      });
      ctx.font='bold 10px monospace';
      label('LEFT/RIGHT',72,216);
      label('UP/DOWN',240,216);
    }
  }
  ctx.restore();
}

// Reconstruct diagonal contours before scaling. Don't average opaque sprites with
// fully transparent neighbours, which would add a dark border to thin weapons.
function contours(brush,src,w,h){
  if(!raster || raster.width!==w*2){
    raster=brush.createImageData(w*2,h*2);
    pixels=new Uint32Array(raster.data.buffer);
  }
  for(let y=0;y<h;y++){
    let d=y*w*4;
    for(let x=0,i=y*w;x<w;x++,i++,d+=2){
      const c=src[i], p=(c&0xff00ff00)|((c&255)<<16)|((c>>>16)&255);
      let nw=p,ne=p,sw=p,se=p;
      if(x && x<w-1 && y && y<h-1){
        const l=src[i-1],r=src[i+1],u=src[i-w],b=src[i+w];
        if(l!==r && u!==b && (c>>>24)===255){
          if(l===u)nw=rgba(l);
          if(r===u)ne=rgba(r);
          if(l===b)sw=rgba(l);
          if(r===b)se=rgba(r);
        }
      }
      pixels[d]=nw; pixels[d+1]=ne; pixels[d+w*2]=sw; pixels[d+w*2+1]=se;
    }
  }
  brush.putImageData(raster,0,0);
}
function rgba(c){return (c&0xff00ff00)|((c&255)<<16)|((c>>>16)&255)}

export function present(ctx, game, runtime, src, width){
  const ptr=game.Presentation();
  const promptOffset=72+128*10;
  const gearOffset=promptOffset+4+18;
  const view=new Int32Array(runtime.Module.HEAPU8.buffer,ptr>>>0,gearOffset+31+12*5);
  const album=view.subarray(promptOffset+4,gearOffset);
  const gear=view.subarray(gearOffset);
  const card=view[0], opacity=view[1]/255;
  const map=card===4 || card===5;
  const key=card+':'+(card?view.subarray(0,map?4:18):view.subarray(view[7]?7:18,34)).join()+':'+background.canvas.width+':'+background.canvas.height;
  if(key!==lastPainting){
    // Fade the original orbiting letters away once the HD wordmark is in place.
    ctx.canvas.style.opacity=map ? opacity : card===2 ? 1-opacity : card ? 0 : 1;
    background.canvas.style.opacity=map || card===1 || card===3 ? opacity : 1;
    if(card===5)voyage(background,view[2]>=4?northChart:chart,view,width);
    else if(map)parchment(background,paper,view,width,northChart,images[5]);
    else if(card)menu(background,view,width);
    else landscape(background,view,width);
    lastPainting=key;
  }
  if(!card || map || (card===2 && opacity<1))contours(ctx,src,width,224);
  const scale=detail.canvas.width/width;
  detail.setTransform(scale,0,0,detail.canvas.height/224,0,0);
  detail.clearRect(0,0,width,224);
  if(!card && album[1]<0){
    if(view[18] && view[20]>=13)northernAir(detail,view,width);
    else if(view[18] && view[20]>=10)riftAir(detail,view);
    if(view[7])drawReflections(detail,view,width);
    if(view[70])drawActors(detail,view,width,runtime.Module.HEAPU8);
    if(view[34])drawLoot(detail,view,gear);
    if(view[3])drawSurf(detail,view,width);
  }
  if(album[0])collectPhoto(album,width,background,ctx,detail);
  if(album[1]>=0)drawAlbum(detail,album,width);
  else if(!card && view[34])drawHud(detail,images[5],view,width,gear);
  drawPrompts(detail,view,promptOffset,width,!card && view[34]?gear:null);
  if(album[1]>=0 || detail.canvas.style.opacity){
    const fade=album[1]>=0?String(album[2]/255):'';
    detail.canvas.style.opacity=fade;
    // Custom map recordings occupy the action canvas instead of the parchment.
    if(!card)ctx.canvas.style.opacity=fade || '1';
  }
}
// Source bounds and the back edge of each walkable lane, in stage order.
const northernScenes=[
  [north,0,207,340], [nights,0,190,312],
  [north,341,565,681], [nights,314,515,626],
  [north,682,911,1024], [nights,627,828,938],
  [eclipse,0,249,442], [nights,940,1131,1254],
  [eclipse,443,706,887]
];

function landscape(ctx,view,width){
  const height=224, scale=ctx.canvas.width/width;
  ctx.setTransform(scale,0,0,scale,0,0);
  ctx.fillStyle='#05090e';ctx.fillRect(0,0,width,height);
  if(view[18] && view[20]>=13){
    const [stage,x,y,w,h]=view.subarray(20,25);
    const [img,top,split,bottom]=northernScenes[stage-13];
    const sw=view[19]?Math.min(img.width,(bottom-top)*w/h):img.width;
    const sx=(img.width-sw)/2;
    ctx.drawImage(img,sx,top+2,sw,split-top-2,x,y,w,124.25);
    ctx.drawImage(img,sx,split,sw,bottom-split-2,x,y+124,w,h-124);
    return;
  }
  if(view[19] && view[18]){
    // One strip per night. Crop symmetrically at narrow aspect ratios.
    const night=view[19]-1, sh=camps.height/4;
    // The rear walkable lane varies by camp. Place the shore behind it,
    // including the frog's patrol, then stretch only the empty foreground.
    const horizon=[94,76,86,99][night];
    const split=sh*[.53,.59,.53,.53][night];
    const sw=Math.min(camps.width,split*width/horizon), sx=(camps.width-sw)/2;
    ctx.drawImage(camps,sx,night*sh+3,sw,split-3,0,0,width,horizon+.25);
    ctx.drawImage(camps,sx,night*sh+split,sw,sh-split-4,0,horizon,width,height-horizon);
    return;
  }
  for(let i=0;i<view[18];i++){
    const [art,x,y,w,h,ground,pct]=view.subarray(20+i*7,27+i*7);
    if(art>=10){
      const row=art-10,top=[0,342,683][row],bottom=[341,682,1024][row];
      const horizon=[183,537,861][row];
      // Keep every back lane on solid ground despite the different shorelines.
      ctx.drawImage(rift,0,top+2,rift.width,horizon-top-2,x,y,w,124.25);
      ctx.drawImage(rift,0,horizon,rift.width,bottom-horizon-2,x,y+124,w,h-124);
      continue;
    }
    if(art===4){
      ctx.drawImage(harbor,x,y,w,h);
      continue;
    }
    const img=images[art===0?0:1];
    const sh=Math.floor(img.height/(art===0?1:3)), sy=Math.max(0,art-1)*sh;
    const line=Math.floor(sh*pct/100);
    ctx.drawImage(img,0,sy+2,img.width,line-2,x,y,w,ground+0.25);
    if(art===0)ctx.drawImage(images[6],x,y+ground,w,h-ground);
    else if(art===1)ctx.drawImage(quay,x,y+ground,w,h-ground);
    else ctx.drawImage(img,0,sy+line,img.width,sh-line-2,x,y+ground,w,h-ground);
  }
  if(view[7]){
    const [stage,x,y,w,h,fadeIn,fadeOut]=view.subarray(7,14);
    ctx.drawImage(crossing(stage,w,fadeIn,fadeOut),x,y,w,h);
  }
}

// Crop and feather a panorama once, leaving only a drawImage on camera motion.
let currentStage, panorama;
function crossing(stage,width,left,right){
  if(currentStage===stage)return panorama;
  const image=stage===1?ledge:stage<=3?village:eagle;
  panorama=document.createElement('canvas');
  const w=panorama.width=image.width;
  const h=panorama.height=Math.floor(image.height/(stage===1?1:2));
  const top=(stage===3 || stage===5)?h:0;
  const ctx=panorama.getContext('2d');
  ctx.drawImage(image,0,top+1,w,h-2,0,0,w,h);
  const mask=ctx.createLinearGradient(0,0,w,0);
  if(left)mask.addColorStop(0,'transparent');
  mask.addColorStop(left/width,'black');
  mask.addColorStop(1-right/width,'black');
  if(right)mask.addColorStop(1,'transparent');
  ctx.globalCompositeOperation='destination-in';
  ctx.fillStyle=mask;
  ctx.fillRect(0,0,w,h);
  currentStage=stage;
  return panorama;
}

// Fine glints in exposed water, in the same coordinates as the panoramas.
// Keep them clear of the wooden pier, beak, platforms and player lanes.
const waterWindows=[[],[],[[162,315,38,53]],[[543,189,19,69],[560,280,17,100]],[],
  [[659,184,125,37],[718,225,65,41],[694,366,61,24],[846,174,241,61]]];
function drawReflections(ctx,v,width){
  const windows=waterWindows[v[7]];
  if(!windows.length)return;
  ctx.save();
  ctx.translate(v[8],v[9]);
  ctx.globalAlpha=v[14]/255;
  ctx.beginPath();
  const t=v[39]/60;
  for(const [x,y,w,h] of windows){
    if(x+v[8]+w<0 || x+v[8]>width || y+v[9]>224 || y+v[9]+h<0)continue;
    for(let i=0;i<Math.ceil(w*h/53);i++){
      const phase=t*2.7+i*83;
      const length=(1+Math.sin(phase))*Math.min(3,w*.14);
      const px=x+(w-6)*(i*.618%1)+1+Math.sin(phase*.42);
      const py=y+h*(i*.38291%1)+Math.cos(phase);
      ctx.moveTo(px,py);ctx.lineTo(px+length,py);
    }
  }
  ctx.strokeStyle='#d5fffbbb';ctx.lineWidth=.34;ctx.stroke();
  ctx.restore();
}
