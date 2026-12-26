import {drawEquipment,drawLoadouts} from './equipment.js';
import {shockwave} from './rift.js';
import {drawEffect} from './effects.js';
// Measure the opaque ink once per cell. The game supplies the destination
// from the original animation's projected bounds, including airborne offsets.
const grids=[[7,3],[8,3],[8,3],[9,3],[9,6],[9,5],[9,6],[12,3],
  [6,8],[8,6],[8,6],[9,6],[8,8],[7,5],[8,6],[8,6],[8,5],[8,6],[2,2],[7,8],[6,3],[6,4],
  [1,2],[4,3],[3,4],[3,4]];
// Outstretched weapons use part of the gap before the recoil pose.
const riftEdges=[
  [0,280,575,860,1229,1465,1774],
  [0,280,575,859,1213,1451,1774],
  [0,280,568,858,1205,1466,1774]
];
const northEdges=[
  [0,265,522,745,1065,1273,1536],
  [0,245,496,730,1066,1280,1536],
  [0,232,488,725,1050,1269,1536],
  [0,244,489,715,1042,1268,1536]
];
// Keep extended tails inside the right frame when a stride crosses a grid line.
const cuts={
  20:{x:riftEdges,y:[0,289,581,887]},
  21:{x:northEdges,y:[0,251,497,744,1024]},
  24:{x:[[0,421,825,1254],[0,418,830,1254],[0,418,788,1254],[0,418,830,1254]]},
  25:{x:[[0,398,813,1254],[0,422,828,1254],[0,441,831,1254],[0,399,823,1254]],y:[0,316,606,925,1254]}
};
// Saddle displacement from the original rider anchors, in game pixels facing
// right. Dragon combat cells 625–631 cover idle, fireball and fire breath.
const dragonSeatOffsets=[
  [0,0],[-2,4],[-1,-1],[1,-7],[-4,-7],[-2,-3],[-4,-11]
];
// Far legs in ax-rider.webp, in sheet pixels. Trace the near knee, boot and
// weapon where they cross the far leg.
const axRiderSheet=23;
const farLegs={
  278:'M177 199 L213 212 Q222 230 245 233 L262 239 Q275 239 275 227 Q275 218 263 218 L254 222 L258 207 L273 197 L278 182 L315 182 V343 H185 Z',
  280:'M897 192 Q929 219 895 246 L886 263 H940 V195 L904 199 Z',
  281:'M1301 190 C1346 242 1316 242 1303 272 H1360 V182 Z',
  282:'M170 560 C198 584 208 598 177 621 H220 V555 Z',
  283:'M566 547 L560 567 C579 581 582 600 560 618 L552 630 L551 637 L534 657 L529 674 L535 685 L550 705 H638 V546 H589 Q578 552 566 547 Z',
  284:'M815 531 Q813 582 868 578 L884 584 L871 716 H784 V533 Z',
  285:'M1306 602 C1334 629 1341 639 1351 669 L1354 688 H1394 V598 L1330 591 Z',
  288:'M899 919 L889 949 L926 1081 H1046 V909 L993 922 L968 914 L987 955 Q977 967 948 956 L920 948 L922 927 Z'
};
const atlases=[];
export function measurePoses(images){
  const scratch=document.createElement('canvas');
  images.forEach((image,index)=>{
    const canvas=index===21?document.createElement('canvas'):scratch;
    const ctx=canvas.getContext('2d',{willReadFrequently:true});
    const [columns,rows]=grids[index];
    const cells=[];
    const width=canvas.width=image.width, height=canvas.height=image.height;
    ctx.drawImage(image,0,0);
    if(index===21){
      // The fox's blade reaches over the next pose's tail. Separate the two
      // silhouettes in the gutter before measuring or sharpening either.
      ctx.clearRect(1034,394,224,100);
      ctx.clearRect(1066,253,192,141);
      ctx.drawImage(image,1034,394,224,100,1060,394,224,100);
      ctx.drawImage(image,1066,253,192,141,1092,253,192,141);
      image=canvas;
    }
    const pixels=ctx.getImageData(0,0,width,height).data;
    for(let row=0;row<rows;row++){
      for(let col=0;col<columns;col++){
        const edges=cuts[index]?.x[row];
        const x0=edges?edges[col]:Math.floor(col*width/columns),x1=edges?edges[col+1]:Math.floor((col+1)*width/columns);
        const top=cuts[index]?.y;
        const y0=top?top[row]:Math.floor(row*height/rows),y1=top?top[row+1]:Math.floor((row+1)*height/rows);
        let l=x1,t=y1,r=x0,b=y0;
        for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){
          if(pixels[(y*width+x)*4+3]<128)continue;
          l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);
        }
        // Find separate contact patches along the lowest edge of each boot.
        const contacts=[];
        for(let x=l;x<=r;x++){
          for(let y=b;y>=b-(b-t)*.045;y--){
            if(pixels[(y*width+x)*4+3]<160)continue;
            const last=contacts.at(-1);
            if(last && x-last.right<=3)last.right=x;
            else contacts.push({left:x,right:x});
            break;
          }
        }
        const cell={x:l,y:t,w:r-l+1,h:b-t+1,contacts};
        const riderFrame=278+cells.length;
        const leg=index===axRiderSheet && farLegs[riderFrame];
        if(leg){
          // In the seated profile the saddle hides the entire far leg, even
          // when a breathing dragon lifts its belly or the chicken turns.
          if(riderFrame!==283)cell.behind=new Path2D(leg);
          cell.inFront=new Path2D(leg);
          cell.inFront.rect(0,0,width,height);
        }
        cells.push(cell);
      }
    }
    atlases[index]={image,columns,cells};
  });
}

