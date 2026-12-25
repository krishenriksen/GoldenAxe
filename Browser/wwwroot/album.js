// Each original battle owns one print. Copy just the winning crop, before
// drawing the HUD. Layer densities can differ and change during a campaign.
const prints=[];
const density=8;
function surface(w,h){
  const canvas=document.createElement('canvas');
  canvas.width=w*density;
  canvas.height=h*density;
  return canvas.getContext('2d',{alpha:false});
}

export function collectPhoto(data,width,background,action,detail){
  const slot=data[0];
  if(slot<0)prints.length=0;
  if(slot<=0)return;
  const [x,y,w,h]=data.subarray(2,6);
  const photo=prints[slot-1]??=surface(92,68);
  photo.imageSmoothingQuality='high';
  for(const {canvas} of [background,action,detail]){
    const sx=canvas.width/width,sy=canvas.height/224;
    photo.drawImage(canvas,x*sx,y*sy,w*sx,h*sy,0,0,photo.canvas.width,photo.canvas.height);
  }
}

// A warm paper edge, a recessed image window and a foil detail on the wide margin.
function stationery(){
  const ctx=surface(100,86);
  ctx.scale(density,density);
  const paper=ctx.createLinearGradient(0,0,60,100);
  paper.addColorStop(0,'#fffdf1');paper.addColorStop(.55,'#f9f2dc');paper.addColorStop(1,'#e1cfaa');
  ctx.fillStyle=paper;ctx.fillRect(0,0,100,86);
  ctx.strokeStyle='#ae8a55';ctx.lineWidth=.25;ctx.strokeRect(.65,.65,98.7,84.7);
  ctx.strokeStyle='#68421f';ctx.lineWidth=.65;ctx.strokeRect(4,4,92,68);
  ctx.translate(50,79);
  const gold=ctx.createLinearGradient(0,-2,0,2);
  gold.addColorStop(0,'#664324');gold.addColorStop(.47,'#d59d48');gold.addColorStop(1,'#764517');
  ctx.fillStyle=gold;
  ctx.fill(new Path2D('M-42 0 L-7 -.25 Q-3 -.35 0 -2.2 Q3 -.35 7 -.25 L42 0 7 .25 Q3 .35 0 2.2 Q-3 .35 -7 .25 Z'));
  ctx.fillStyle='#8c3219';ctx.rotate(Math.PI/4);ctx.fillRect(-.65,-.65,1.3,1.3);
  return ctx.canvas;
}

let border;
export function drawAlbum(ctx,data,width){
  let count=0;
  for(const photo of prints){
    if(!photo)continue; // A checkpoint can begin partway through the adventure.
    const age=data[1]/1000-6-count*7;
    if(age<0)break;
    const j=3+count++*3,drop=Math.max(0,1-age/.65)**2;
    ctx.save();
    ctx.translate((width-320)/2+data[j]+28*drop,data[j+1]-250*drop);
    ctx.rotate(data[j+2]/10000+drop*.18);
    ctx.imageSmoothingQuality='high';
    ctx.save();
    const scale=ctx.canvas.width/width;
    ctx.shadowColor='rgba(20,9,2,.65)';
    ctx.shadowBlur=2.2*scale;
    ctx.shadowOffsetX=scale;ctx.shadowOffsetY=2*scale;
    border??=stationery();
    ctx.drawImage(border,-50,-44,100,86);
    ctx.restore();
    // The print develops from monochrome to full color on the game clock.
    if(age<3.1)ctx.filter='grayscale('+Math.min(1,(3.1-age)/2.6)+')';
    ctx.drawImage(photo.canvas,-46,-40,92,68);
    ctx.restore();
  }
}
