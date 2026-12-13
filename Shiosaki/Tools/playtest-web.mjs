// Run against a served release. The browser uses the public controls and read-only status surface.
import {spawn} from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
const [url,output,mode='archive']=process.argv.slice(2);
if(!url||!output)throw Error('Usage: node playtest-web.mjs GAME_URL OUTPUT_DIR [archive|touch|broadcast|dispatch|relay-take|shore-take|fallback]');
const offline=process.env.SHIOSAKI_OFFLINE_CHECK==='1', origin=new URL(url).origin;
const outbound=new Set();
const mobile=mode==='touch',W=mobile?852:1280,H=mobile?393:720,S=Math.min(W/1200,H/720);
const guiW=W/S,guiH=H/S,L=36,R=guiW-36,results=[],logs=[],pending=new Map();
fs.mkdirSync(output,{recursive:true});
const profile=fs.mkdtempSync(path.join(os.tmpdir(),'shiosaki-check-'));
const exe=process.env.CHROME_PATH||'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const chrome=spawn(exe,['--headless',...(offline?['--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE localhost, EXCLUDE 127.0.0.1']:[]),...(mode==='fallback'?['--disable-webgl']:[]),'--use-angle='+ (process.env.CHROME_ANGLE||'metal'),'--enable-unsafe-swiftshader','--remote-debugging-pipe','--no-first-run','--disable-background-timer-throttling','--disable-renderer-backgrounding','--autoplay-policy=no-user-gesture-required','--user-data-dir='+profile],{stdio:['ignore','ignore','ignore','pipe','pipe']});
let sequence=0,session,buffer='';
chrome.stdio[4].on('data',b=>{
    buffer+=b;let end;
    while((end=buffer.indexOf('\0'))>=0){
        const s=buffer.slice(0,end);buffer=buffer.slice(end+1);if(!s)continue;const m=JSON.parse(s);
        if(pending.has(m.id)){pending.get(m.id)(m);pending.delete(m.id);}
        else if(offline&&m.method==='Network.requestWillBeSent'){
            const request=new URL(m.params.request.url);
            if(['http:','https:'].includes(request.protocol)&&request.origin!==origin)outbound.add(request.origin);
        }
        else if(m.method==='Runtime.consoleAPICalled'){
            const text=m.params.args.map(a=>a.value||a.description||'').join(' ');
            if(['error','warning'].includes(m.params.type))logs.push(m.params.type+' '+text.slice(0,900));
        }else if(m.method==='Page.javascriptDialogOpening'){logs.push('dialog '+m.params.message);cmd('Page.handleJavaScriptDialog',{accept:true}).catch(()=>{});}
        else if(m.method==='Runtime.exceptionThrown')logs.push('EXCEPTION '+m.params.exceptionDetails.text);
    }
});
function cmd(method,params={},id=session){
    return new Promise((resolve,reject)=>{const n=++sequence;
        const timer=setTimeout(()=>{pending.delete(n);reject(Error('Browser timeout '+method));},30000);
        pending.set(n,m=>{clearTimeout(timer);m.error?reject(Error(m.error.message)):resolve(m.result);});
        chrome.stdio[3].write(JSON.stringify({id:n,method,params,sessionId:id})+'\0');
    });
}
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
async function evaluate(expression){const m=await cmd('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true});if(m.exceptionDetails)throw Error(m.exceptionDetails.text);return m.result.value;}
const state=()=>evaluate('window.shiosakiState||{}');
async function waitFor(fn,timeout=10000){const start=Date.now();while(Date.now()-start<timeout){const s=await state();if(fn(s))return s;await sleep(120);}throw Error('State timeout '+JSON.stringify(await state()));}
async function note(label){const s=await state();results.push({label,state:s});return s;}
async function screen(name){const r=await cmd('Page.captureScreenshot',{format:'jpeg',quality:87});fs.writeFileSync(path.join(output,name+'.jpg'),Buffer.from(r.data,'base64'));}
async function tap(gx,gy){
    const x=gx*S,y=gy*S;
    if(mobile){await cmd('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x,y,id:7}]});await sleep(100);await cmd('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});return;}
    await cmd('Input.dispatchMouseEvent',{type:'mousePressed',x,y,buttons:1,button:'left',clickCount:1});await sleep(90);
    await cmd('Input.dispatchMouseEvent',{type:'mouseReleased',x,y,button:'left',clickCount:1});
}
async function drag(dx,dy){
    const x=W*.43,y=H*.41;
    if(mobile){
        await cmd('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x,y,id:9}]});
        for(let i=1;i<=6;i++){await sleep(35);await cmd('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:x+dx*i/6,y:y+dy*i/6,id:9}]});}
        await cmd('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});return;
    }
    await cmd('Input.dispatchMouseEvent',{type:'mouseMoved',x,y,buttons:0});await sleep(140);
    await cmd('Input.dispatchMouseEvent',{type:'mousePressed',x,y,button:'left',buttons:1,clickCount:1});await sleep(140);
    for(let i=1;i<=6;i++){await sleep(25);await cmd('Input.dispatchMouseEvent',{type:'mouseMoved',x:x+dx*i/6,y:y+dy*i/6,buttons:1});}
    await cmd('Input.dispatchMouseEvent',{type:'mouseReleased',x:x+dx,y:y+dy,button:'left',clickCount:1});
}
async function press(key,code,keycode,ms=85){
    await cmd('Input.dispatchKeyEvent',{type:'keyDown',key,code,windowsVirtualKeyCode:keycode});await sleep(ms);
    await cmd('Input.dispatchKeyEvent',{type:'keyUp',key,code,windowsVirtualKeyCode:keycode});
}
function assert(condition,label){if(!condition)throw Error(label);}
async function archive(){
    await tap(L+251,guiH-31);await waitFor(s=>s.room==='Negatives');await screen('negatives');
    await tap(L+425,guiH-54);await waitFor(s=>s.room==='Field'&&s.plate===0);
    const plate=JSON.parse(fs.readFileSync(fileURLToPath(new URL('../Assets/Resources/Archive/Plates.json',import.meta.url)))).plates[0];
    let s=await state();const mpp=2*1210*Math.tan(s.fov*Math.PI/360)/H;
    await drag((s.pan-plate.x)/mpp,(plate.y-s.tilt)/mpp);
    await press('e','KeyE',69,Math.log(s.fov/plate.fov)/1.2*1000);await sleep(480);
    s=await note('aligned by drag and zoom');assert(s.alignment>.70,'The optical registration did not converge');
    await waitFor(q=>q.time>plate.time-.18);await screen('register');await tap(R-100,guiH-65);
    await waitFor(q=>q.registered);await note('registered');await waitFor(q=>q.room==='Contact',16000);await screen('contact');
    const picW=Math.min((R-L)*.52,560),tx=L+picW+38;
    await tap(tx+95,555);await waitFor(q=>q.room==='Survey');await drag(110,15);await sleep(400);await screen('depth');
    await tap(R-255,39);await sleep(700);
    const scan=fs.readdirSync(output).find(n=>/^Shiosaki-.*\.ply$/.test(n));assert(scan,'Colour point survey missing');
    results.push({label:'PLY survey exported',bytes:fs.statSync(path.join(output,scan)).size});
    await tap(R-85,39);await waitFor(q=>q.room==='Contact');
    const slot=Math.min(145,(R-tx-16)/3);
    await tap(tx+slot*1.5+8,555);await sleep(750);
    const jpg=fs.readdirSync(output).find(n=>/^Shiosaki-.*\.jpg$/.test(n));assert(jpg,'Exported JPEG missing');results.push({label:'JPEG exported',bytes:fs.statSync(path.join(output,jpg)).size});
    await tap(tx+slot*2.5+16,555);
    const limit=Date.now()+45000;let animation;
    while(Date.now()<limit){animation=fs.readdirSync(output).find(n=>/^Shiosaki-.*\.png$/.test(n));if(animation)break;await sleep(250);}
    assert(animation,'Animated print missing');
    const bytes=fs.readFileSync(path.join(output,animation));
    assert(bytes.includes(Buffer.from('acTL'))&&bytes.includes(Buffer.from('fdAT')),'The exported PNG contains no animation');results.push({label:'Animated loop exported',bytes:bytes.length});
}
async function pinch(){
    const center=W*.5,y=H*.47;
    await cmd('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x:center-30,y,id:1},{x:center+30,y,id:2}]});
    for(let i=0;i<8;i++){await sleep(48);await cmd('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:center-32-i*4,y,id:1},{x:center+32+i*4,y,id:2}]});}
    await cmd('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});
}
async function aimReport(targetX,targetY,targetFov){
    let s=await state();
    if(Math.abs(Math.log(s.fov/targetFov))>.035){
        const inward=s.fov>targetFov;
        await press(inward?'e':'q',inward?'KeyE':'KeyQ',inward?69:81,Math.abs(Math.log(s.fov/targetFov))/1.2*1000);
        await sleep(480);
    }
    for(let attempt=0;attempt<4;attempt++){
        s=await state();const mpp=2*1210*Math.tan(s.fov*Math.PI/360)/H;
        const dx=(s.pan-targetX)/mpp,dy=(targetY-s.tilt)/mpp;
        if(Math.abs(dx)+Math.abs(dy)<4)break;
        await drag(Math.max(-W*.32,Math.min(W*.4,dx)),Math.max(-H*.18,Math.min(H*.22,dy)));
        await sleep(430);
    }
}
async function recordEdition(relay){
    await tap(L+126,564);await waitFor(s=>s.room==='Field');const clock=Date.now();
    await evaluate(`(()=>{
        const canvas=document.getElementById('unity-canvas'),stream=canvas.captureStream(20),parts=[];
        const rec=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:3800000});window.editionRecorder=rec;
        window.editionReady=new Promise(resolve=>{rec.onstop=async()=>{
            const f=new FileReader();f.onload=()=>resolve(f.result.split(',')[1]);f.readAsDataURL(new Blob(parts,{type:rec.mimeType}));
        }});
        rec.ondataavailable=e=>{if(e.data.size)parts.push(e.data)};rec.start(800);return rec.state;
    })()`);
    const cue=async(t)=>{await waitFor(s=>s.time>=t,45000);const s=await state();results.push({label:'clock',simulation:s.time,wall:(Date.now()-clock)/1000});};
    await aimReport(-101,8,7.0);await cue(19.7);
    if(relay)await tap(R-100,guiH-65);await sleep(400);await note('flag decision');await screen('flag');
    await cue(29);await aimReport(13.5,43,9.8);await cue(45.95);await tap(R-100,guiH-65);await sleep(250);await note('crane marked');
    await cue(48.0);await aimReport(-2,9,7.9);await cue(54.2);
    if(relay)await tap(R-100,guiH-65);
    await note('ferry after signal');await screen('ferry');
    await cue(69);await waitFor(s=>s.room==='Contact',15000);await note('edition filed');await screen('headline');
    await sleep(1300);await evaluate('window.editionRecorder.stop();true');
    const bytes=await evaluate('window.editionReady');fs.writeFileSync(path.join(output,'field.webm'),Buffer.from(bytes,'base64'));
}

async function dispatch(){
    await tap(L+135,627);await waitFor(q=>q.room==='Dispatches');await screen('book');
    await tap(L+130,390);await tap(R-145,guiH-65);await waitFor(q=>q.room==='Field'&&q.era===1976);await note('commissioned camera issued');
    await tap(L+235,31);await waitFor(q=>q.paused);await screen('brief');await tap(guiW*.5,guiH*.5+2);
    await waitFor(q=>!q.paused);for(let i=0;i<22;i++){
        await sleep(3500);if((await state()).room==='Contact')break;await tap(R-100,guiH-65);
    }
    const take=await waitFor(q=>q.room==='Contact',7000);assert(take.marks>0&&take.score>0,'The commissioned take contained no scored observation');
    await note('commission printed');await screen('commission-edition');
    await tap(R-312,guiH-65);await waitFor(q=>q.room==='Desk');
    await tap(L+135,627);await waitFor(q=>q.room==='Dispatches');await tap(L+130,390);await screen('filed-best');
}
async function broadcast(){
    if(mobile){await tap(L+220,435);await tap(L+90,496);}
    await tap(L+125,565);await waitFor(q=>q.room==='Field');await sleep(600);const first=await note('started');
    if(mobile){await pinch();await sleep(600);const zoom=await note('pinched');assert(zoom.fov<first.fov*.92,'Pinch zoom failed');await drag(28,2);}
    else{await tap(L+456,guiH-65);await press('ArrowRight','ArrowRight',39,280);}
    await tap(R-32,31);await waitFor(q=>q.paused);const amid=await state();await sleep(620);assert(Math.abs((await state()).time-amid.time)<.01,'Paused clock advanced');
    await screen('pause');await tap(guiW*.5,guiH*.5+2);await waitFor(q=>!q.paused);
    for(let i=0;i<24;i++){await sleep(3330);const s=await state();if(s.room==='Contact')break;await tap(R-100,guiH-65);if(i===2)await screen('filming');}
    const end=await waitFor(q=>q.room==='Contact',7000);await note('filed');assert(end.marks>0,'No marked frames in completed player take');await screen('edition');
    await tap(R-480,guiH-61);await waitFor(q=>q.room==='Replay');await note('playing saved track');
    await cmd('Page.reload');await waitFor(q=>q.room==='Desk',50000);await sleep(600);await tap(L+452,guiH-31);
    const restored=await waitFor(q=>q.room==='Contact');assert(restored.score===end.score&&restored.marks===end.marks,'Saved tape changed on reload');await note('restored after reload');
}
try{
    const t=await cmd('Target.createTarget',{url:'about:blank'});session=(await cmd('Target.attachToTarget',{targetId:t.targetId,flatten:true})).sessionId;
    if(offline)await cmd('Network.enable');
    await cmd('Page.enable');await cmd('Runtime.enable');await cmd('Browser.setDownloadBehavior',{behavior:'allow',downloadPath:path.resolve(output)});
    await cmd('Emulation.setDeviceMetricsOverride',{width:W,height:H,deviceScaleFactor:1,mobile});
    if(mobile)await cmd('Emulation.setTouchEmulationEnabled',{enabled:true,maxTouchPoints:5});
    await cmd('Page.navigate',{url});
    if(mode==='fallback'){
        let offered=false;
        for(let i=0;i<100;i++){offered=await evaluate("!!document.querySelector('#fallback:not([hidden])')");if(offered)break;await sleep(200);}
        assert(offered,'The station did not offer the lightweight player');await screen('fallback-offered');
        await evaluate("document.getElementById('fallback').click();true");let ready=false;
        for(let i=0;i<100;i++){ready=await evaluate("!!document.querySelector('#record:not([disabled])')");if(ready)break;await sleep(200);}
        assert(ready,'The lightweight player did not load');await evaluate("document.getElementById('record').click();true");await sleep(1200);
        const live=await evaluate("document.getElementById('record').textContent.includes('Pause')");assert(live,'The lightweight camera did not record');
        results.push({label:'Played without WebGL',live});await screen('lightweight-recording');
    }else{
        await waitFor(q=>q.room==='Desk',90000);await screen('desk');
        if(mode==='relay-take'||mode==='shore-take')await recordEdition(mode==='relay-take');else if(mode==='archive')await archive();else if(mode==='dispatch')await dispatch();else await broadcast();
        const failures=logs.filter(s=>s.startsWith('error ')||s.startsWith('EXCEPTION')||s.startsWith('dialog '));assert(!failures.length,'Browser errors '+failures.join(' | '));
    }
    if(offline){
        assert(!outbound.size,'Offline distribution requested '+[...outbound].join(', '));
        results.push({label:'All game requests stayed on the local origin',externalOrigins:[...outbound]});
    }
    console.log('PASS '+mode);
}catch(e){process.exitCode=1;console.error(e.message);await screen('failure').catch(()=>{});}
finally{fs.writeFileSync(path.join(output,'report.json'),JSON.stringify({results,logs},null,2));chrome.kill();await sleep(350);fs.rmSync(profile,{recursive:true,force:true});}
