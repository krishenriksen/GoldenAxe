// The map and the three battlefields use the same landmarks.
const names=['Glass Strand','Thorn Vault','Cinder Foundry','The Last Tide'];
const tales=[
  ['The victory bells fall silent.','A ship drifts into port,','its deck covered in ash.','','Across the strait, reef','raiders have taken the','lighthouse. We sail at dawn.'],
  ['The keeper shows us a','trail of black glass. It runs','from the beach to a gate','buried in the old forest.','','Thorn wraiths guard it.','Watch your back.'],
  ['Beyond the gate, molten','iron spills into the sea.','','The Forge Bull raises its','fists. When the ground','glows, jump clear of','the shock wave.'],
  ['The furnace falls silent.','Rain hisses on the iron.','','From the headland we see','a single light sweep across','the water. The keeper has','lit the beacon again.']
];
const points=[[70,190],[49,167],[115,112],[91,39]];
const trails=[
  new Path2D('M70 190 Q59 191 49 167'),
  new Path2D('M49 167 C91 163 56 119 115 112'),
  new Path2D('M115 112 C98 94 53 115 63 84 S112 75 91 39')
];

export function voyage(ctx,paper,v,width){
  const page=v[2],tick=v[3],leg=Math.min(2,page);
  ctx.save();
  ctx.setTransform(ctx.canvas.width/width,0,0,ctx.canvas.height/224,0,0);
  ctx.fillStyle='#000';ctx.fillRect(0,0,width,224);
  ctx.translate((width-320)/2,0);
  ctx.imageSmoothingQuality='high';
  ctx.drawImage(paper,13,4,144,216);
  ctx.lineCap='round';
  for(let i=0;i<=leg;i++){
    const length=i===leg && page<3 ? Math.max(0,(tick-25)*.95) : 250;
    ctx.setLineDash([length,300]);
    ctx.strokeStyle='#ffe2a5';ctx.lineWidth=2.2;ctx.stroke(trails[i]);
    ctx.strokeStyle='#a71510';ctx.lineWidth=1.15;ctx.stroke(trails[i]);
  }
  ctx.setLineDash([]);
  for(let i=1;i<=leg+1;i++){
    const [x,y]=points[i];
    const current=i===leg+1;
    const r=current?3.5:2;
    if(current){
      ctx.strokeStyle='#fff0ad';ctx.lineWidth=.6;
      ctx.beginPath();ctx.arc(x,y,r+2+Math.sin(tick/14),0,Math.PI*2);ctx.stroke();
    }
    ctx.fillStyle=page===3?'#287c72':'#a41108';ctx.strokeStyle='#ffdc87';ctx.lineWidth=.85;
    ctx.beginPath();ctx.arc(x,y,r,0,Math.PI*2);ctx.fill();ctx.stroke();
  }
  const center=237;
  ctx.textAlign='center';
  ctx.font='bold 6px Georgia, serif';ctx.fillStyle='#d8a359';
  ctx.fillText(page===3?'THE END':'STAGE  '+(page+10),center,37);
  ctx.font='bold 16px Georgia, serif';
  const gold=ctx.createLinearGradient(0,45,0,59);
  gold.addColorStop(0,'#fff6ce');gold.addColorStop(.55,'#ffda80');gold.addColorStop(1,'#c87326');
  ctx.fillStyle=gold;ctx.fillText(names[page],center,57,148);
  ctx.fillStyle='#a96c2d';ctx.fillRect(178,65,118,.45);
  ctx.fillStyle='#ffdf95';ctx.fill(new Path2D('M230 65 L237 63 244 65 237 67Z'));
  ctx.font='bold 9.5px Georgia, serif';
  for(const [i,line] of tales[page].entries()){
    ctx.globalAlpha=Math.min(1,Math.max(0,(tick-20-i*13)/16));
    ctx.fillStyle='#d6e3ff';ctx.fillText(line,center,85+i*14,145);
  }
  ctx.restore();
}

export function riftAir(ctx,v){
  const stage=v[35],t=v[39],origin=v[21],width=v[23];
  ctx.save();
  ctx.translate(origin,v[22]);
  ctx.globalCompositeOperation='lighter';
  ctx.fillStyle=stage===10?'#fff1c8':stage===11?'#8cffdd':'#ff922d';
  for(let i=0;i<78;i++){
    const age=(i*83+t)%190;
    const x=(i*317)%width+Math.sin((i+t)/29)*4;
    const y=stage===10?113+(i*43)%60:stage===11?88+(i*23)%50+Math.sin((i+t)/43)*9:122-age*.6;
    ctx.globalAlpha=Math.sin(age*Math.PI/190)**3*v[14]/370;
    ctx.fillRect(x,y,stage===10?3+i%6:.65,stage===12?1.6:.52);
  }
  ctx.restore();
}

// The simulation projects one unit of depth onto three quarters of a pixel.
export function shockwave(ctx,x,y,tick,impact,radius){
  const progress=Math.min(1,tick/impact);
  ctx.save();
  ctx.translate(x,y);
  ctx.scale(1,.75);
  ctx.globalAlpha*=Math.min(1,(impact+24-tick)/20);
  ctx.beginPath();ctx.arc(0,0,radius,0,Math.PI*2);
  ctx.fillStyle='rgba(235,45,0,.17)';ctx.fill();
  ctx.strokeStyle='#ff7e2a';ctx.lineWidth=1;ctx.stroke();
  ctx.beginPath();ctx.arc(0,0,radius*progress,0,Math.PI*2);
  ctx.lineWidth=progress===1?4:1.6;
  ctx.strokeStyle='#fff7ac';ctx.stroke();
  ctx.restore();
}