// Small frames (especially distant riders and attacks) can be enlarged several
// times on a high-density screen. Cache a sharper 2x copy on first use. Never
// sample adjacent cells or pull transparent black into a face or a weapon.
const enlarged=new Map();
let cachedPixels=0;
const pixelBudget=4*1024*1024;
function sharpen(image,src){
  if(enlarged.has(src)){
    const copy=enlarged.get(src);
    enlarged.delete(src);enlarged.set(src,copy);
    return copy;
  }
  const copy=document.createElement('canvas');
  const w=copy.width=src.w*2,h=copy.height=src.h*2;
  const brush=copy.getContext('2d',{willReadFrequently:true});
  brush.imageSmoothingQuality='high';
  brush.drawImage(image,src.x,src.y,src.w,src.h,0,0,w,h);
  const frame=brush.getImageData(0,0,w,h), result=frame.data;
  const p=result.slice(), stride=w*8;
  for(let y=2;y<h-2;y++){
    for(let x=2,i=(y*w+2)*4;x<w-2;x++,i+=4){
      if(p[i+3]<32)continue;
      const alpha=i+3;
      const a=p[alpha-8],b=p[alpha+8],c=p[alpha-stride],d=p[alpha+stride];
      const weight=a+b+c+d;
      if(!weight)continue;
      result[alpha]+=Math.max(-18,Math.min(18,(p[alpha]-weight/4)*.45));
      for(let j=i;j<i+3;j++){
        const blur=(p[j-8]*a+p[j+8]*b+p[j-stride]*c+p[j+stride]*d)/weight;
        result[j]+=Math.max(-25,Math.min(25,(p[j]-blur)*.68));
      }
    }
  }
  brush.putImageData(frame,0,0);
  enlarged.set(src,copy);
  cachedPixels+=w*h;
  while(cachedPixels>pixelBudget){
    const [old,canvas]=enlarged.entries().next().value;
    cachedPixels-=canvas.width*canvas.height;
    enlarged.delete(old);
  }
  return copy;
}

const reducedMotion=matchMedia('(prefers-reduced-motion: reduce)');
// Shoulder and belt heights within each guard pose, including raised weapons.
const heroTorso=[[.36,.54],[.28,.49],[.43,.68]];
const seatedTorso=[.29,.49],standingTorso=[.3,.55];

function breathe(ctx,image,left,top,width,height,x,y,w,h,lift,torso,sy){
  // Keep the head and shoulders rigid. Expand just the rib cage down to
  // the fixed belt line. Join the three sections on device pixel boundaries.
  const shoulders=Math.round((h*torso[0]-lift)*sy)/sy;
  const belt=Math.round(h*torso[1]*sy)/sy;
  const chestTop=(shoulders+lift)*height/h,waist=belt*height/h;
  ctx.drawImage(image,left,top,width,chestTop,x,y-lift,w,shoulders+lift);
  ctx.drawImage(image,left,top+chestTop,width,waist-chestTop,x,y+shoulders,w,belt-shoulders);
  // Cropping the source here can change the browser's downsampling of the
  // boots. Clip the original full pose instead to preserve every pixel below.
  ctx.beginPath();
  ctx.rect(x,y+belt,w,h-belt);
  ctx.clip();
  ctx.drawImage(image,left,top,width,height,x,y,w,h);
}

