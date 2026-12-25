import {completedNorthChart} from './rift.js';

// The route is cumulative. Coordinates follow the same 8-unit ink grid as
// ArcadeParchment, including the tile-sized patches revealed under the nib.
const routes=[
  'M137 24 Q126 27 126 36 T119 53 M120 48 L119 53 124 54',
  // Turtle Village, the crossing and the landing.
  'M110 54 C95 53 91 65 103 75 M102 87 C103 73 123 67 133 81 Q137 85 137 93 '+
  'C128 104 106 102 102 87 Z M105 85 Q116 72 135 88 M103 88 Q118 102 136 92 '+
  'M102 85 C93 86 95 96 105 94 M114 99 Q101 106 110 109 Q120 113 125 101 '+
  'M132 96 Q140 90 144 94 C150 101 138 104 129 98 M141 96 h.4 M141 99 Q143 100 145 98 M112 101 Q115 103 120 102 '+
  'M110 87 l4 -4 4 4 h-7 v3 h6 v-3 M119 88 v-6 l2 -4 2 4 v6 M119 83 h4 M124 87 l3 -3 4 4 h-6 v3 h5 v-3 M117 93 v-3 h5 v4 '+
  'M130 105 C144 111 145 121 139 127 M138 123 L139 127 143 126',
  'M136 132 C134 136 127 133 130 140 S119 151 127 156 Q135 159 128 166 M128 162 L128 166 132 164',
  // The eagle carries the party west and then north up the mountains.
  'M125 169 Q110 176 81 171 M79 168 Q74 165 69 165 Q72 161 82 158 L75 158 L82 154 L73 155 '+
  'L78 151 Q64 152 57 161 Q48 157 45 166 Q38 168 33 177 L38 175 L34 181 L40 178 L36 185 '+
  'L43 181 L40 188 Q54 168 63 171 Q71 174 75 171 L70 169 Z M48 164 h.5 M52 165 Q62 162 71 156 '+
  'M50 159 C26 150 27 106 52 84 M46 85 L52 84 51 90',
  // Fin
  'M48 54 C55 58 61 46 53 49 C47 50 47 56 53 56 M53 50 Q61 51 71 49 '+
  'M64 50 C54 59 53 77 43 73 Q39 71 43 69 M50 62 Q56 59 62 60 '+
  'M62 64 Q54 79 65 70 L72 62 L67 73 C80 55 77 65 74 71 Q73 76 79 70 M64 60 l1 -1'
].map(d=>new Path2D(d));

function ink(ctx,area,count,total,tiles,first=0){
  ctx.lineJoin=ctx.lineCap='round';
  for(let i=first;i<=area;i++){
    ctx.save();
    if(i===area && count<total){
      ctx.beginPath();
      for(let j=0;j<count*2;j+=2)ctx.rect(tiles[j]-1,tiles[j+1]-1,10,10);
      ctx.clip();
    }
    const weight=i===1 || i===3 ? .78 : 1.1;
    ctx.strokeStyle='#ffdea2bc';ctx.lineWidth=weight+1;ctx.stroke(routes[i]);
    ctx.strokeStyle='#740e08';ctx.lineWidth=weight+.22;ctx.stroke(routes[i]);
    ctx.strokeStyle='#c22010';ctx.lineWidth=weight*.76;ctx.stroke(routes[i]);
    ctx.restore();
  }
}

function feather(ctx,x,y){
  ctx.save();
  ctx.translate(x+3,y+61);
  // Keep the tip on the route and tilt the plume away from the narration.
  ctx.rotate(Math.min(.77,Math.max(.18,(156-x)/80)));
  const blade=new Path2D('M0 -7 Q-9 -18 -8 -34 L-5 -39 -8 -37 Q-8 -50 -3 -59 L-1 -63 -3 -62 Q-2 -74 0 -81 Q7 -70 8 -52 L5 -54 8 -49 Q9 -26 5 -19 L4 -24 Q4 -14 0 -7');
  ctx.shadowColor='#220f03aa';
  ctx.shadowBlur=6;ctx.shadowOffsetX=4;ctx.shadowOffsetY=6;
  const g=ctx.createLinearGradient(-8,0,8,0);
  ['#543420','#b78647','#f7deb0','#9d713b','#ffefc0'].forEach((c,i)=>g.addColorStop(i/4,c));
  ctx.fillStyle=g;ctx.fill(blade);
  ctx.shadowColor='transparent';
  ctx.lineWidth=.4;ctx.strokeStyle='#613818';ctx.stroke(blade);
  ctx.save();ctx.clip(blade);
  for(let i=9;i<76;i+=1.3){
    ctx.strokeStyle=i%3>1.5?'#512c1377':'#fff4c877';
    ctx.beginPath();ctx.moveTo(-9,-i-11);ctx.lineTo(0,-i);ctx.lineTo(9,-i-12);ctx.stroke();
  }
  ctx.restore();
  ctx.beginPath();ctx.moveTo(0,0);ctx.lineTo(-.95,-14);ctx.lineTo(0,-78);ctx.lineTo(.95,-14);
  ctx.fillStyle='#ffedb9';ctx.fill();
  ctx.fillStyle='#831e0d';ctx.fillRect(-.35,-2,.7,2);
  ctx.restore();
}

