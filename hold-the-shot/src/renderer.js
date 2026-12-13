function createRenderer(output, images) {
  const W=800,H=600, S=Sim;
  output.width=W;output.height=H;
  const stage=document.createElement('canvas');stage.width=W;stage.height=H;
  const g=stage.getContext('2d',{alpha:false});
  const {hash,clamp,mix,smooth}=Sim;
  
  function mask(image) {
    const c=document.createElement('canvas');c.width=36;c.height=16;
    const k=c.getContext('2d',{willReadFrequently:true});k.drawImage(image,0,0,36,16);
    const rgba=k.getImageData(0,0,36,16).data, points=[];
    for(let y=0;y<16;y++)for(let x=0;x<36;x++)if(rgba[(y*36+x)*4+3]>128)points.push([(x+.5)/36,(y+.5)/16]);
    return {points,has(u,v){
      return u>=0&&u<1&&v>=0&&v<1&&rgba[(Math.floor(v*16)*36+Math.floor(u*36))*4+3]>128;
    }};
  }
  const masks={bell:mask(images.bellback),ray:mask(images.sailfin),crane:mask(images.crane)};
  const stroke=(x,y,xx,yy,color,width=1)=>{
    g.strokeStyle=color;g.lineWidth=width;g.beginPath();g.moveTo(x,y);g.lineTo(xx,yy);g.stroke();
  };
  function fillPath(points,color) {
    g.beginPath();g.moveTo(...points[0]);for(let i=1;i<points.length;i++)g.lineTo(...points[i]);g.closePath();g.fillStyle=color;g.fill();
  }
  function oval(x,y,rx,ry,color) {
    g.fillStyle=color;g.beginPath();g.ellipse(x,y,Math.max(.05,rx),Math.max(.05,ry),0,0,Math.PI*2);g.fill();
  }
  const cranePlates=(()=> {
    const source=images.crane, w=source.width,h=source.height;
    function plate(boom){
      const c=document.createElement('canvas');c.width=w;c.height=h;
      const d=c.getContext('2d');
      d.drawImage(source,0,0);d.globalCompositeOperation=boom?'destination-in':'destination-out';
      d.fillRect(.30*w,0,.70*w,.555*h);
      return c;
    }
    return [plate(false),plate(true)];
  })();
  function crane(t) {
    const {k,x,y,w,h,angle}=S.craneAt(t);const px=.30*w,py=.53*h;
    g.save();g.beginPath();g.rect(x-2,y-3,260,122);g.clip();g.translate(x,y);
    g.drawImage(cranePlates[0],0,0,w,h);
    g.translate(px,py);g.rotate(angle);g.drawImage(cranePlates[1],-px,-py,w,h);
    if(Math.sin(t*3.6)>.35&&k<.2)oval(w*.953-px,h*.023-py,1.25,.95,'#edc6a6');
    g.restore();
  }
  const dustStamp=document.createElement('canvas');dustStamp.width=dustStamp.height=90;
  const dg=dustStamp.getContext('2d');
  for(let i=0;i<48;i++){
    const a=hash(i+3)*6.283,r=hash(i+71)*26,x=45+Math.cos(a)*r,y=45+Math.sin(a)*r,rad=7+hash(i+24)*13;
    const gr=dg.createRadialGradient(x,y,0,x,y,rad);gr.addColorStop(0,'rgba(143,145,134,.28)');gr.addColorStop(1,'rgba(192,192,181,0)');
    dg.fillStyle=gr;dg.fillRect(x-rad,y-rad,rad*2,rad*2);
  }
  function dust(t) {
    const age=t-S.contact;if(age<0)return;
    for(let i=0;i<47;i++){
      const delay=hash(i+54)*3,a=age-delay;if(a<0)continue;
      const size=(10+Math.min(9,a)*(5+hash(i+70)*4));
      const x=1123+hash(i+17)*90 + a*(hash(i+14)*8+2), y=526-Math.sqrt(a)*(14+hash(i+45)*14);
      g.globalAlpha=clamp(a*1.3,0,1)*clamp(1-a/19,0,1)*.95;g.drawImage(dustStamp,x-size/2,y-size*.78,size,size);
    }
    g.globalAlpha=1;
    for(let i=0;i<28;i++){
      const a=age-hash(i+78)*1.1;if(a<0||a>2.23)continue;
      const x=1151+a*(hash(i+51)-.4)*68,y=447+a*(-33-hash(i+90)*43)+a*a*42;
      if(y<531)stroke(x,y,x+2*Math.sin(i+a*6),y+2.4,'#5c605b',1.3);
    }
  }
  function spray(x,y,t,scale,seed) {
    for(let i=0;i<42;i++){
      const a=(t*(.27+hash(i+2)*.25)+hash(seed+i))%1;
      const d=(hash(i+53)-.5)*2,run=scale*(.1+hash(i+27)*.9);
      const sx=x+d*run*(.34+a*.7),sy=y-Math.sin(Math.PI*a)*(3+hash(i+101)*14)*scale/77;
      g.globalAlpha=(1-a)*.45;oval(sx,sy,1+hash(i+8)*4,1+hash(i+14)*1.4,'#e2e6de');
    }g.globalAlpha=1;
  }
  function birds(t) {
    const fl=smooth(4.4,10.7,t);
    for(let i=0;i<20;i++){
      const x=838+hash(i+23)*190+(i%2?1:-1)*fl*(48+hash(i+9)*135)+t*1.45;
      const y=502-hash(i+75)*10-fl*(55+hash(i+29)*76)-14*fl*Math.sin(t*.55+i);
      const flap=Math.sin(t*(4+hash(i)*3)+i)*2;
      stroke(x-3,y+flap,x,y+1.1,'#434c4d',.8);stroke(x,y+1.1,x+3,y+flap,'#434c4d',.8);
    }
  }
  function ship(t) {
    const x=957+t*2.25,y=559+.35*Math.sin(t*1.4),w=62,h=w*images.ferry.height/images.ferry.width;
    g.save();
    for(let i=0;i<25;i++){
      const v=i/25;
      stroke(x-22-v*37,y+(hash(i)*1.5+v*2),x-21-v*35,y+1+v*2,'rgba(222,225,217,.55)',.55);
    }
    g.globalAlpha=.28;g.translate(x,y+.6);g.scale(1,-.19);g.drawImage(images.ferry,-w/2,-h,w,h);g.restore();
    g.drawImage(images.ferry,x-w/2,y-h,w,h);
  }
  function prepareCreature(img,tint) {
    const c=document.createElement('canvas');c.width=img.width;c.height=img.height;
    const d=c.getContext('2d');d.drawImage(img,0,0);
    d.globalCompositeOperation='source-atop';d.fillStyle=tint;d.fillRect(0,0,c.width,c.height);
    return c;
  }
  const bellPlate=prepareCreature(images.bellback,'rgba(141,154,151,.16)');
  const rayPlate=prepareCreature(images.sailfin,'rgba(141,154,151,.21)');
  function drawCreature(image,box,t,type) {
    const strips=52,sw=image.width/strips;
    for(let i=0;i<strips;i++){
      const u=(i+.5)/strips;
      if(type==='ray'){
        const wing=Math.pow(Math.abs(u-.34)/.66,1.4);
        const lift=wing*(Math.sin(t*1.55+.3)*17+6*Math.sin(t*.7))+u*u*Math.sin(t*2.4-u*5)*6;
        const stretch=1+.09*Math.sin(t*1.55)*wing;
        g.drawImage(image,i*sw,0,sw,image.height,box.x+i*box.w/strips,box.y+lift,box.w/strips+.30,box.h*stretch);
      }else{
        // Upper shell rolls slowly; lower rows slide with alternating footfalls.
        const walk=t*1.9,roll=1.8*Math.sin(t*1.25+u*.8),heel=Math.sin(walk+u*15);
        const cut=.60,base=box.y+roll;
        g.drawImage(image,i*sw,0,sw,image.height*cut,box.x+i*box.w/strips,base,box.w/strips+.28,box.h*cut+.5);
        for(let j=0;j<4;j++){
          const q=j/4,v=cut+(1-cut)*q,st=(1-cut)/4;
          g.drawImage(image,i*sw,v*image.height,sw,st*image.height,box.x+i*box.w/strips+q*q*heel*5,base+v*box.h-Math.max(0,heel)*q*2.3,box.w/strips+.45,st*box.h+1);
        }
      }
    }
  }
  function waterContact(t,box){
    const x=box.x+box.w*.5;
    // Short, horizontally displaced fragments of the animal reflected in broken water.
    for(let j=0;j<17;j++){
      const d=j/17,src=Math.max(0,Math.min(.95,(Sim.water-box.y)/box.h-d*.61));
      g.globalAlpha=.23*(1-d);
      g.drawImage(bellPlate,0,src*bellPlate.height,bellPlate.width,5,box.x+Math.sin(t*1.5+j*2.7)*(1+j*.47),Sim.water+1+j*1.27,box.w,.8+d*.7);
    }
    g.globalAlpha=1;
    for(let i=0;i<64;i++){
      const u=hash(i+65),wx=box.x+box.w*u+6*Math.sin(i+t*.7);
      const y=Sim.water-.8+hash(i+70)*4;
      stroke(wx,y,wx+2+hash(i+92)*7,y-.3,'rgba(202,209,201,.45)',.68);
    }
    const emergence=1-smooth(4,9,t);
    spray(x,Sim.water,t,60+80*emergence,23);
  }
  function sheds(t) {
    const breaks=smooth(17.0,19.6,t);
    for(let i=0;i<3;i++){
      const x=1161+24*i,y=526,drop=breaks*(12-i*3);
      g.save();g.translate(x,y);g.rotate(breaks*(.21-i*.13));g.translate(0,drop);
      g.beginPath();g.moveTo(-13,0);g.lineTo(-13,-11);g.lineTo(-3,-17);g.lineTo(13,-12);g.lineTo(13,0);g.closePath();g.clip();
      g.drawImage(images.harbor,1580+i*45,466,95,59,-16,-18,32,19);g.restore();
    }
  }
  function impactSpray(t) {
    const a=t-16.4;if(a<0||a>3.8)return;
    for(let i=0;i<115;i++){
      const delay=hash(i+1)*.6,age=a-delay;if(age<0)continue;
      const vx=(hash(i+25)-.45)*55,vy=-25-hash(i+39)*73;
      const x=1105+age*vx,y=Sim.water+age*vy+age*age*31;
      if(y>Sim.water)continue;
      g.globalAlpha=clamp(1-age/3,0,1)*.70;
      stroke(x,y,x-vx*.018,y-(vy+age*62)*.024,'#dce2da',.7+hash(i+11)*1.3);
    }g.globalAlpha=1;
  }
  function sea(t) {
    // Re-sample shallow bands of the same water surface so the coast stays fixed.
    for(let i=0;i<32;i++){
      const y=535+i*7.6,depth=(y-535)/243,dx=Math.sin(t*.8+i*1.7)*depth*3.3;
      g.drawImage(images.harbor,3,y,2014,7.8,3+dx,y+.33*Math.sin(i+t)*depth,2014,7.95);
    }
  }
  const scene=document.createElement('canvas');scene.width=W;scene.height=H;
  let gl;
  try {gl=scene.getContext('webgl',{alpha:false,antialias:false,preserveDrawingBuffer:true,powerPreference:'low-power'})}catch(_){}
  let paintGrade=null;
  if(gl)try {paintGrade=createGrade(gl,stage)}catch(error){console.warn('Using canvas film grade.',error.message)}
  const out=output.getContext('2d',{alpha:false}), grain=document.createElement('canvas');grain.width=grain.height=128;
  const ng=grain.getContext('2d'),pix=ng.createImageData(128,128);
  for(let i=0;i<pix.data.length;i+=4){const c=hash(i)*255;pix.data[i]=pix.data[i+1]=pix.data[i+2]=c;pix.data[i+3]=255}
  ng.putImageData(pix,0,0);
  function draw(t,camera,era,{archive=false,standby=false}={}) {
    const tv=era==='1986', n=Math.floor(t*(tv?29.97:24));
    const p=S.pose(t),v=S.view(camera),scale=W/v.w;
    g.setTransform(1,0,0,1,0,0);g.fillStyle='#92a4aa';g.fillRect(0,0,W,H);
    const amp=(tv?.55:.26)*camera.z;
    g.setTransform(scale,0,0,scale,-v.x*scale+amp*Math.sin(t*2.9),-v.y*scale+amp*Math.sin(t*2.17));
    g.drawImage(images.harbor,-2,-1,2024,780);sea(t);
    g.save();g.beginPath();g.rect(-100,0,2400,S.water);g.clip();
    drawCreature(bellPlate,p.bell,t,'bell');g.restore();
    waterContact(t,p.bell);
    g.save();drawCreature(rayPlate,p.ray,t,'ray');g.restore();
    birds(t);sheds(t);crane(t);impactSpray(t);dust(t);ship(t);
    g.setTransform(1,0,0,1,0,0);
    if(paintGrade){paintGrade(t,tv);out.drawImage(scene,0,0)}
    else {
      out.filter=tv?'saturate(.64) contrast(.97)':'grayscale(1) contrast(1.22)';
      out.drawImage(stage,0,0);out.filter='none';
      out.save();out.globalAlpha=tv?.036:.095;out.fillStyle=out.createPattern(grain,'repeat');out.translate(n%100,n%67);out.fillRect(-100,-100,W+100,H+100);out.restore();
    }
    if(archive&&tv){
      out.save();out.shadowColor='#1a2326';out.shadowBlur=3;out.fillStyle='rgba(238,236,214,.85)';
      out.font='bold 17px monospace';out.fillText('SBC  8',W-108,44);
      if(t<4||t>25){out.font='16px monospace';out.fillText('塩崎港   SHIOSAKI',41,H-36)}
      out.restore();
    }
    if(camera.blind>.5){
      out.fillStyle='rgba(18,18,17,.93)';out.fillRect(0,0,W,H);
    }
  }
  return {draw,masks};
}