export function drawActors(ctx,v,width,heap){
  const mask=v[71]>>>0;
  const sx=ctx.canvas.width/width,sy=ctx.canvas.height/224;
  for(let n=1;n<=v[70];n++){
    // The renderer emits a mount and its rider consecutively. Reuse the rider's
    // depth index on both passes so foreground scenery clips both legs equally.
    const j=72+(n-1)*10;
    const sheet=v[j],next=n<v[70]?v[j+10]:-1;
    if((next===axRiderSheet || next===9) && (sheet===8 || sheet===22 || sheet===24 || sheet===25)){
      const rider=atlases[next],cell=rider.cells[v[j+11]*rider.columns+v[j+12]];
      const seat=sheet===25 && dragonSeatOffsets[v[j+1]*atlases[sheet].columns+v[j+2]];
      const dx=seat?seat[0]*v[j+7]:0,dy=seat?seat[1]:0;
      if(cell.behind)drawPose(n+1,cell.behind,dx,dy);
      drawPose(n);
      n++;
      drawPose(n,cell.inFront,dx,dy);
    }else drawPose(n);
  }

  function drawPose(n,clip,offsetX=0,offsetY=0){
    const j=72+(n-1)*10;
    const sheet=v[j],row=v[j+1],col=v[j+2],dir=v[j+7];
    const atlas=atlases[sheet];
    const src=atlas?.cells[row*atlas.columns+col];
    const x=v[j+3]+v[j+5]/2+offsetX, y=v[j+4]+offsetY, flags=v[j+9];
    // Limit horizontal distortion when the painted weapon differs from the original.
    const actor=src && (sheet<17 || sheet>=19);
    const natural=actor && sheet!==19?src.w*v[j+6]/src.h:v[j+5];
    // Fit a fallen figure inside its projected frame, keeping the bottom on the floor.
    // Effect entries use the flags field for a pointer.
    const prone=actor && (flags&32);
    const w=prone?Math.min(natural,v[j+5]):Math.min(natural*1.14,Math.max(natural*.88,v[j+5]));
    const h=prone?w*src.h/src.w:v[j+6];
    if(x+w/2<=0 || x-w/2>=width)return;
    const seated=sheet===axRiderSheet || sheet===9;
    const breath=(v[j+8]>>>8)&255;
    const lift=breath && !reducedMotion.matches ? h*(seated ? .014 : .021)*breath/255 : 0;
    ctx.save();
    // Clip only where a later arcade draw crossed this actor. Combine adjacent
    // pixels into spans so a wall or a speech box costs one path segment per row.
    const left=Math.max(0,Math.floor(x-w/2)),right=Math.min(width,Math.ceil(x+w/2));
    let cut=false;
    for(let py=Math.max(0,Math.floor(y-h-lift));py<Math.min(224,y+3);py++){
      const line=mask+py*width;
      for(let px=left;px<right;px++){
        if(heap[line+px]<n)continue;
        if(!cut){ctx.beginPath();ctx.rect(0,0,width,224);cut=true}
        const start=px;
        while(px<right && heap[line+px]>=n)px++;
        ctx.rect(start,py,px-start,1);
      }
    }
    if(cut)ctx.clip('evenodd');
    ctx.globalAlpha=(v[j+8]&255)/255;
    if(sheet===20 && flags>>>16)shockwave(ctx,x-(col===3?dir*12:0),y,(flags>>>16)-1,v[16],v[17]);
    ctx.translate(x,y);
    ctx.scale(dir,1);
    if(sheet<0){
      if(sheet===-3 || (sheet===-1 && row===517)){
        ctx.scale(w/8,h/9);
        bottle(ctx,0,-3.3);
      }else{
        drawEffect(ctx,heap,flags>>>0,sheet,row,col,w,h,v[39]);
        if(sheet===-2){
          const flame=atlases[17],cell=flame.cells[11+(Math.floor(v[39]/5)%4)];
          ctx.drawImage(flame.image,cell.x,cell.y,cell.w,cell.h,-w*.46,-h*1.35,w*.92,h*1.1);
        }
      }
      ctx.restore();
      return;
    }
    // Fallen bodies already have a terrain-clipped shadow. Their lower edge is not a boot.
    if((flags&2) && !prone && h>12){
      for(const foot of src.contacts){
        const span=(foot.right-foot.left+1)*w/src.w;
        if(span<2.5)continue;
        ctx.save();
        ctx.translate(((foot.left+foot.right)/2-src.x)*w/src.w-w/2,-.25);
        ctx.scale(span*.82+1,2.4);
        const shade=ctx.createRadialGradient(0,0,0,0,0,1);
        shade.addColorStop(0,'rgba(9,4,11,.64)');
        shade.addColorStop(1,'rgba(9,4,11,0)');
        ctx.fillStyle=shade;
        ctx.fillRect(-1,-1,2,2);
        ctx.restore();
      }
    }
    const stone=((flags>>>8)&255)/255,palette=sheet===20?0:flags>>>16;
    const filters=[];
    if(palette===0x44)filters.push('hue-rotate(148deg) saturate(1.7)');
    if(palette===0x3c)filters.push('hue-rotate(-94deg)');
    if(palette===0x88 || palette===0x70)filters.push('sepia(.65) saturate(1.65)');
    if(palette===0x6f)filters.push('grayscale(.8) brightness(.77)');
    if(flags&8)filters.push('sepia(.24) brightness(.86)');
    if(stone)filters.push('grayscale('+stone+') sepia('+stone*.28+') brightness('+(1-.19*stone)+')');
    if(flags&4)filters.push('sepia(1) saturate(3) hue-rotate(-38deg) brightness('+(1.45+.32*Math.sin(v[39]*.42))+')');
    else if(flags&1)filters.push('brightness(1.6)');
    if(filters.length)ctx.filter=filters.join(' ');
    if(flags&16){ctx.translate(0,-h);ctx.scale(1,-1)}
    if(actor){
      // Round the destination rectangle in device pixels. Keep the same
      // sampling phase as the character walks, even at non-integer zoom.
      const dx=(Math.round((x-dir*w/2)*sx)/sx-x)*dir;
      const dw=Math.round(w*sx)/sx,dh=Math.round(h*sy)/sy;
      const dy=flags&16 ? y-h-Math.round(y*sy)/sy : Math.round(y*sy)/sy-y-dh;
      if(clip){
        // Use the same snapped rectangle and mirroring as the painted pose.
        const transform=ctx.getTransform();
        ctx.translate(dx,dy);
        ctx.scale(dw/src.w,dh/src.h);
        ctx.translate(-src.x,-src.y);
        ctx.clip(clip,'evenodd');
        ctx.setTransform(transform);
      }
      ctx.imageSmoothingQuality='high';
      const enlargedPose=w*sx>src.w*1.1 || h*sy>src.h*1.1 ? sharpen(atlas.image,src) : null;
      if(lift){
        const torso=seated?seatedTorso:sheet===0?heroTorso[row]:standingTorso;
        const image=enlargedPose || atlas.image;
        breathe(ctx,image,enlargedPose?0:src.x,enlargedPose?0:src.y,
          enlargedPose?image.width:src.w,enlargedPose?image.height:src.h,dx,dy,dw,dh,lift,torso,sy);
      }else if(enlargedPose)ctx.drawImage(enlargedPose,dx,dy,dw,dh);
      else ctx.drawImage(atlas.image,src.x,src.y,src.w,src.h,dx,dy,dw,dh);
    }else ctx.drawImage(atlas.image,src.x,src.y,src.w,src.h,-w/2,-h,w,h);
    ctx.restore();
  }
}

