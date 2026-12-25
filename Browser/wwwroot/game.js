import {ready,present} from './presentation.js';
const $=s=>document.querySelector(s), play=$('#play'), screenBox=$('#screen');
const ctx=$('#action').getContext('2d');
let viewWidth,resizeTimer;
function fitView(){
  if(document.body.classList.contains('home'))return;
  const {canvas}=ctx;
  const touch=$('#touch');
  const controls=$('nav').offsetHeight+$('footer').offsetHeight+
    (getComputedStyle(touch).position==='fixed'?0:touch.offsetHeight);
  const height=Math.max(1,window.innerHeight-controls-1);
  // Keep the 224-pixel vertical scale. Wider windows reveal more scenery.
  viewWidth=game.Resize(2*Math.ceil(window.innerWidth*224/height/2));
  if(canvas.width!==viewWidth*2)canvas.width=viewWidth*2;
  const scale=Math.min(5,Math.max(2,Math.ceil(window.innerWidth/viewWidth)));
  const background=$('#landscape');
  if(background.width!==viewWidth*scale || background.height!==224*scale){
    background.width=viewWidth*scale;
    background.height=224*scale;
  }
  screenBox.style.aspectRatio=viewWidth+'/224';
}
function scheduleFit(){
  clearTimeout(resizeTimer);
  resizeTimer=setTimeout(fitView,100);
}
let game, runtime, running=false, last=0, toast;
function notice(message){
  $('#notice').textContent=message;
  clearTimeout(toast); toast=setTimeout(()=>$('#notice').textContent='',3500);
}
function fail(e){
  clearInterval(heartbeat);
  socket?.close();socket=null;
  lobby.close();
  $('#coop').hidden=true;
  console.error(e); document.body.classList.add('home'); running=false; $('#cover').hidden=false;
  play.disabled=false;play.textContent='Retry';play.onclick=()=>location.reload();
  $('#notice').textContent=String(e).slice(0,160);
}
function read(k){try{return localStorage.getItem('ga.v1.'+k)||''}catch{return ''}}
function store(k,v){try{localStorage.setItem('ga.v1.'+k,v)}catch{notice('Browser storage unavailable. Saves last only this session.')}}
let ac,bus,muted=false,paused=false,track=-1,source,gain;
const clips=new Map();
function unlock(){
  if(!window.AudioContext)return;
  if(!ac){ac=new AudioContext();bus=ac.createGain();bus.connect(ac.destination);bus.gain.value=muted?0:1}
  if(!paused)ac.resume().catch(()=>{});
}
function clip(id){
  if(!clips.has(id)) clips.set(id,fetch('audio/s'+id.toString(16).padStart(2,'0')+'.mp3')
    .then(r=>r.arrayBuffer()).then(buf=>ac.decodeAudioData(buf)).catch(e=>{console.warn(e);return null}));
  return clips.get(id);
}
async function effect(id,pan,volume){
  if(!ac||muted||document.hidden)return;
  const buffer=await clip(id); if(!buffer)return;
  const node=ac.createBufferSource(),g=ac.createGain(),p=ac.createStereoPanner();
  node.buffer=buffer;g.gain.value=volume;p.pan.value=2*pan-1;
  node.connect(g).connect(p).connect(bus);node.start();
}
function music(id,volume,start,end){
  if(!ac)return;
  if(id!==track){
    source?.stop(); source=null;track=id;
    gain=ac.createGain();gain.connect(bus);
    const target=gain;
    if(id)clip(id).then(buffer=>{
      if(!buffer||gain!==target)return;
      source=ac.createBufferSource();source.buffer=buffer;
      if(Number.isFinite(end)){source.loop=true;source.loopStart=start;source.loopEnd=Math.min(end,buffer.duration)}
      source.connect(target);source.start();
    });
  }
  gain.gain.value=volume;
}
function pause(value){paused=value;if(ac)(paused||document.hidden?ac.suspend():ac.resume()).catch(()=>{})}
const held=new Map();
let socket, heartbeat, online=false;
const frames=[];
function advanceOnline(count,render){
  let ptr;
  for(let i=0;i<count;i++){
    ptr=game.OnlineTick(frames.shift(),render&&i===count-1);
    if(ptr===-1){endOnline('Run complete');return 0}
  }
  return ptr;
}
const buttons={Left:1,Right:2,Up:4,Down:8,S:16,LeftCtrl:16,RightCtrl:16,LeftShift:32,RightShift:32,D:64,Space:64,A:128,Tab:128,P:256};
function sendInput(){
  if(socket?.readyState!==WebSocket.OPEN)return;
  let mask=0;
  for(const key of held.values())mask|=buttons[key]||0;
  socket.send(new Uint8Array([mask&255,mask>>8]));
}
function endOnline(message){
  running=false;
  clearInterval(heartbeat);
  socket?.close();socket=null;
  pause(true);
  $('#session').textContent=message;
  $('#leave').textContent='Return to menu';
}
const lobby=$('#lobby'),room=$('#room');
$('#coop').onclick=()=>lobby.showModal();
$('#hero').onchange=()=>$('#heroIcon').style.backgroundPosition=$('#hero').selectedIndex*50+'% center';
$('#leave').onclick=()=>location.reload();
$('#back').onclick=$('#cancel').onclick=()=>lobby.close();
lobby.onclose=()=>{
  if(online)return;
  clearInterval(heartbeat);
  socket?.close();socket=null;
  $('#setup').hidden=false;$('#waiting').hidden=true;
};
room.oninput=()=>{
  const joining=!!room.value;
  $('#party').hidden=$('#level').hidden=joining;
  $('#connect').textContent=joining?'Join room':'Create room';
  $('#hint').textContent=joining?'If your fighter is taken, you get the next available one.':'Share the code with your team. The game starts when the room fills.';
  $('#error').textContent='';
};
$('#copy').onclick=async()=>{
  try{await navigator.clipboard.writeText($('#code').value);$('#copy').textContent='Copied'}
  catch{getSelection().selectAllChildren($('#code'));$('#copy').textContent='Select and copy'}
};
$('#setup').onsubmit=e=>{
  e.preventDefault();
  try{unlock()}catch(e){console.warn(e)}
  const url=new URL('/coop',location.href);
  url.protocol=location.protocol==='https:'?'wss:':'ws:';
  url.search=new URLSearchParams({room:room.value.toUpperCase(),size:$('#size').value,hero:$('#hero').selectedIndex,difficulty:$('#difficulty').selectedIndex});
  const ws=socket=new WebSocket(url);
  ws.binaryType='arraybuffer';
  $('#setup').hidden=true;$('#waiting').hidden=false;
  $('#status').textContent='Connecting…';$('#code').value='';$('#copy').hidden=true;
  $('#roster').replaceChildren();
  heartbeat=setInterval(sendInput,5000);
  ws.onmessage=({data})=>{
    if(socket!==ws||(!online&&!lobby.open))return;
    try{
      if(typeof data!=='string'){
        if(frames.length>=600){endOnline('Connection fell behind');return}
        frames.push(new DataView(data).getInt32(0,true));
        // Browsers suspend animation frames in background tabs. Keep the simulation in sync.
        if(document.hidden)advanceOnline(frames.length,false);
        return;
      }
      const {code,seat,size,heroes,difficulty,seed}=JSON.parse(data);
      const fighter=i=>$('#hero').options[heroes[i]].text;
      if(code){
        $('#status').textContent=heroes.length+' of '+size+' players ready. Share this room code to join.';
        $('#roster').replaceChildren();
        for(let i=0;i<size;i++){
          const item=document.createElement('li');
          const ready=i<heroes.length;
          item.classList.toggle('empty',!ready);
          item.textContent='P'+(i+1)+' · '+(ready?fighter(i):'Waiting…')+(i===seat?' (you)':'');
          if(ready){
            const icon=document.createElement('i');
            icon.className='portrait';
            icon.style.backgroundPosition=heroes[i]*50+'% center';
            item.prepend(icon);
          }
          $('#roster').append(item);
        }
        $('#code').value=code;$('#copy').hidden=false;$('#copy').textContent='Copy code';
        return;
      }
      game.Online(heroes[0],heroes[1],heroes[2]??-1,difficulty,seed);
      online=true;lobby.close();
      $('#leave').textContent='Leave';
      document.body.classList.add('online');
      $('#session').textContent='P'+(seat+1)+' · '+fighter(seat);
      enterGame();
    }catch(error){fail(error)}
  };
  ws.onclose=e=>{
    if(socket!==ws)return;
    clearInterval(heartbeat);
    if(online){endOnline('Room closed');return}
    socket=null;$('#setup').hidden=false;$('#waiting').hidden=true;
    $('#error').textContent=e.reason||'Could not connect. Check the co-op server and try again.';
  };
};
function input(token,key,down){
  if(!running)return;
  if(online){
    if(!buttons[key]||held.has(token)===down)return;
    if(down)held.set(token,key);else held.delete(token);
    sendInput();
    return;
  }
  if(down && key==='F9' && !read('save'))notice('No browser checkpoint found');
  if(down){
    if(held.has(token))return;
    if(![...held.values()].includes(key))game.Input(key,true);
    held.set(token,key);
  }else if(held.delete(token)&&![...held.values()].includes(key))game.Input(key,false);
}
function tap(key){input('button',key,true);input('button',key,false)}
const keys={ArrowLeft:'Left',ArrowRight:'Right',ArrowDown:'Down',ArrowUp:'Up',KeyA:'A',KeyS:'S',KeyD:'D',KeyP:'P',ShiftLeft:'LeftShift',ShiftRight:'RightShift',ControlLeft:'LeftCtrl',ControlRight:'RightCtrl',Space:'Space',Tab:'Tab',F5:'F5',F9:'F9',Escape:'Escape',Enter:'S'};
for(const type of ['keydown','keyup'])addEventListener(type,e=>{
  if(!running||((e.metaKey||e.altKey)&&type==='keydown'))return;
  if(e.code==='F2'){e.preventDefault();if(type==='keydown'&&!e.repeat)$('#crt').click();return}
  if(!keys[e.code])return;
  e.preventDefault();if(!e.repeat)input(e.code,keys[e.code],type==='keydown');
});
addEventListener('blur',()=>{held.clear();if(online)sendInput();else game?.Clear()});
document.onvisibilitychange=()=>{last=0;pause(paused)};
for(const btn of document.querySelectorAll('[data-key]')){
  btn.onpointerdown=e=>{e.preventDefault();btn.setPointerCapture(e.pointerId);input(e.pointerId,btn.dataset.key,true)};
  btn.onlostpointercapture=e=>input(e.pointerId,btn.dataset.key,false);
  btn.oncontextmenu=e=>e.preventDefault();
}
for(const btn of document.querySelectorAll('[data-tap]'))btn.onclick=()=>tap(btn.dataset.tap);
$('#audio').onclick=e=>{muted=!muted;if(bus)bus.gain.value=muted?0:1;e.target.textContent=muted?'Unmute':'Mute'};
$('#crt').onclick=e=>e.target.classList.toggle('on',screenBox.classList.toggle('crt'));
$('#full').onclick=async()=>{try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen()}catch{notice('Fullscreen unavailable here')}};
document.onfullscreenchange=()=>$('#full').textContent=document.fullscreenElement?'Exit fullscreen':'Fullscreen';
function poll(){
  let pad;
  try{pad=Array.from(navigator.getGamepads?.()||[]).find(Boolean)}catch{return}
  for(const [key,i,axis,sign] of mappings)
    input('pad'+key,key,!!pad && (!!pad.buttons[i]?.pressed || pad.axes[axis]*sign>.45));
}
const mappings=[['LeftShift',4],['S',2],['D',3],['A',1],['P',9],['Escape',8],['Up',12,1,-1],['Down',13,1,1],['Left',14,0,-1],['Right',15,0,1]];
function draw(now){
  if(!running)return;
  try{
    if(!last||now-last>=15){
      poll();
      let ptr;
      if(online){
        if(!frames.length){requestAnimationFrame(draw);return}
        // Never skip simulation ticks. Draw once after processing a network burst.
        ptr=advanceOnline(Math.min(12,frames.length),true);
        if(!running)return;
      }else ptr=game.Tick(last?(now-last)/1000:1/60);
      last=now;
      const src=new Uint32Array(runtime.Module.HEAPU8.buffer,ptr>>>0,viewWidth*224);
      if(!present(ctx,game,runtime,src,viewWidth)){showMenu();return}
    }
    requestAnimationFrame(draw);
  }catch(e){fail(e)}
}
const selection=$('#select');
const choices=$('#choices');
const difficulty=[...document.querySelectorAll('.difficulties button')];
const emblems=['Earth','Fire','Lightning'];
let selected=Number(read('hero') || 0), level=1;
function choose(index){
  selected=(index+3)%3;
  [...choices.children].forEach((el,i)=>{
    el.classList.toggle('on',i===selected);
    el.setAttribute('aria-pressed',String(i===selected));
  });
}
function setLevel(index){
  level=Math.min(2,Math.max(0,index));
  difficulty.forEach((el,i)=>{
    el.classList.toggle('on',i===level);
    el.setAttribute('aria-pressed',String(i===level));
  });
}
for(let i=0;i<3;i++){
  const tile=document.createElement('button');
  tile.innerHTML='<i class="portrait"></i><b></b><small></small>';
  tile.querySelector('i').style.backgroundPosition=i*50+'% center';
  tile.querySelector('b').textContent=$('#hero').options[i].text;
  tile.querySelector('small').textContent=emblems[i];
  tile.onclick=()=>choose(i);
  difficulty[i].onclick=()=>setLevel(i);
  choices.append(tile);
  const player=document.createElement('div');
  player.className='fighter';player.id='fighter'+i;
  player.innerHTML='<i class="portrait"></i><div><b></b><em><span class="health"></span></em><em><span class="magic"></span></em><small></small></div>';
  $('#fighters').append(player);
}
for(let i=0;i<36;i++){
  const dot=document.createElement('i');
  dot.style.cssText='left:'+(i*61%100)+'%;top:'+(28+i*43%78)+'%;animation-delay:-'+i*.91+'s;animation-duration:'+(5+i%8)+'s';
  $('#embers').append(dot);
}
function enterGame(){
  document.body.classList.remove('home');
  $('#cover').hidden=true;
  selection.hidden=true;
  $('#title').hidden=false;
  document.activeElement?.blur();
  fitView();last=0;running=true;
  requestAnimationFrame(draw);
}
function updateResume(){
  if(!read('save') || $('#resume'))return;
  const resume=document.createElement('button');
  resume.id='resume';
  resume.textContent='Load checkpoint';
  resume.onclick=()=>{
    try{unlock()}catch(e){console.warn(e)}
    enterGame();
    tap('F9');
  };
  $('#actions').append(resume);
}
function showMenu(){
  updateResume();
  running=false;
  held.clear();game.Clear();
  document.body.classList.add('home');
  $('#cover').hidden=false;
  $('#hud').hidden=$('#line').hidden=true;
  play.focus({preventScroll:true});
}
$('#cancelSolo').onclick=()=>{
  selection.hidden=true;$('#title').hidden=false;
  play.focus({preventScroll:true});
};
$('#begin').onclick=()=>{
  game.Solo(selected,level);
  enterGame();
};
function menuKey(code){
  if(lobby.open || running || play.disabled)return false;
  if(selection.hidden){
    if(code==='Enter'||code==='KeyS'||code==='Space')play.click();
    else return false;
  }else{
    if(code==='ArrowLeft')choose(selected-1);
    else if(code==='ArrowRight')choose(selected+1);
    else if(code==='ArrowUp')setLevel(level-1);
    else if(code==='ArrowDown')setLevel(level+1);
    else if(code==='Escape')$('#cancelSolo').click();
    else if(['KeyS','Enter','Space'].includes(code))$('#begin').click();
    else return false;
  }
  return true;
}
addEventListener('keydown',e=>{
  if(running || lobby.open || e.repeat || e.defaultPrevented)return;
  if((e.code==='Enter'||e.code==='Space') && e.target.matches?.('button'))return;
  if(menuKey(e.code))e.preventDefault();
});
let padHeld=new Set();
function scanMenu(){
  requestAnimationFrame(scanMenu);
  if(running || lobby.open)return;
  let pad;
  try{pad=Array.from(navigator.getGamepads?.()||[]).find(Boolean)}catch{return}
  if(!pad)return;
  const next=new Set();
  for(const [code,i,axis,sign] of [['ArrowLeft',14,0,-1],['ArrowRight',15,0,1],['ArrowUp',12,1,-1],['ArrowDown',13,1,1],['KeyS',0],['KeyS',2],['Escape',1]]){
    if(pad.buttons[i]?.pressed||pad.axes[axis]*sign>.55){
      if(!padHeld.has(code)&&!next.has(code))menuKey(code);
      next.add(code);
    }
  }
  padHeld=next;
}

async function init(){
  const {dotnet}=await import('./_framework/dotnet.js');
  runtime=await dotnet.create();
  runtime.setModuleImports('host',{music,effect,pause,store});
  game=(await runtime.getAssemblyExports('Browser.dll')).GoldenAxe.Port;
  play.textContent='Preparing arcade…';
  await new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(()=>resolve())));
  game.Start(read('save'),read('hero'));
  await ready;
  addEventListener('resize',scheduleFit);
  const observer=new ResizeObserver(scheduleFit);
  for(const element of document.querySelectorAll('nav,footer,#touch'))observer.observe(element);
  play.disabled=false;play.textContent='Play solo';$('#coop').hidden=false;
  play.onclick=()=>{
    try{unlock()}catch(e){console.warn(e)}
    choose(selected);setLevel(level);
    $('#title').hidden=true;selection.hidden=false;
    $('#begin').focus({preventScroll:true});
  };
  updateResume();
  requestAnimationFrame(scanMenu);
}
init().catch(fail);
