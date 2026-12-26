// The same cached metalwork is used for floor pickups, blocks and the HUD.
// Slot order follows GearSlot. Gilius uses the axe for his weapon slot.
const tiers=[
  null,
  {name:'STEEL',edge:'#e0f6ff',mid:'#78a4c4',dark:'#294165',gem:'#58efff'},
  {name:'EMBER',edge:'#fff3ae',mid:'#f39135',dark:'#8d301c',gem:'#ff7042'},
  {name:'SUN',edge:'#fffcc3',mid:'#f7c74d',dark:'#955217',gem:'#d895ff'}
];
const names=['SWORD','SHIELD','ARMOR','AXE'];
const icons=new Map();
function icon(kind,level){
  const key=kind*4+level;
  if(icons.has(key))return icons.get(key);
  const c=document.createElement('canvas');
  c.width=c.height=192;
  const g=c.getContext('2d');
  g.scale(2,2);
  g.lineJoin='round';
  const {edge,mid,dark,gem}=tiers[level];
  function shine(x,y,w,h,...colors){
    const gradient=g.createLinearGradient(x,y,w,h);
    colors.forEach((value,i)=>gradient.addColorStop(i/(colors.length-1),value));
    return gradient;
  }
  const gold=shine(29,12,65,84,'#ffe491','#fffbd3','#c37318','#ffdf69','#793212');
  const steel=shine(11,10,75,77,mid,edge,'#fff',mid,dark,mid,edge);
  const enamel=shine(32,18,60,78,gem,dark,'#161329',dark);
  function paint(d,fill,line=2.8,stroke='#1c1015'){
    const path=new Path2D(d);
    if(line){g.lineWidth=line;g.strokeStyle=stroke;g.stroke(path)}
    g.fillStyle=fill;g.fill(path);
  }
  function jewel(x,y,r){
    g.save();g.translate(x,y);g.scale(r/8,r/8);
    paint('M0 -11 L9 0 0 11 -9 0Z',gold,3);
    paint('M0 -7 L5 0 0 7 -5 0Z',gem,1.8);
    paint('M0 -7 L1 0 -5 0Z','#fff',0);
    paint('M5 0 L0 7 0 0Z',dark,0);
    g.restore();
  }
  if(kind===0 || kind===3){
    g.translate(48,48);g.rotate(.75);g.translate(-48,-54);
    paint('M44 28H52V102H44Z','#592735',4);
    for(let i=72;i<100;i+=6)paint('M44 '+i+'l8 -3v3l-8 3Z',gold,0);
    paint('M41 98H55V105L48 109 41 105Z',gold);
    if(kind===0){
      paint('M48 0L57 21 54 63 48 73 42 63 39 21Z',steel,4.4);
      paint('M48 2L48 64 41 21Z',edge,0);
      paint('M48 2L55 21 48 62Z',mid,0);
      paint('M48 15L50 24 48 55 46 24Z',enamel,0);
      paint('M24 56L42 61 48 57 54 61 72 56 68 66 55 69 48 77 41 69 28 66Z',gold,3.8);
      if(level>1)paint('M32 46L46 64 50 64 64 46 60 60 48 70 36 60Z',gold);
      jewel(48,65,7);
    }else{
      paint('M48 5L54 19 48 28 42 19Z',gold);
      for(const sign of [-1,1]){
        g.save();g.translate(48,0);g.scale(sign,1);
        paint('M2 19Q18 19 21 5Q42 29 24 55Q21 39 2 38Z',steel,4);
        paint('M2 22Q14 23 21 14Q33 28 24 45Q19 35 2 34Z',enamel,1.8);
        paint('M7 25L23 22 17 27 24 33 7 30Z',gold,0);
        g.restore();
      }
      jewel(48,28,10);
    }
  }else if(kind===1){
    paint('M48 5Q67 17 85 17L81 51Q76 73 48 91Q20 73 15 51L11 17Q29 17 48 5Z',steel,5);
    paint('M48 13Q63 23 77 23L74 50Q69 69 48 82Q27 69 22 50L19 23Q33 23 48 13Z',enamel);
    paint('M48 15L48 80Q68 65 72 49L75 25Q61 24 48 15Z','#100a2066',0);
    paint('M48 16L55 39 73 30 63 48 53 53 48 75 43 53 33 48 23 30 41 39Z',gold);
    jewel(48,45,11);
    for(const x of [18,78])jewel(x,22,3);
  }else{
    paint('M14 19L32 10Q48 23 64 10L82 19 74 53 68 66 72 82 48 90 24 82 28 66 22 53Z',steel,5);
    paint('M29 12Q48 24 67 12L60 27 48 32 36 27Z',enamel);
    for(const sign of [-1,1]){
      g.save();g.translate(48,0);g.scale(sign,1);
      paint('M17 11Q39 9 44 38L29 43 12 27Z',steel,3.8);
      paint('M14 23L30 35 43 31 44 38 29 43 11 28Z',gold,2);
      paint('M0 39L22 30 24 42 15 55 0 59Z',enamel);
      paint('M0 44L21 34 15 44 0 51Z',gold,0);
      for(const y of [56,66,76])paint('M0 '+y+'l20 -8 -2 9 -18 7Z',steel,1.8);
      g.restore();
    }
    jewel(48,43,9);
    paint('M26 74L48 81 70 74 72 81 48 89 24 81Z',gold);
  }
  icons.set(key,c);
  return c;
}