const gilding=['#fffac5','#ffd872','#cb7928','#73340d','#ffcb5b'];
const blue=['#ccffff','#55dfff','#2886ff','#154bc4','#071d70','#427bff'];
const faces=[[201,2,225],[790,9,231],[1448,123,271]];
function gradient(ctx,y,h,colors){
  const paint=ctx.createLinearGradient(0,y,0,y+h);
  colors.forEach((c,i)=>paint.addColorStop(i/(colors.length-1),c));
  return paint;
}
function metal(ctx,x,y,w,h,cut,fill){
  ctx.beginPath();
  ctx.moveTo(x+cut,y);ctx.lineTo(x+w-cut,y);ctx.lineTo(x+w,y+cut);
  ctx.lineTo(x+w,y+h-cut);ctx.lineTo(x+w-cut,y+h);ctx.lineTo(x+cut,y+h);
  ctx.lineTo(x,y+h-cut);ctx.lineTo(x,y+cut);ctx.closePath();
  ctx.fillStyle=fill;ctx.fill();
}
function inset(ctx,x,y,w,h){
  metal(ctx,x-.7,y-.6,w+1.4,h+1.7,1.8,'#190e0c');
  metal(ctx,x,y,w,h,1.5,gradient(ctx,y,h,gilding));
  metal(ctx,x+.8,y+.8,w-1.6,h-1.6,1,'#130d16');
}
function type(ctx,word,x,y,size,colors=gilding){
  ctx.font='900 '+size+'px Georgia,serif';
  ctx.textBaseline='alphabetic';
  ctx.lineJoin='round';
  ctx.lineWidth=size*.19;
  ctx.strokeStyle='#190c08';
  ctx.strokeText(word,x,y+.55);
  ctx.strokeText(word,x,y);
  ctx.fillStyle=gradient(ctx,y-size*.72,size*.78,colors);
  ctx.fillText(word,x,y);
}
function bottle(ctx,x,y){
  ctx.save();
  ctx.translate(x,y);
  ctx.fillStyle='#061d54';
  ctx.beginPath();ctx.arc(0,0,3.55,0,Math.PI*2);ctx.fill();
  const glass=ctx.createRadialGradient(-1.3,-1.7,.1,0,0,3.3);
  ['#fff','#7eeaff','#0377ff','#002388','#51c7ff'].forEach((c,i)=>glass.addColorStop(i/4,c));
  ctx.beginPath();ctx.arc(0,0,3.1,0,Math.PI*2);ctx.fillStyle=glass;ctx.fill();
  ctx.fillStyle='#b9eeff';ctx.fillRect(-1.2,-4,2.4,1.9);
  ctx.fillStyle='#ed9b37';ctx.fillRect(-1,-5.7,2,1.3);
  ctx.fillStyle='#ffefa5';ctx.fillRect(-1.8,-4.8,3.6,.9);
  ctx.restore();
}
function meter(ctx,v,j,index){
  const x=v[j+3],levels=v[j+4],potions=v[j+2];
  const capacity=v[j+3+levels];
  type(ctx,(v[38]>1?'P'+(index+1)+' ':'')+'MAGIC',x,10,11,['#fff4d5','#ffa190','#ff544a','#c41319','#ffb381']);
  inset(ctx,x,12,capacity*10+1,19);
  const ruby=gradient(ctx,13,17,['#fd8471','#c81c25','#840216','#430819','#9f0e12']);
  const empty=gradient(ctx,13,17,['#350914','#651320','#47101a','#2e060c']);
  for(let tier=0;tier<levels;tier++){
    const start=tier?v[j+4+tier]:1, end=tier+1===levels?capacity+1:v[j+5+tier];
    const left=x+1+10*(start-1),w=10*(end-start)-1;
    ctx.fillStyle=potions>=start?ruby:empty;
    ctx.fillRect(left,13,w,17);
    if(potions>=start){
      ctx.fillStyle='rgba(255,111,56,'+(.11+.09*Math.sin(v[39]*Math.PI/30))+')';
      ctx.fillRect(left,13,w,17);
    }
    if(tier){
      ctx.fillStyle=gradient(ctx,12,19,gilding);
      ctx.fillRect(left-1,12,1,19);
    }
    type(ctx,String(tier+1),left+1.3,20,8.5);
  }
  for(let i=0;i<potions;i++)bottle(ctx,x+5.5+i*10,26);
}
function health(ctx,v,j,index,width,portraits,gear){
  const count=v[38],slots=v[37];
  const offset=count===3?(index*2+1)*width/6-92:index===0?0:width-168;
  const start=offset+128-slots*24;
  drawEquipment(ctx,gear,index,v[j],start+slots*12,type);
  if(count>1)type(ctx,'P'+(index+1),start-14,211,9);
  for(let bar=0;bar<slots;bar++){
    const x=start+bar*24, filled=Math.min(1,Math.max(0,v[j+1]/100-bar));
    inset(ctx,x,204,22,8);
    if(filled>0)metal(ctx,x+1.2,205.2,19.6*filled,5.6,Math.min(.8,filled*9),gradient(ctx,205.2,5.6,blue));
  }
  const unlimited=count===1 && v[36]===-1;
  if(count===1)type(ctx,unlimited?'∞':String(v[36]),offset+128,213,15);
  const cx=offset+(unlimited?154:147);
  const [sx,sy,sz]=faces[v[j]];
  ctx.save();
  ctx.translate(cx,208);
  for(const [r,color] of [[10,'#1a0d0b'],[9.4,gradient(ctx,-9,18,gilding)],[8.4,'#29191d']]){
    ctx.beginPath();ctx.arc(0,0,r,0,Math.PI*2);ctx.fillStyle=color;ctx.fill();
  }
  ctx.clip();
  ctx.drawImage(portraits,sx,sy,sz,sz,-8.6,-8.6,17.2,17.2);
  ctx.restore();
}
export const goSword=new Image();
goSword.src=new URL('./go.svg',import.meta.url);

