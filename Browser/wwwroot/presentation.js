// The mask and the figures come from the same world-space renderer as the desktop game.
// Composite at display resolution so the backdrop never goes through the sprite palette.
const images = ['forest', 'realms', 'heroes'].map(name => {
  const img = new Image();
  img.src = 'art/' + name + '.jpg';
  return img;
});
export const ready = Promise.all(images.map(img => img.decode()));
const background=document.getElementById('landscape').getContext('2d',{alpha:false});
let lastPainting = '';
const $ = id => document.getElementById(id);
let raster, pixels;
const names = ['Ax Battler', 'Tyris Flare', 'Gilius Thunderhead'];
let lastHud = '', dialogue = '';

function hud(game, view) {
  const key = view.subarray(0,18).join();
  if (key !== lastHud) {
    lastHud = key;
    $('hud').hidden = view[0] <= 0 || !view[3];
    $('hud').style.opacity = view[3]/255;
    $('stage').textContent = 'Stage ' + view[2] + '   ◆   ' + view[1] + (view[1]===1?' life':' lives');
    for(let i=0;i<3;i++){
      const box = $('fighter'+i), j = 6+i*4;
      box.hidden = i>=view[0];
      if(box.hidden)continue;
      box.querySelector('i').style.backgroundPosition = view[j]*50+'% center';
      box.querySelector('b').textContent = (view[0]>1?'P'+(i+1)+' · ':'')+names[view[j]];
      box.querySelector('.health').style.width = 100*view[j+1]/view[4]+'%';
      box.querySelector('.magic').style.width = 100*view[j+2]/view[j+3]+'%';
      box.querySelector('small').textContent = view[j+2]+' / '+view[j+3];
    }
  }
  const line = view[5] ? game.Dialogue() : '';
  if(line !== dialogue){
    $('line').hidden = !line;
    $('line').textContent = dialogue = line;
  }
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
  const view=new Int32Array(runtime.Module.HEAPU8.buffer,ptr>>>0,36);
  if(view[0]<0)return false;
  hud(game,view);
  const key = view.subarray(18,34).join()+':'+background.canvas.width+':'+background.canvas.height;
  if(key!==lastPainting){
    landscape(background,view,width);
    lastPainting=key;
  }
  contours(ctx,src,width,224);
  return true;
}
function landscape(ctx,view,width){
  const height=224, scale=ctx.canvas.width/width;
  ctx.setTransform(scale,0,0,scale,0,0);
  ctx.fillStyle='#05090e';ctx.fillRect(0,0,width,height);
  for(let i=0;i<view[18];i++){
    const [art,x,y,w,h,ground,pct]=view.subarray(20+i*7,27+i*7);
    const img=images[art===0?0:1];
    const sh=Math.floor(img.height/(art===0?1:3)), sy=Math.max(0,art-1)*sh;
    const line=Math.floor(sh*pct/100);
    ctx.drawImage(img,0,sy+2,img.width,line-2,x,y,w,ground+0.25);
    ctx.drawImage(img,0,sy+line,img.width,sh-line-2,x,y+ground,w,h-ground);
  }
  if(view[19] && view[18]){
    ctx.fillStyle='rgba(4,13,38,.78)';ctx.fillRect(0,0,width,height);
  }

}