function flare(ctx,x,y,r,color){
  ctx.save();ctx.translate(x,y);ctx.scale(r,r);
  ctx.beginPath();ctx.moveTo(0,-1);
  for(let i=0;i<4;i++){ctx.quadraticCurveTo(.12,-.12,1,0);ctx.rotate(Math.PI/2)}
  ctx.fillStyle=color;ctx.fill();ctx.restore();
}

export function drawLoot(ctx,v,gear){
  ctx.save();
  const opacity=v[14]/255;
  for(let i=0;i<gear[0];i++){
    const j=31+i*5,slot=gear[j],level=gear[j+1],x=gear[j+2],y=gear[j+3],age=gear[j+4];
    const kind=slot===0 && v[38]===1 && v[40]===2?3:slot;
    const t=Math.min(1,age/24),wave=Math.sin(age*.085);
    const top=y-11-40*t*(1-t)+wave*1.35;
    ctx.globalAlpha=opacity*Math.min(1,(720-age)/60);
    ctx.fillStyle='#140c11bb';
    ctx.beginPath();ctx.ellipse(x,y,11,2.4,0,0,Math.PI*2);ctx.fill();
    const glow=ctx.createRadialGradient(x,top,1,x,top,17);
    glow.addColorStop(0,tiers[level].gem);glow.addColorStop(1,tiers[level].gem+'00');
    ctx.fillStyle=glow;ctx.fillRect(x-17,top-17,34,34);
    ctx.save();ctx.translate(x,top);ctx.rotate((t-1)*Math.PI*1.5);
    ctx.drawImage(icon(kind,level),-12,-12,24,24);ctx.restore();
    flare(ctx,x+7,top-7,1.8+1.6*wave,'#fffbe1');
    flare(ctx,x-8,top+3,1.6-wave,tiers[level].edge);
  }
  for(let i=0;i<v[38];i++){
    const j=1+i*10;
    // A close kill can equip the item as soon as it lands. Keep the pickup
    // visible above its recipient even after the ground sprite disappears.
    const notice=gear[j+5],picked=gear[j+6];
    if(notice>0 && picked<60){
      const slot=notice-1,kind=slot===0 && v[40+i*10]===2?3:slot;
      const level=gear[j+slot],x=gear[j+7],y=Math.max(50,gear[j+8]-75-picked*.27);
      ctx.globalAlpha=opacity*Math.min(1,(60-picked)/20);
      ctx.drawImage(icon(kind,level),x-11,y-11,22,22);
      flare(ctx,x+9,y-6,3,tiers[level].edge);
      flare(ctx,x-9,y+3,2,'#fff');
    }
    if(!gear[j+3])continue;
    const age=gear[j+4]-gear[j+3];
    if(age>=24)continue;
    const x=gear[j+7]+gear[j+9]*15,y=gear[j+8]-29;
    ctx.globalAlpha=opacity*(1-age/24);
    ctx.drawImage(icon(1,gear[j+1]),x-14,y-14,28,28);
    flare(ctx,x+gear[j+9]*9,y-4,12-age/2,'#fffacc');
  }
  ctx.restore();
}

