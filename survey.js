// These are the same little-endian PLY files that a player can download from a marked frame.
(() => {
  const canvas = document.getElementById('survey-canvas');
  const figure = document.getElementById('survey-instrument');
  if (!canvas || !figure) return;
  let gl, program, location, anchor, span, active = '1986';
  let yaw = -.15, pitch = .17, zoom = 1, frame = 0;
  const scans = new Map(), buffers = [], pointers = new Map();
  const controls = [...figure.querySelectorAll('[data-return]')];
  const count = document.getElementById('survey-count');

  function compile(type, text) {
    const shader = gl.createShader(type); gl.shaderSource(shader, text); gl.compileShader(shader);
    if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw Error('Study shader unavailable');
    return shader;
  }
  function parsePLY(bytes) {
    const data = new Uint8Array(bytes);
    const prefix = new TextDecoder('ascii').decode(data.subarray(0, Math.min(1024, data.length)));
    const end = prefix.indexOf('end_header\n') + 11;
    const match = prefix.match(/element vertex (\d+)/);
    if (!match || end < 11 || !prefix.includes('format binary_little_endian 1.0')) throw Error('Unrecognized survey');
    const amount = Number(match[1]), values = new DataView(bytes);
    if (end + amount * 21 !== data.length) throw Error('Incomplete survey');
    const points = new Float32Array(amount * 6);
    for (let i=0; i<amount; i++) {
      const b=end+i*21, v=i*6;
      for (let k=0;k<3;k++) { points[v+k]=values.getFloat32(b+k*4,true); points[v+3+k]=data[b+12+k]/255; }
    }
    return {amount,points};
  }
  function schedule() { if (!frame) frame=requestAnimationFrame(draw); }
  function draw() {
    frame=0;
    const size=canvas.getBoundingClientRect(),dpr=Math.min(2,window.devicePixelRatio||1);
    const w=Math.max(1,Math.round(size.width*dpr)),h=Math.max(1,Math.round(size.height*dpr));
    if (canvas.width!==w || canvas.height!==h) {canvas.width=w;canvas.height=h;}
    gl.viewport(0,0,w,h);gl.clearColor(.035,.068,.077,1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
    gl.enable(gl.DEPTH_TEST);gl.depthFunc(gl.LEQUAL);gl.useProgram(program);
    gl.uniform3fv(location.anchor,anchor);gl.uniform2f(location.turn,yaw,pitch);
    gl.uniform1f(location.range,Math.min(390,Math.max(125,span*1.62))*zoom);
    gl.uniform1f(location.aspect,w/h);gl.uniform1f(location.height,h);gl.uniform1f(location.radius,Math.min(1.9,Math.max(.75,span*.0082)));
    for (const [year,scan] of scans) {
      if (active!=='all' && active!==year) continue;
      gl.bindBuffer(gl.ARRAY_BUFFER,scan.buffer);gl.vertexAttribPointer(location.xyz,3,gl.FLOAT,false,24,0);
      gl.vertexAttribPointer(location.rgb,3,gl.FLOAT,false,24,12);gl.drawArrays(gl.POINTS,0,scan.amount);
    }
  }
  function select(year) {
    active=year;
    for(const b of controls)b.setAttribute('aria-pressed',String(b.dataset.return===year));
    const total=[...scans].filter(([key])=>year==='all'||key===year).reduce((n,[,scan])=>n+scan.amount,0);
    count.textContent=total.toLocaleString()+' COLOURED RETURNS';
    schedule();
  }
  function move(dx,dy) {
    yaw+=dx;pitch=Math.min(1.26,Math.max(-.2,pitch+dy));schedule();
  }
  function reset(){yaw=-.15;pitch=.17;zoom=1;schedule();}
  function changeZoom(factor){zoom=Math.min(2.2,Math.max(.45,zoom*factor));schedule();}
  function positions(){return [...pointers.values()];}
  function distance(a,b){return Math.hypot(a.x-b.x,a.y-b.y);}
  function wire(){
    controls.forEach(b=>b.addEventListener('click',()=>select(b.dataset.return)));
    document.getElementById('survey-reset').addEventListener('click',reset);
    canvas.addEventListener('pointerdown',e=>{
      pointers.set(e.pointerId,{x:e.clientX,y:e.clientY});canvas.setPointerCapture(e.pointerId);
    });
    canvas.addEventListener('pointermove',e=>{
      if(!pointers.has(e.pointerId))return;
      const before=positions(),last=pointers.get(e.pointerId);
      pointers.set(e.pointerId,{x:e.clientX,y:e.clientY});
      const after=positions();
      if(after.length===2){const p=distance(before[0],before[1]),n=distance(after[0],after[1]);if(p>2&&n>2)changeZoom(p/n);}
      else if(after.length===1){const s=3/canvas.clientWidth;move(-(e.clientX-last.x)*s,(e.clientY-last.y)*s);}
    });
    for(const name of ['pointerup','pointercancel','lostpointercapture'])canvas.addEventListener(name,e=>pointers.delete(e.pointerId));
    canvas.addEventListener('keydown',e=>{
      const keys={ArrowLeft:()=>move(-.14,0),ArrowRight:()=>move(.14,0),ArrowUp:()=>move(0,.1),ArrowDown:()=>move(0,-.1),
        '+':()=>changeZoom(.86),'=':()=>changeZoom(.86),'-':()=>changeZoom(1.15),Home:reset};
      if(keys[e.key]) {e.preventDefault();keys[e.key]();}
    });
    if('ResizeObserver' in window)new ResizeObserver(schedule).observe(canvas);else window.addEventListener('resize',schedule);
  }
  function showPoster(){
    if(frame)cancelAnimationFrame(frame);
    frame=0;canvas.hidden=true;document.getElementById('survey-poster').hidden=false;
    document.getElementById('survey-tools').hidden=true;count.textContent='ARCHIVE DEPTH STUDY';
    document.getElementById('survey-help').textContent='RECORDED FRAME';
  }
  canvas.addEventListener('webglcontextlost',showPoster);
  async function openStudy(){
    try {
      gl=canvas.getContext('webgl',{alpha:false,antialias:true,powerPreference:'low-power'});
      if(!gl)return;
      const vert=compile(gl.VERTEX_SHADER,`attribute vec3 xyz,rgb;uniform vec3 anchor;uniform vec2 turn;
        uniform float range,aspect,height,radius;varying lowp vec3 ink;
        void main(){vec3 p=xyz-anchor;float cy=cos(turn.x),sy=sin(turn.x),cp=cos(turn.y),sp=sin(turn.y);
          float x=cy*p.x+sy*p.y,forward=-sy*p.x+cy*p.y;float up=sp*forward+cp*p.z;
          float d=range+cp*forward-sp*p.z;float s=2.67;
          gl_Position=vec4(x*s/aspect,up*s,1.0004*d-1.0,d);gl_PointSize=clamp(radius*height*s/max(1.0,d),1.3,15.0);ink=rgb;}`);
      const frag=compile(gl.FRAGMENT_SHADER,`precision mediump float;varying lowp vec3 ink;
        void main(){vec2 q=gl_PointCoord-.5;if(dot(q,q)>.25)discard;gl_FragColor=vec4(ink,1.0);}`);
      program=gl.createProgram();gl.attachShader(program,vert);gl.attachShader(program,frag);gl.linkProgram(program);
      if(!gl.getProgramParameter(program,gl.LINK_STATUS))return;
      location={};for(const name of ['anchor','turn','range','aspect','height','radius'])location[name]=gl.getUniformLocation(program,name);
      for(const name of ['xyz','rgb']){location[name]=gl.getAttribLocation(program,name);gl.enableVertexAttribArray(location[name]);}
      const response=await fetch('./assets/surface-views.json');if(!response.ok)return;const views=await response.json();
      const data=await Promise.all(views.map(async v=>{const r=await fetch('./assets/'+v.file);if(!r.ok)throw Error('Survey unavailable');return [v,parsePLY(await r.arrayBuffer())];}));
      for(const [v,scan] of data){const buffer=gl.createBuffer();buffers.push(buffer);gl.bindBuffer(gl.ARRAY_BUFFER,buffer);gl.bufferData(gl.ARRAY_BUFFER,scan.points,gl.STATIC_DRAW);scans.set(String(v.year),{buffer,amount:scan.amount});}
      const origin=views.find(v=>v.year===1986);anchor=origin.anchor;span=origin.span;
      canvas.hidden=false;document.getElementById('survey-poster').hidden=true;document.getElementById('survey-tools').hidden=false;
      document.getElementById('survey-help').textContent='DRAG TO ORBIT';wire();select(active);
    } catch { showPoster();for(const b of buffers)if(gl)gl.deleteBuffer(b); }
  }
  if('IntersectionObserver' in window){const observer=new IntersectionObserver(entries=>{if(entries.some(e=>e.isIntersecting)){observer.disconnect();openStudy();}},{rootMargin:'180px'});observer.observe(figure);}
  else openStudy();
})();