function createGrade(gl,stage) {
  const vertex='attribute vec2 pos;varying vec2 uv;void main(){uv=vec2(pos.x*.5+.5,.5-pos.y*.5);gl_Position=vec4(pos,0.,1.);}';
  const fragment=`precision highp float;
  varying vec2 uv;uniform sampler2D pic;uniform sampler2D previous;uniform float fieldBlend;uniform float frame;uniform float tv;
  float rnd(vec2 p){return fract(sin(mod(dot(p,vec2(12.9898,78.233)),3.14159))*43758.5453);}
  float luma(vec3 c){return dot(c,vec3(.299,.587,.114));}
  void main(){
    vec2 p=uv;
    float jitter=sin(frame*.54)*.00045+sin(frame*1.7)*.00029;
    if(tv<.5){p+=vec2(jitter,cos(frame*.7)*.00048);}else{
      p.x+=sin(p.y*68.+frame*.29)*.00035;
      float bottom=smoothstep(.976,.994,p.y);
      p.x+=bottom*(.003+.002*sin(frame*.58));
    }
    vec3 c=texture2D(pic,p).rgb;
    if(tv>.5&&fieldBlend>0.){
      float odd=mod(floor(p.y*480.),2.);
      c=mix(c,texture2D(previous,p).rgb,fieldBlend*odd);
    }
    float y=luma(c);float grain=rnd(floor(p*vec2(795.,590.))+vec2(mod(frame*23.,937.),mod(frame*31.,887.)))-.5;
    vec3 result;
    if(tv>.5){
      vec3 ca=(texture2D(pic,p+vec2(.0032,.0002)).rgb+texture2D(pic,p+vec2(.0016,0.)).rgb+c)*.333333;
      vec3 cb=ca-vec3(luma(ca));float yy=.84*y+.16*luma(texture2D(pic,p+vec2(.0013,0.)).rgb);
      result=vec3(yy)+cb*.72;result=result*vec3(.965,1.006,.99)+vec3(.009,.018,.014);
      result+=grain*.027;result*=.985+.015*sin(p.y*3.14159*478.);
    }else{
      float gray=smoothstep(.055,.94,y);gray=mix(gray,y,.28);
      gray+=grain*(.045+.085*sqrt(max(gray*(1.-gray),0.)))+(rnd(vec2(frame,12.))-.5)*.009;
      result=vec3(gray)*vec3(1.,.994,.975);
    }
    vec2 edge=(uv-.5)*vec2(1.,.87);result*=1.-.41*dot(edge,edge);
    gl_FragColor=vec4(clamp(result,0.,1.),1.);
  }`;
  function compile(type,src){const s=gl.createShader(type);gl.shaderSource(s,src);gl.compileShader(s);if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(s));return s}
  const program=gl.createProgram();gl.attachShader(program,compile(gl.VERTEX_SHADER,vertex));gl.attachShader(program,compile(gl.FRAGMENT_SHADER,fragment));gl.linkProgram(program);
  if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw Error(gl.getProgramInfoLog(program));
  gl.useProgram(program);const b=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,b);gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
  const pos=gl.getAttribLocation(program,'pos');gl.enableVertexAttribArray(pos);gl.vertexAttribPointer(pos,2,gl.FLOAT,false,0,0);
  function videoTexture(){const tex=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,tex);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);
  gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,stage.width,stage.height,0,gl.RGBA,gl.UNSIGNED_BYTE,null);
  return tex;}
  const textures=[videoTexture(),videoTexture()];
  gl.uniform1i(gl.getUniformLocation(program,'pic'),0);gl.uniform1i(gl.getUniformLocation(program,'previous'),1);
  const field=gl.getUniformLocation(program,'fieldBlend');
  const frame=gl.getUniformLocation(program,'frame'),era=gl.getUniformLocation(program,'tv');
  let lastTime=-10,lastTV=false,index=0;
  return (t,tv)=>{gl.viewport(0,0,stage.width,stage.height);
    index=1-index;gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,textures[index]);gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,gl.RGBA,gl.UNSIGNED_BYTE,stage);
    gl.activeTexture(gl.TEXTURE1);gl.bindTexture(gl.TEXTURE_2D,textures[1-index]);
    const dt=t-lastTime, interleave=tv&&lastTV&&dt>0&&dt<.095;
    gl.uniform1f(field,interleave?Math.min(.58,1/(60*dt)):0);lastTime=t;lastTV=tv;
    gl.uniform1f(frame,Math.floor(t*(tv?29.97:24)));gl.uniform1f(era,tv?1:0);gl.drawArrays(gl.TRIANGLE_STRIP,0,4);};
}
