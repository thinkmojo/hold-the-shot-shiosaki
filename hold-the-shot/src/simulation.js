const Sim = (() => {
  const duration = 30, aspect = 4 / 3, wide = 950, water = 535;
  const clamp = (x, lo, hi) => Math.max(lo, Math.min(hi, x));
  const mix = (a, b, k) => a + (b - a) * k;
  const smooth = (a, b, x) => {const q = clamp((x-a)/(b-a),0,1); return q*q*(3-2*q)};
  const hash = n => {const v = Math.sin(n*19.517+38.78)*17359.91; return v-Math.floor(v)};
  const marks = [
    {name:'The breach', start:2.8, end:8, needed:1},
    {name:'First contact', start:15.4, end:17.8, needed:.52},
    {name:'The falling crane', start:17.1, end:21.6, needed:1}
  ];
  const contact=16.4, crashSound=contact+8.7;
  function keyframed(t, keys) {
    if(t<=keys[0][0])return keys[0][1];
    for(let i=1;i<keys.length;i++)if(t<keys[i][0])return mix(keys[i-1][1],keys[i][1],smooth(keys[i-1][0],keys[i][0],t));
    return keys[keys.length-1][1];
  }
  const flightX=[[0,2135],[7.5,2010],[12.5,1510],[16.4,1157],[20.7,830],[25.8,536],[30,260]];
  const flightY=[[0,226],[7.5,186],[12.5,236],[16.4,408],[19,286],[24,178],[30,152]];
  function pose(t) {
    const rise=smooth(.4,5.7,t), hit=smooth(contact,contact+.32,t)*(1-smooth(contact+.32,18.3,t));
    const x=703+16.35*t+10*Math.sin(t*.26);
    const bh=138+4*Math.sin(t*1.24)+6*hit, by=water-bh*(.12+.79*rise)+8*hit;
    const rayX=keyframed(t,flightX), rayY=keyframed(t,flightY);
    const rw=335+63*smooth(10,17,t)-74*smooth(20,30,t);
    return {bell:{x:x-157,y:by,w:314,h:bh}, ray:{x:rayX-rw*.5,y:rayY+7*Math.sin(t*.7),w:rw,h:rw*.324},hit,rise};
  }
  function view(cam) {
    const w=wide/cam.z,h=w/aspect;
    const x=clamp(cam.x,w/2,2020-w/2), y=clamp(cam.y,h/2,778-h/2);
    return {x:x-w/2,y:y-h/2,w,h};
  }
  const initial=()=>({x:820,y:398,z:1.5,blind:0});
  const sampleX=[[0,740],[4,770],[7,819],[9.3,880],[12.5,1360],[15.5,1114],[17.6,1135],[20.4,1146],[22.7,1070],[25.4,986],[28,1170],[30,1206]];
  const sampleY=[[0,430],[6.5,449],[9,389],[12.3,321],[16.3,423],[19.7,445],[23.6,391],[27.4,423],[30,427]];
  const sampleZ=[[0,1.45],[4.8,2.25],[7,2.4],[10,1.35],[12.5,1.68],[16,2.45],[19,2.1],[23,1.27],[26.2,1.25],[29,1.95]];
  function sampleCamera(t,era) {
    const film=era==='1946';
    let z=keyframed(t,sampleZ), blind=0;
    if(film) {
      z=t<3.2?1.5:t<9.1?2.5:t<14.2?1.5:t<19.9?2.5:1.5;
      for(const cut of [3.2,9.1,14.2,19.9])if(t>=cut&&t<cut+.24)blind=1;
    }
    return {x:keyframed(t,sampleX)+2.8*Math.sin(t*1.38),y:keyframed(t,sampleY)+1.6*Math.sin(t*1.67),z,blind};
  }
  function cue(t,era) {
    if(t<6.6)return era==='1946'?'West quay. Watch the waterline.':'West quay. Give me the waterline.';
    if(t<11.3)return 'The gulls are lifting. Check the eastern sky.';
    if(t<16.4)return 'Two creatures. Keep both in the shot.';
    if(t<20.8)return 'The crane is going over. Hold on the pier.';
    if(t<25.15)return 'Keep rolling. The sound is still on its way.';
    return 'Sound reached the roof. Stay with the harbor.';
  }
  function craneAt(t){
    const k=smooth(contact+.43,19.17,t);
    const bounce=t>19.17?Math.sin((t-19.17)*6)*Math.exp(-(t-19.17)*1.7)*.047:0;
    return {x:1088,y:414,w:178,h:119,angle:k*1.04+bounce,k};
  }
  function analyze(t,cam,masks) {
    if(cam.blind>.5)return {bell:0,ray:0,pier:0,rate:0};
    const v=view(cam),p=pose(t),crane=craneAt(t);
    const cos=Math.cos(crane.angle),sin=Math.sin(crane.angle);
    function behindCrane(x,y){
      const dx=x-crane.x,dy=y-crane.y;
      if(dx<0||dx>crane.w*1.3||dy<0||dy>crane.h)return false;
      const u=dx/crane.w,v=dy/crane.h;
      if((u<.30||v>.555)&&masks.crane.has(u,v))return true;
      const px=.30*crane.w,py=.53*crane.h;
      const lu=((dx-px)*cos+(dy-py)*sin+px)/crane.w;
      const lv=(-(dx-px)*sin+(dy-py)*cos+py)/crane.h;
      return lu>=.30&&lv<=.555&&masks.crane.has(lu,lv);
    }
    function framed(box, shape, waterClip) {
      let count=0, available=0;
      for(const pt of shape.points){
        const x=box.x+pt[0]*box.w,y=box.y+pt[1]*box.h;
        if(waterClip&&y>water)continue;
        available++;
        if(x<v.x||x>v.x+v.w||y<v.y||y>v.y+v.h||behindCrane(x,y))continue;
        if(waterClip&&masks.ray.has((x-p.ray.x)/p.ray.w,(y-p.ray.y)/p.ray.h))continue;
        count++;
      }
      const fill=count/shape.points.length*box.w*box.h/(v.w*v.h);
      return available ? count/available*Math.sqrt(clamp(fill/.18,0,1))*Math.min(1,available/(shape.points.length*.58)) : 0;
    }
    const bell=framed(p.bell,masks.bell,true),ray=framed(p.ray,masks.ray,false);
    const pier=clamp(1-Math.abs((1140-v.x)/v.w-.5)*1.8,0,1)*clamp(1-Math.abs((474-v.y)/v.h-.5)*1.8,0,1);
    return {bell,ray,pier,rate:(Math.max(bell,ray)*20+Math.min(bell,ray)*14)};
  }
  function cameraAt(track,t) {
    if(!track.length)return initial();
    let lo=0,hi=track.length-1;
    while(lo<hi){const m=(lo+hi+1)>>1;if(track[m][0]<=t)lo=m;else hi=m-1}
    const a=track[lo],b=track[Math.min(lo+1,track.length-1)],k=b[0]===a[0]?0:clamp((t-a[0])/(b[0]-a[0]),0,1);
    return {x:mix(a[1],b[1],k),y:mix(a[2],b[2],k),z:mix(a[3],b[3],k),blind:a[4]};
  }
  function newScore(){return {base:0,coverage:0,held:[0,0,0],shots:[false,false,false]}}
  function credit(s,t,dt,a){
    s.base+=a.rate*dt;if(Math.max(a.bell,a.ray)>.22)s.coverage+=dt;
    const eligible=[a.bell>.48,a.bell>.38&&a.ray>.38,a.pier>.5&&a.bell>.24];
    marks.forEach((m,i)=>{
      if(t>=m.start&&t<=m.end&&eligible[i])s.held[i]+=dt;
      if(s.held[i]>=m.needed)s.shots[i]=true;
    });
  }
  const total=s=>Math.round(s.base)+s.shots.filter(Boolean).length*100;
  return {duration,aspect,wide,water,clamp,mix,smooth,hash,marks,contact,crashSound,pose,craneAt,view,initial,sampleCamera,cue,analyze,cameraAt,newScore,credit,total};
})();
