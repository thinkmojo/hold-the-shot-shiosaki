(async () => {
  const $=id=>document.getElementById(id), screen=$('screen'), yearButtons=[...document.querySelectorAll('[data-era]')];
  const record=$('record'), sample=$('sample'), review=$('review'), slider=$('zoom'), picture=$('picture');
  const clamp=Sim.clamp, lensStops=[1,1.5,2.5,4], inputKeys=new Set();
  const modeLabels={idle:'Preview',live:'Recording',sample:'Reference take',review:'Your footage',done:'Take complete'};
  let era='1986',mode='idle',paused=false,t=0,frameId=0,previous=0,lastDraw=-1;
  let cam=Sim.initial(),target={...cam},lensShutUntil=0,drag=null,lastWheel=-1;
  let score=Sim.newScore(),track=[],lastTake=null,lastSource='live',creditStep=0,muted=false;
  let renderer;
  try {
    const read=(name)=>{try{return JSON.parse(localStorage.getItem('sbc30-v2-'+name))}catch(_){return null}};
    const write=(name,data)=>{try{localStorage.setItem('sbc30-v2-'+name,JSON.stringify(data))}catch(_){}};
    const pref=read('settings')||{};era=pref.era==='1946'?'1946':'1986';muted=pref.muted===true;
    const saved=read('lastTake');
    if(saved&&['1946','1986'].includes(saved.era)&&Array.isArray(saved.track)&&saved.track.length>1&&saved.track.length<10000&&saved.track.every(p=>Array.isArray(p)&&p.length===5&&p.every(Number.isFinite))&&saved.track.at(-1)[0]>=29.9)lastTake=saved;
    const images={};
    await Promise.all(['harbor','bellback','sailfin','crane','ferry'].map(name=>new Promise((res,rej)=>{
      const img=new Image();img.onload=()=>{images[name]=img;res()};img.onerror=()=>rej(Error('Cannot read '+name));img.src=MEDIA[name];
    })));
    renderer=createRenderer(screen,images);
    const audio=new Audio();audio.preload='auto';audio.volume=.85;audio.muted=muted;
    let audioEra;
    function audioSource(){if(era!==audioEra){audio.src=MEDIA[era];audioEra=era}audio.muted=muted}
    function playAudio(){
      audioSource();try{audio.currentTime=t}catch(_){}
      const attempt=audio.play();if(attempt)attempt.catch(()=>{});
    }
    function controlsLocked(){return mode==='sample'||mode==='review'||mode==='done'}
    const active=()=>['live','sample','review'].includes(mode);
    const settings=()=>write('settings',{era,muted});
    const film=()=>era==='1946';
    const nearest=z=>lensStops.reduce((b,a)=>Math.abs(a-z)<Math.abs(b-z)?a:b);
    const points=s=>Sim.total(s);
    const fmt=n=>'00:'+String(clamp(Math.floor(n+.000001),0,30)).padStart(2,'0');
    function prepareLens() {
      slider.min=film()?'0':'1';slider.max=film()?'3':'4.2';slider.step=film()?'1':'.05';
      slider.value=film()?String(lensStops.indexOf(nearest(target.z))):String(target.z);
    }
    function updateText() {
      const running=active()&&!paused,locked=controlsLocked();
      document.body.dataset.running=running?'yes':'no';
      document.body.dataset.review=mode==='review'||mode==='sample'||mode==='done'?'yes':'no';
      $('clock').textContent=fmt(t)+' / 00:30';$('status').textContent=paused?'Paused':(mode==='live'&&!film()?'On air':modeLabels[mode]);
      $('paused').hidden=!paused;
      $('framecode').textContent=film()?'16 mm  /  SBC':'SBC  /  CH 08';$('lenslabel').textContent=Math.round(cam.z*110)+' mm';
      $('zoomread').textContent=Math.round(cam.z*110)+' mm';slider.disabled=locked;$('in').disabled=locked;$('out').disabled=locked;
      if(locked)slider.value=film()?String(lensStops.indexOf(nearest(cam.z))):String(cam.z);
      for(const b of yearButtons){b.setAttribute('aria-pressed',String(b.dataset.era===era));b.disabled=active()}
      $('erainfo').textContent=film()?'Four fixed lenses. The finder goes dark during a lens change.':'Powered zoom. The producer is on your earpiece.';
      $('score').textContent=points(score)+' pts';$('sheetTitle').textContent=mode==='done'?'Take report':'Shot list';
      [...$('shots').children].forEach((li,i)=>{li.classList.toggle('caught',score.shots[i]);li.setAttribute('aria-label',Sim.marks[i].name+(score.shots[i]?', captured':', open'))});
      const cue=mode==='done'?(lastSource==='sample'?'Sample complete. ':lastSource==='review'?'Replay complete. ':'Take complete. ')+score.shots.filter(Boolean).length+' of 3 moments captured · '+score.coverage.toFixed(1)+' s of clear coverage.':
        mode==='idle'?'Hold a clear shot to earn coverage. Each newsworthy moment adds 100 points.':Sim.cue(t,era);
      if($('cue').textContent!==cue)$('cue').textContent=cue;
      record.textContent=active()?(paused?'Resume':'Pause'):(film()?'Roll film':'Go live');
      sample.textContent=mode==='sample'||mode==='review'?'Back to desk':'Watch sample';sample.disabled=mode==='live';
      review.hidden=!lastTake||active();record.disabled=false;
      $('sound').textContent=muted?'Sound off':'Sound on';$('sound').setAttribute('aria-pressed',String(!muted));
    }
    function paint() {
      const standby=mode==='idle';
      renderer.draw(standby?5.7:t,cam,era,{archive:mode==='sample'||mode==='review'||mode==='done',standby});
      updateText();
    }
    function bounds(c){
      const w=Sim.wide/c.z,h=w/Sim.aspect;
      c.x=clamp(c.x,w/2,2020-w/2);c.y=clamp(c.y,h/2,778-h/2);
    }
    function resetCamera(){
      cam=Sim.initial();target={...cam};lensShutUntil=0;prepareLens();
    }
    function idle(){
      cancelAnimationFrame(frameId);audio.pause();mode='idle';paused=false;t=0;score=Sim.newScore();track=[];inputKeys.clear();resetCamera();paint();
    }
    function samplePoint(){return [t,cam.x,cam.y,cam.z,cam.blind>.5?1:0]}
    function begin(kind){
      cancelAnimationFrame(frameId);inputKeys.clear();
      if(kind==='review'&&!lastTake)return;
      if(kind==='review')era=lastTake.era;
      const fromStandby=mode==='idle';
      mode=kind;lastSource=kind;paused=false;t=0;previous=performance.now();lastDraw=-1;creditStep=0;score=Sim.newScore();track=[];
      if(kind==='live'){if(!fromStandby)resetCamera();cam.blind=0;target={...cam};track.push(samplePoint())}
      else cam=kind==='sample'?Sim.sampleCamera(0,era):Sim.cameraAt(lastTake.track,0);
      target={...cam};prepareLens();playAudio();paint();frameId=requestAnimationFrame(loop);
    }
    function finish(){
      if(mode==='live'){
        if(track.at(-1)[0]<30)track.push(samplePoint());
        lastTake={era,track};write('lastTake',lastTake);
      }
      lastSource=mode;mode='done';paused=false;audio.pause();inputKeys.clear();paint();
    }
    function pause(){
      if(!active())return;
      if(!paused){paused=true;cancelAnimationFrame(frameId);inputKeys.clear();audio.pause()}
      else{paused=false;previous=performance.now();lastDraw=-1;playAudio();frameId=requestAnimationFrame(loop)}
      paint();
    }
    function loop(now){
      if(!active()||paused)return;
      const dt=clamp((now-previous)/1000,0,30-t);previous=now;t=Math.min(30,t+dt);
      if(mode==='sample')cam=Sim.sampleCamera(t,era);
      else if(mode==='review')cam=Sim.cameraAt(lastTake.track,t);
      else {
        const view=Sim.view(cam),step=view.w*dt*.68;
        target.x+=(Number(inputKeys.has('ArrowRight'))-Number(inputKeys.has('ArrowLeft')))*step;
        target.y+=(Number(inputKeys.has('ArrowDown'))-Number(inputKeys.has('ArrowUp')))*step;
        bounds(target);
        const softness=1-Math.exp(-dt*12);
        cam.x=Sim.mix(cam.x,target.x,softness);cam.y=Sim.mix(cam.y,target.y,softness);
        cam.z=film()?target.z:Sim.mix(cam.z,target.z,1-Math.exp(-dt*4.5));
        cam.blind=now<lensShutUntil?1:0;bounds(cam);
        // Preserve actual camera samples for scoring and replay, including the lens-change blackout.
        if(t-track.at(-1)[0]>=1/30||cam.blind!==track.at(-1)[4]||t===30)track.push(samplePoint());
      }
      const scoredTo=mode==='live'?track.at(-1)[0]:t;
      const lastStep=Math.floor((scoredTo+1e-8)*20);
      for(;creditStep<lastStep;creditStep++){
        const st=(creditStep+.5)/20;
        const cc=mode==='sample'?Sim.sampleCamera(st,era):Sim.cameraAt(mode==='review'?lastTake.track:track,st);
        Sim.credit(score,st,.05,Sim.analyze(st,cc,renderer.masks));
      }
      if(t>=30){finish();return}
      if(now-lastDraw>=1000/(film()?24:30)-1){paint();lastDraw=now}
      frameId=requestAnimationFrame(loop);
    }
    function setZoom(z) {
      if(controlsLocked()||paused)return;
      const next=film()?nearest(z):clamp(z,1,4.2);
      if(film()&&next!==target.z&&mode==='live')lensShutUntil=performance.now()+240;
      target.z=next;bounds(target);prepareLens();
      if(mode==='idle'){cam={...target};paint()}
    }
    function bump(dir){
      const next=film()?lensStops[clamp(lensStops.indexOf(nearest(target.z))+dir,0,lensStops.length-1)]:target.z+.2*dir;
      setZoom(next);
    }
    function move(dx,dy){
      if(controlsLocked()||paused)return;
      target.x+=dx;target.y+=dy;bounds(target);
      if(mode==='idle'){cam={...target};paint()}
    }
    record.addEventListener('click',()=>active()?pause():begin('live'));
    sample.addEventListener('click',()=>mode==='sample'||mode==='review'?idle():begin('sample'));
    review.addEventListener('click',()=>begin('review'));
    yearButtons.forEach(b=>b.addEventListener('click',()=>{era=b.dataset.era;settings();idle()}));
    $('sound').addEventListener('click',()=>{muted=!muted;audio.muted=muted;settings();if(!muted&&active()&&!paused&&audio.paused)playAudio();updateText()});
    $('in').addEventListener('click',()=>bump(1));$('out').addEventListener('click',()=>bump(-1));
    slider.addEventListener('input',()=>setZoom(film()?lensStops[Number(slider.value)]:Number(slider.value)));
    picture.addEventListener('wheel',e=>{
      if(controlsLocked()||paused)return;e.preventDefault();
      if(film()){if(performance.now()-lastWheel>270){bump(-Math.sign(e.deltaY));lastWheel=performance.now()}}
      else setZoom(target.z*Math.exp(-clamp(e.deltaY,-120,120)*.0036));
    },{passive:false});
    picture.addEventListener('pointerdown',e=>{if(controlsLocked()||paused)return;picture.focus({preventScroll:true});drag={id:e.pointerId,x:e.clientX,y:e.clientY};picture.setPointerCapture(e.pointerId)});
    picture.addEventListener('pointermove',e=>{
      if(!drag||e.pointerId!==drag.id)return;const k=Sim.view(cam).w/picture.clientWidth;
      move((drag.x-e.clientX)*k,(drag.y-e.clientY)*k);drag.x=e.clientX;drag.y=e.clientY;
    });
    for(const ev of ['pointerup','pointercancel','lostpointercapture'])picture.addEventListener(ev,()=>{drag=null});
    window.addEventListener('keydown',e=>{
      if(e.target instanceof HTMLInputElement||e.altKey||e.ctrlKey||e.metaKey)return;
      if(e.code==='Space'){if(e.target instanceof HTMLButtonElement)return;e.preventDefault();if(!e.repeat)record.click();return}
      if(controlsLocked()||paused)return;
      if(e.key==='+'||e.key==='='||e.key==='-'){e.preventDefault();bump(e.key==='-'?-1:1);return}
      if(e.key.startsWith('Arrow')){e.preventDefault();inputKeys.add(e.key);if(mode==='idle'){
        const k=Sim.view(cam).w*.045;move((Number(e.key==='ArrowRight')-Number(e.key==='ArrowLeft'))*k,(Number(e.key==='ArrowDown')-Number(e.key==='ArrowUp'))*k);
      }}
    });
    window.addEventListener('keyup',e=>inputKeys.delete(e.key));window.addEventListener('blur',()=>{inputKeys.clear();drag=null});
    document.addEventListener('visibilitychange',()=>{if(document.hidden&&active()&&!paused)pause()});
    resetCamera();paint();
    if(new URLSearchParams(location.search).has('capture')){
      window.cameraCapture={
        frame(time,yr){
          renderer.draw(time,Sim.sampleCamera(time,yr),yr,{archive:true});
          return screen.toDataURL('image/jpeg',.91).split(',')[1];
        },
        state:()=>({mode,t,era,score:points(score),shots:score.shots,coverage:score.coverage,cam:{...cam},paused,trackLength:track.length,brand:screen.width}),
        sampleScores(yr){
          const s=Sim.newScore();
          for(let i=0;i<600;i++){const t=(i+.5)/20;Sim.credit(s,t,.05,Sim.analyze(t,Sim.sampleCamera(t,yr),renderer.masks))}
          return s;
        }
      };
    }
  } catch(error){
    console.error(error);$('cue').textContent='The camera could not load. Open this file in a current desktop browser.';record.textContent='Camera unavailable';
  }
})();