export function drawPrompts(ctx,view,j,width,gear){
  if(view[j])ctx.drawImage(goSword,width-72,48,64,36);
  const end=view[j+1],paused=view[j+2],saved=view[j+3];
  if(!end && !paused && !saved)return;
  ctx.save();
  ctx.textAlign='center';
  if(end && !paused){
    ctx.globalAlpha=Math.abs(end)/255;
    type(ctx,end<0?'GAME OVER':'STAGE CLEAR',width/2,105,14);
  }
  if(paused && (!gear || !drawLoadouts(ctx,view,gear,width,type,inset)))type(ctx,'PAUSE',width/2,117,14);
  if(saved){
    ctx.globalAlpha=saved/255;
    type(ctx,'SAVED',width/2,48,10);
  }
  ctx.restore();
}

// Draw after the fighters so another sprite cannot obscure a damaged enemy's bar.
// Reuse the placement buffer for the renderer's maximum of 128 poses.
const barPositions=new Float32Array(128*2);
function enemyBars(ctx,v,width){
  const opacity=ctx.globalAlpha;
  let used=0;
  for(let i=v[70]-1;i>=0;i--){
    const j=72+i*10,packed=v[j+8],health=(packed>>>16)&255;
    if(!health)continue;
    const center=v[j+3]+v[j+5]/2,feet=v[j+4];
    if(center<0 || center>=width || feet<8 || feet-v[j+6]>=224)continue;
    const x=Math.max(2,Math.min(width-30,center-14));
    let y=Math.max(2,feet-v[j+6]-9);
    // Keep the closest fighter's bar in place and stack overlapping ones above it.
    for(let k=0;k<used;){
      if(Math.abs(x-barPositions[k])<30 && Math.abs(y-barPositions[k+1])<7){
        y=barPositions[k+1]-7;
        k=0;
      }else k+=2;
    }
    if(y<2)continue;
    barPositions[used++]=x;
    barPositions[used++]=y;
    ctx.globalAlpha=opacity*(v[14]/255)*(health===255 ? .86 : 1);
    inset(ctx,x,y,28,4.6);
    const fill=Math.max(.65,25.6*health/255),trail=25.6*(packed>>>24)/255;
    if(trail>fill)metal(ctx,x+1.2,y+1.1,trail,2.4,.45,'#ffde87');
    metal(ctx,x+1.2,y+1.1,fill,2.4,Math.min(.45,fill/2),
      gradient(ctx,y+1.1,2.4,['#ffbea0','#ff4835','#b00818','#690715']));
  }
  ctx.globalAlpha=opacity;
}

export function drawHud(ctx,portraits,v,width,gear){
  ctx.save();
  ctx.globalAlpha=v[34]/255;
  enemyBars(ctx,v,width);
  type(ctx,'STAGE '+v[35],15,24,13.5);
  if(v[15]>0){
    ctx.save();
    ctx.textAlign='center';
    type(ctx,v[35]===17?'VEYRA THE STORMCALLER':v[35]===21?'AUREL THE HOLLOW KING':'FORGE BULL',width/2,40,7);
    inset(ctx,width/2-49,42,98,5);
    const length=96*v[15]/1000;
    metal(ctx,width/2-48,43,length,3,Math.min(.7,length/2),
      gradient(ctx,43,3,['#fff0ac','#ff6621','#980e08']));
    ctx.restore();
  }
  if(v[38]===3)type(ctx,'LIVES '+v[36],16,11,9);
  if(v[38]===2)type(ctx,'LIVES '+v[36],width/2-18,211,9);
  for(let i=0;i<v[38];i++){
    const j=40+10*i;
    meter(ctx,v,j,i);
    health(ctx,v,j,i,width,portraits,gear);
  }
  ctx.restore();
}