export function drawEquipment(ctx,gear,index,hero,center,type){
  const j=1+index*10;
  if(!(gear[j] || gear[j+1] || gear[j+2]))return;
  ctx.save();
  let x=center-7*([gear[j],gear[j+1],gear[j+2]].filter(Boolean).length-1);
  for(let slot=0;slot<3;slot++){
    const level=gear[j+slot];
    if(!level)continue;
    const kind=slot===0 && hero===2?3:slot;
    const cooling=slot===1 && gear[j+3]>0;
    ctx.fillStyle='#130e17ed';ctx.strokeStyle='#200e0a';ctx.lineWidth=1.6;
    ctx.beginPath();ctx.arc(x,195,6.1,0,Math.PI*2);ctx.fill();ctx.stroke();
    ctx.strokeStyle=cooling?'#675958':tiers[level].mid;ctx.lineWidth=.65;ctx.stroke();
    if(cooling){
      ctx.beginPath();ctx.arc(x,195,6.1,-Math.PI/2,Math.PI*(1.5-2*gear[j+3]/gear[j+4]));
      ctx.strokeStyle='#79faff';ctx.stroke();
    }
    ctx.save();
    if(cooling)ctx.globalAlpha*=.45;
    ctx.drawImage(icon(kind,level),x-5.8,189.2,11.6,11.6);
    ctx.restore();
    if(level>1)type(ctx,level===3?'III':'II',x+2,201,4.6);
    x+=14;
  }
  const notice=gear[j+5],age=gear[j+6];
  if(notice && age<150){
    const slot=notice-1,kind=slot===0 && hero===2?3:slot;
    const label=notice<0?'+'+(-notice)+' HP':tiers[gear[j+slot]].name+' '+names[kind];
    ctx.globalAlpha*=Math.min(1,(150-age)/22);
    ctx.textAlign='center';
    type(ctx,label,center,185,7);
  }
  ctx.restore();
}

// Show the party's gear together so players can see who still needs a drop.
export function drawLoadouts(ctx,v,gear,width,type,inset){
  const count=v[38];
  let equipped=false;
  for(let i=0;i<count;i++){
    const j=1+i*10;
    if(gear[j] || gear[j+1] || gear[j+2])equipped=true;
  }
  if(!equipped)return false;
  ctx.save();
  ctx.fillStyle='#10091466';
  ctx.fillRect(0,0,width,224);
  ctx.textAlign='center';
  type(ctx,'PAUSE',width/2,64,14);
  for(let i=0;i<count;i++){
    const hero=v[40+i*10],j=1+i*10;
    const x=width/2+(i-(count-1)/2)*125;
    inset(ctx,x-59,72,118,100);
    ctx.textAlign='center';
    type(ctx,(count>1?'P'+(i+1)+'  ':'')+['AX BATTLER','TYRIS FLARE','GILIUS'][hero],x,85,8.5);
    ctx.textAlign='left';
    for(let slot=0;slot<3;slot++){
      const level=gear[j+slot],kind=slot===0 && hero===2?3:slot;
      const y=102+slot*25;
      ctx.fillStyle='#382026';ctx.fillRect(x-53,y-11,106,23);
      ctx.save();
      if(!level)ctx.globalAlpha=.4;
      ctx.drawImage(icon(kind,level || 1),x-52,y-11,22,22);
      type(ctx,(level?tiers[level].name+' ':'')+names[kind],x-26,y-1,7.3);
      const effect=!level?'Unequipped':slot===0?'+'+level+' melee damage':
        slot===1?'Block every '+gear[j+4]/60+'s':(5+10*level)+'% less damage';
      ctx.font='bold 6.7px system-ui,sans-serif';
      ctx.fillStyle=level?tiers[level].edge:'#fff';
      ctx.fillText(effect,x-26,y+7.5);
      ctx.restore();
    }
  }
  ctx.restore();
  return true;
}
