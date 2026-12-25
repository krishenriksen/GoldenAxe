// The simulation sets the arrival, camera projection and tidal motion. Shorter
// swells counter-travel along the shore, with foam shedding off their peaks.
export function drawSurf(ctx,v,width){
  const age=v[4], top=v[5], scroll=v[6], t=age/60;
  ctx.save();
  ctx.globalAlpha=v[3]/255;
  ctx.translate(0,top);
  const bottom=225-top;
  const shade=ctx.createLinearGradient(0,-6,0,9);
  shade.addColorStop(0,'#05192400');
  shade.addColorStop(.58,'#041727c0');
  shade.addColorStop(1,'#063641');
  ctx.fillStyle=shade;
  ctx.fillRect(0,-6,width,6+bottom);
  const {sin,cos}=Math;
  for(let layer=0;layer<4;layer++){
    const y=2+layer*7.7;
    if(y>bottom+4)break;
    const phase=t*(layer%2?1.46:-1.85)+layer*2.7;
    const crest=x=>{
      x-=scroll;
      return y+1.4*sin(.091*x+phase)+.85*cos(.21*x-phase)+.49*sin(.47*x+2*phase)+.22*cos(1.48*x-3*phase);
    };
    const water=ctx.createLinearGradient(0,y-1,0,y+11);
    water.addColorStop(0,layer?'#53bfbd':'#abebe1');
    water.addColorStop(.22,layer?'#268d9b':'#4cabb3');
    water.addColorStop(.53,'#125568');
    water.addColorStop(1,'#082c42');
    ctx.beginPath();ctx.moveTo(-1,bottom);
    for(let x=-1;x<=width+1;x+=.6)ctx.lineTo(x,crest(x));
    ctx.lineTo(width+1,bottom);
    ctx.fillStyle=water;ctx.fill();
    ctx.lineJoin='round';
    ctx.lineWidth=layer ? .42 : .86;
    ctx.strokeStyle=layer?'#91edec90':'#e0ffefdd';ctx.stroke();

    // Deterministic clusters of broken specular highlights and fine airborne spray.
    for(let band=0;band<3;band++){
      ctx.beginPath();
      const spacing=[1.1,2.1,3.8][band];
      for(let i=Math.floor(-scroll/spacing)-8;i*spacing+scroll<width+8;i++){
        const seed=i*73.37+layer*42.1;
        const x=i*spacing+scroll+sin(seed)*1.8+2.2*sin(phase+seed);
        const pulse=.5+.5*sin(seed*3+phase*2);
        const light=cos(i*spacing*.048+layer*.4+phase*.28);
        if(band===2 && light<.44)continue;
        const span=(.24+2.8*pulse)*(band+.48);
        const sy=crest(x)+(band?1.4+5*pulse:(sin(seed*11)-.18)*(layer ? .9 : 1.9));
        ctx.moveTo(x,sy);
        ctx.quadraticCurveTo(x+span*.43,sy+.6*sin(seed),x+span,sy+.36*cos(seed));
      }
      ctx.strokeStyle=['#e4fffaac','#84e6ef99','#ffe5a89e'][band];
      ctx.lineWidth=band===0?.46:.31;
      ctx.stroke();
    }
  }
  ctx.restore();
}