// The tile font assigned several punctuation marks to extended character slots.
function typeset(s){
  return s.trimStart().replaceAll('Ž','’').replaceAll('ž','”').replace(/\s*ſ/g,' “')
    .replace('=', ' ').replace(/,(?=\S)/g,', ');
}
function flourish(ctx,y){
  const g=ctx.createLinearGradient(166,0,311,0);
  g.addColorStop(0,'#a8662000');g.addColorStop(.5,'#ffdb85');g.addColorStop(1,'#a8662000');
  ctx.save();
  ctx.fillStyle=g;ctx.fillRect(166,y-.23,145,.46);
  ctx.translate(238,y);
  ctx.fillStyle='#e7ae54';
  ctx.fill(new Path2D('M-13 0 Q-6 0 -3 -1 L0 -3 3 -1 Q6 0 13 0 Q6 0 3 1 L0 3 -3 1 Q-6 0 -13 0'));
  ctx.fillStyle='#8b280f';ctx.rotate(Math.PI/4);ctx.fillRect(-1,-1,2,2);
  ctx.restore();
}

function story(ctx,v){
  // After the card header and seven map fields come variable-length lines,
  // then the pairs of revealed tile coordinates.
  let j=10,paragraphs=0;
  ctx.font='bold 11px Georgia, serif';
  ctx.textBaseline='alphabetic';
  const lines=[];
  let widest=0;
  for(let i=0;i<v[9];i++){
    const y=v[j++],visible=v[j++],length=v[j++];
    const text=String.fromCharCode(...v.subarray(j,j+length));
    j+=length;
    if(i && text.startsWith(' '))paragraphs++;
    widest=Math.max(widest,ctx.measureText(typeset(text)).width);
    lines.push({text:typeset(text.slice(0,visible)),y:y+(v[9]===1?3:27)+paragraphs*6});
  }
  const scale=Math.min(1,143/widest);
  flourish(ctx,lines[0].y-19);
  flourish(ctx,lines.at(-1).y+13);
  ctx.save();ctx.translate(167,0);ctx.scale(scale,1);
  for(const {text,y} of lines){
    const fill=ctx.createLinearGradient(0,y-9,0,y+1);
    fill.addColorStop(0,'#fcfaff');fill.addColorStop(.48,'#d0defe');fill.addColorStop(1,'#879ad6');
    ctx.fillStyle='#26386b';ctx.fillText(text,0,y+.55);
    ctx.fillStyle=fill;ctx.fillText(text,0,y);
  }
  ctx.restore();
  return j;
}

function victoryParty(ctx,sheet,party,tick){
  ctx.save();
  ctx.globalAlpha=Math.max(0,Math.min(1,(tick-108)/45));
  ctx.translate(238,135);
  const light=ctx.createRadialGradient(0,0,4,0,0,69);
  light.addColorStop(0,'#e3a34c');light.addColorStop(.52,'#703412');light.addColorStop(1,'#29150800');
  ctx.fillStyle=light;ctx.fillRect(-70,-70,140,140);
  const sw=sheet.width/3;
  for(let i=party.length-1;i>=0;i--){
    const x=party.length===3?[0,-42,42][i]:party.length===2?(i?29:-29):0;
    const h=party.length===3?(i?78:90):98;
    const w=h*sw/sheet.height, y=party.length===3 && i?39:45;
    ctx.save();
    ctx.translate(x,y-2);
    ctx.scale(w*.42,4);
    const shadow=ctx.createRadialGradient(0,0,0,0,0,1);
    shadow.addColorStop(0,'#120803e6');shadow.addColorStop(1,'#12080300');
    ctx.fillStyle=shadow;ctx.fillRect(-1,-1,2,2);
    ctx.restore();
    ctx.drawImage(sheet,party[i]*sw,0,sw,sheet.height,x-w/2,y-h,w,h);
  }
  ctx.textAlign='center';
  ctx.font='bold 8px Georgia, serif';
  ctx.fillStyle='#ffdc8c';
  ctx.fillText('ALL 21 STAGES CLEARED',0,62);
  ctx.restore();
}

export function parchment(ctx,paper,v,width,northChart,figures){
  ctx.save();
  ctx.setTransform(ctx.canvas.width/width,0,0,ctx.canvas.height/224,0,0);
  ctx.fillStyle='#000';ctx.fillRect(0,0,width,224);
  ctx.translate((width-320)/2,0);
  const margin=v[4];
  ctx.beginPath();ctx.rect(margin,margin,320-2*margin,224-2*margin);ctx.clip();
  ctx.imageSmoothingQuality='high';
  const finale=v[2]===21;
  if(finale)completedNorthChart(ctx,northChart);
  else ctx.drawImage(paper,12,1,147,221);
  const offset=story(ctx,v);
  if(finale){
    // Reveal only the handwritten Fin over the completed northern route.
    const fin=routes.length-1, next=offset+2*v[7];
    ink(ctx,fin,v[7],v[8],v.subarray(offset),fin);
    victoryParty(ctx,figures,v.subarray(next+1,next+1+v[next]),v[3]);
  }else ink(ctx,v[2],v[7],v[8],v.subarray(offset));
  if(v[5]!==-100)feather(ctx,v[5],v[6]);
  ctx.restore();
}
