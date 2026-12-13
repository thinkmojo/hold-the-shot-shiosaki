"""Author the two Shiosaki animal meshes. Python 3, standard library only.

Positions are in unit length or wingspan, Y up and +X toward the muzzle. Output
is a compact, deterministic rest mesh with two bone influences and surface
attributes per vertex. The Unity reader in HarborCreatureRig.cs owns skinning.
"""
import math
import os
import tempfile
from contextlib import contextmanager
import random
import struct
import zlib
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE.parent.parent / 'Assets' / 'Resources' / 'Creatures'
TAU = 2 * math.pi
SIN, COS, PI = math.sin, math.cos, math.pi


@contextmanager
def output_file(path):
    # The Unity AssetDatabase can refresh while an artist rebuilds the meshes.
    # Publishing by atomic rename keeps every observed asset independently valid.
    output=tempfile.NamedTemporaryFile(dir=path.parent,suffix='.tmp',delete=False)
    temp=Path(output.name)
    try:
        with output:
            yield output
        temp.chmod(0o644)
        os.replace(temp,path)
    finally:
        temp.unlink(missing_ok=True)


def mix(x, y, t):
    return x + (y - x) * t


def vec(a, b, t):
    return tuple(mix(x, y, t) for x, y in zip(a, b))


def add(a, b):
    return tuple(x + y for x, y in zip(a, b))


def sub(a, b):
    return tuple(x - y for x, y in zip(a, b))


def mul(a, k):
    return tuple(x * k for x in a)


def dot(a, b):
    return sum(x*y for x, y in zip(a, b))


def cross(a, b):
    return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])


def norm(a):
    r = math.sqrt(dot(a, a))
    return tuple(x / r for x in a) if r > 1e-12 else (0, 1, 0)


def clamp(x, a=0, b=1):
    return max(a, min(b, x))


def smooth(a, b, v):
    t = clamp((v-a)/(b-a))
    return t*t*(3-2*t)


def rgb(c):
    return tuple(int(c[i:i+2], 16) for i in (0,2,4))


def tint(color, k):
    return tuple(clamp(round(c*k), 0, 255) for c in color)


def interp(keys, t):
    for i in range(1,len(keys)):
        if t <= keys[i][0]:
            a,b=keys[i-1],keys[i]
            f=clamp((t-a[0])/(b[0]-a[0]))
            return vec(a[1:],b[1:],f)
    return keys[-1][1:]


def shades(x, y, z):
    return .95+.035*SIN(61*x+12*SIN(17*z))+.023*SIN(173*y+29*z)+.027*COS(93*z+17*x)


def photo_projection(species, p, n, weight, glows):
    """UVs into the original station specimen plates. Profile anatomy has a
    controlled contribution; single-view details fade on grazing surfaces."""
    x,y,z=p
    primary=weight[0] if weight[2]>=.5 else weight[1]
    if species=='Bellback':
        if primary=='Shell':
            px=clamp(.465+1.042*(x+.045),.025,.884)
            top=interp([(0,.57),(.10,.415),(.2,.281),(.32,.14),(.42,.062),(.50,.023),
                        (.58,.044),(.71,.129),(.82,.249),(.88,.34),(1,.53)],px)[0]
            bottom=interp([(0,.635),(.1,.603),(.20,.498),(.30,.52),(.45,.59),(.55,.54),
                           (.67,.45),(.77,.5),(.84,.41),(.90,.39),(1,.56)],px)[0]
            # Profile dome at this projected x and central ridge height.
            fraction=clamp(abs((x+.048)/.379)); crown=.220+.239*max(.001,1-fraction**1.70)**1.1
            low=.213+.024*clamp((x+.045)/.32,-1,1)
            v0=clamp((y-low)/max(.018,crown-low))
            py=mix(bottom-.015,top+.025,v0)
            strength=(.43+.38*abs(n[2]))*(1-.63*smooth(.36,.47,y))
        elif primary in ('Head','Neck','Jaw'):
            px=.747+(x-.305)*1.20
            py=.505-(y-.269)*1.72
            strength=.46+.40*abs(n[2])
        elif primary.endswith(('Hip','Knee','Foot')):
            front=primary.startswith('F'); t=clamp(1-y/.246)
            center=interp([(0,.179 if front else -.203),(.5,.149 if front else -.157),(1,.228 if front else -.213)],t)[0]
            px=(mix(.633,.595,t) if front else mix(.195,.143,t))+(x-center)*.92
            py=.477+t*.45
            strength=.55+.27*abs(n[2])
        elif primary.startswith('Tail'):
            px=.11+(x+.36)*.48;py=.59-(y-.19)*1.48;strength=.31
        else:
            px=.45+(x+.045)*.9;py=.57-(y-.22)*1.14;strength=.35
    elif primary.startswith('Wing'):
        u=clamp((abs(z)-.036)/.464)
        lead=.147-.336*u**1.60+.050*SIN(PI*u)
        chord=(.311+.094*SIN(PI*u)-.105*u)*(max(.00002,1-u**2.18))**.8
        v=clamp((lead-x)/max(.001,chord))
        px=mix(.46,.975,u)+.014*(v-.5)*SIN(PI*u)
        top=interp([(.44,.53),(.51,.45),(.59,.326),(.69,.202),(.79,.106),(.9,.055),(.97,.035),(1,.02)],px)[0]
        bottom=interp([(.44,.83),(.51,.81),(.59,.712),(.69,.605),(.79,.475),(.90,.19),(.97,.07),(1,.025)],px)[0]
        py=mix(top+.011,bottom-.012,v)
        strength=(.55 if n[1]>.1 else .34)*(.40+.60*smooth(.06,.32,u))
    elif primary.startswith('Tail'):
        px=.55+(-x-.137)*.70;py=.783+(z*.36)+.016*SIN(17*x);strength=.20
    else:
        px=.47-(x+.07)*.90
        py=.523-y*1.76
        strength=.42+.30*abs(n[2])
    final=.18 if glows>.12 else 1
    return clamp(px),clamp(1-py),clamp(strength*final)


class Skin:
    def __init__(self, name):
        self.name=name
        self.bones=[]
        self.bindex={}
        self.vertices=[]
        self.normals=[]
        self.tris=[]
        self.random=random.Random(103 if name=='Bellback' else 386)

    def bone(self,name,parent,pos):
        self.bindex[name]=len(self.bones)
        self.bones.append((name,-1 if parent is None else self.bindex[parent],tuple(pos)))
        return name

    def surface(self, rings, sides, fn):
        """fn returns rest position, outward direction, color, roughness, emission, weights."""
        base=len(self.vertices)
        for i in range(rings+1):
            for j in range(sides+1):
                pos,n,col,rough,glow,weight=fn(i/rings,j/sides)
                if isinstance(weight,str): weight=(weight,weight,1)
                self.vertices.append((pos,col,rough,glow,weight))
                self.normals.append(norm(n))
        for i in range(rings):
            for j in range(sides):
                a=base+i*(sides+1)+j
                b=a+sides+1
                for inds in [(a,b,a+1),(a+1,b,b+1)]:
                    p,q,r=[self.vertices[k][0] for k in inds]
                    face=cross(sub(q,p),sub(r,p))
                    if dot(face,face)<1e-22:continue
                    if dot(face,add(add(self.normals[inds[0]],self.normals[inds[1]]),self.normals[inds[2]]))<0:
                        inds=(inds[0],inds[2],inds[1])
                    self.tris.extend(inds)

    def ellipsoid(self,center,scale,basecolor,weight,rings=9,sides=16,rough=.55,glow=0,pitch=0):
        def shape(u,v):
            phi=(u-.5)*PI; a=v*TAU
            nn=(COS(phi)*COS(a),SIN(phi),COS(phi)*SIN(a))
            pt=tuple(nn[k]*scale[k] for k in range(3))
            n=norm(tuple(nn[k]/max(.0001,scale[k]) for k in range(3)))
            if pitch:
                pt=(pt[0]*COS(pitch)-pt[1]*SIN(pitch),pt[0]*SIN(pitch)+pt[1]*COS(pitch),pt[2])
                n=(n[0]*COS(pitch)-n[1]*SIN(pitch),n[0]*SIN(pitch)+n[1]*COS(pitch),n[2])
            p=add(center,pt);return p,n,tint(basecolor,shades(*p)),rough,glow,weight
        self.surface(rings,sides,shape)

    def pipe(self,points,radii,col,weights,sides=9,rough=.51,glow=0,radial=1):
        # Two axes remain stable along the strip even on vertical segments.
        def get(i):return points[int(clamp(i,0,len(points)-1))]
        def shape(u,v):
            i=round(u*(len(points)-1)); p=get(i)
            tangent=norm(sub(get(i+1),get(i-1)))
            reference=(0,0,1) if abs(tangent[2])<.86 else (1,0,0)
            axis=norm(cross(tangent,reference)); side=norm(cross(tangent,axis));theta=v*TAU
            a,b=radii[i] if isinstance(radii[i],tuple) else (radii[i],radii[i]*radial)
            n=norm(add(mul(axis,COS(theta)/max(.00005,a)),mul(side,SIN(theta)/max(.00005,b))))
            pos=add(p,add(mul(axis,COS(theta)*a),mul(side,SIN(theta)*b)))
            w=weights[i] if isinstance(weights,list) else weights
            c=col[i] if isinstance(col,list) else col
            return pos,n,tint(c,shades(*pos)),rough,glow,w
        self.surface(len(points)-1,sides,shape)

    def body(self,keys,cols,bone,rings=28,sides=28,rough=.6,groove=0):
        def shape(u,v):
            x,y,ry,rz=interp(keys,u)
            a=v*TAU;h=COS(a); corr=1+groove*SIN(9*a+3*u)*SIN(PI*u)
            pos=(x,y+ry*h*corr,rz*SIN(a)*corr)
            e=.001
            up=interp(keys,clamp(u+e));dn=interp(keys,clamp(u-e))
            tang=norm((up[0]-dn[0],up[1]-dn[1]+(up[2]-dn[2])*h,(up[3]-dn[3])*SIN(a)))
            n=norm(cross(tang,(0,ry*SIN(a),-rz*COS(a))))
            if dot(n,(0,h,SIN(a)))<0:n=mul(n,-1)
            color=vec(cols[0],cols[1],smooth(-.75,.68,h))
            return pos,n,tint(color,shades(*pos)),rough,0,bone(u) if callable(bone) else bone
        self.surface(rings,sides,shape)

    def save(self):
        OUT.mkdir(parents=True,exist_ok=True)
        assert len(self.vertices)<65536,(self.name,len(self.vertices))
        with output_file(OUT/(self.name+'.bytes')) as f:
            f.write(struct.pack('<IH',0x32524353,len(self.bones)))
            for name,parent,pos in self.bones:
                f.write(struct.pack('<B',len(name)));f.write(name.encode());f.write(struct.pack('<h3f',parent,*pos))
            f.write(struct.pack('<ii',len(self.vertices),len(self.tris)))
            for vertex,normal in zip(self.vertices,self.normals):
                p,c,r,g,w=vertex
                # Unity expects the influences in descending weight order.
                if w[2]<.5: w=(w[1],w[0],1-w[2])
                uvx,uvy,blend=photo_projection(self.name,p,normal,w,g)
                f.write(struct.pack('<6f8B2HB',*p,*normal,*(int(clamp(round(v),0,255)) for v in c),
                                    round(clamp(r)*255),round(clamp(g)*255),self.bindex[w[0]],self.bindex[w[1]],round(clamp(w[2])*255),
                                    round(uvx*65535),round(uvy*65535),round(blend*255)))
            f.write(struct.pack('<'+'H'*len(self.tris),*self.tris))
        print(f'{self.name}: {len(self.vertices):,} vertices / {len(self.tris)//3:,} triangles / {len(self.bones)} bones')


def weighted_chain(prefix,segments,u):
    q=clamp(u)*(segments-1)
    n=min(segments-1,int(q));m=min(segments-1,n+1)
    return (prefix+str(n),prefix+str(m),1-(q-n))


def shell_point(u,v):
    # Elliptical mantle with flutes, growth ledges, and a hanging scalloped skirt.
    a=v*TAU
    radial=u**.92
    flute=(.5+.5*COS(13*a+1.6*u+1.1*SIN(3*a)))**2.7
    rim=.023*flute*smooth(.28,1,u)
    x=-.048+.367*radial*COS(a)+.042*(1-u)**2
    z=.233*radial*SIN(a)
    # The outer shelf flares down over the shoulder. Its lowered lobes are
    # visible in the outline long before the camera can resolve a barnacle.
    base=.220+.028*COS(a)-.040*flute*u**2.5+.008*SIN(5*a+.9)*u**3
    y=base+.239*(max(0,1-u**1.7))**1.10
    y+=.017*(SIN(2*a+.54)+.47*COS(5*a-.8))*SIN(PI*u)
    y+=.026*flute*SIN(PI*u)**.8+.009*flute*u+.0015*SIN(86*u+2*SIN(7*a))*(.3+.7*u)
    x+=(rim+.002*SIN(u*83))*COS(a)
    z+=(rim+.002*SIN(u*83))*SIN(a)
    return (x,y,z)


def shell_normal(u,v):
    du=sub(shell_point(min(.99999,u+.002),v),shell_point(max(.00001,u-.002),v))
    dv=sub(shell_point(max(.001,u),v+.0008),shell_point(max(.001,u),v-.0008))
    n=norm(cross(dv,du))
    return n if n[1]>=0 else mul(n,-1)


def barnacle(s,p,n,r,elong,rotation,col):
    # The paired rims and recessed dark throat catch highlights at telephoto.
    ref=norm(cross(n,(1,.03,0))); oth=norm(cross(n,ref))
    def fn(u,v):
        level=round(u*3)
        ring=[(.99,-.06),(.83,.36),(.52,.66),(.32,.18)][level]
        a=v*TAU+rotation
        base=add(mul(ref,COS(a)*elong),mul(oth,SIN(a)))
        radial=ring[0]*(1+.09*SIN(5*a))
        pt=add(p,add(mul(base,r*radial),mul(n,r*ring[1])))
        normal=norm(add(mul(base,1 if level<2 else -.57),mul(n,.3 if level<2 else 1)))
        shade=[.65,.9,1.19,.32][level]
        return pt,normal,tint(col,shade),.66 if level<2 else .38,0,'Shell'
    s.surface(3,7,fn)


def mantle_plate(s,u,v,wide,long,thick,skew,col):
    # Each limpet-like scute lies on the curved shell and leans toward the rim.
    rng=s.random
    seed=rng.uniform(0,9)
    def plate(r,t):
        a=t*TAU
        irregular=1+.09*SIN(3*a+seed)+.06*COS(5*a-seed*.62)
        du=long*(COS(a)+.22*SIN(a)+.17)*r*irregular
        dv=wide*(SIN(a)+skew*COS(a))*r*irregular
        uu=clamp(u+du,.027,.99);vv=v+dv
        p=shell_point(uu,vv);n=shell_normal(uu,vv)
        shelf=interp([(0,.61),(.34,1),(.74,.78),(.88,.61),(1,-.13)],r)[0]
        shelf*=1+.17*COS(a)+.13*SIN(3*a+seed)
        p=add(p,mul(n,shelf*thick))
        duv=norm(sub(shell_point(clamp(uu+.002,.001,1),vv),shell_point(clamp(uu-.002,.001,1),vv)))
        dside=norm(sub(shell_point(uu,vv+.001),shell_point(uu,vv-.001)))
        rim=1.06*smooth(.74,1,r)-.15*(1-r)
        outward=norm(add(n,add(mul(duv,rim*COS(a)),mul(dside,rim*SIN(a)))))
        shade=.86+.20*SIN(a)*r+.13*smooth(.5,.83,r)-.39*smooth(.83,1,r)
        return p,outward,tint(col,shade),.48+.18*r,0,'Shell'
    s.surface(5,11,plate)


def cheek_plate(s,c,rx,ry,depth,side,col,bone):
    def plate(r,v):
        a=v*TAU
        dx=rx*r*(COS(a)+.34*SIN(a))*(1+.07*COS(3*a))
        dy=ry*r*SIN(a)
        bulge=depth*(1-r**2.15)
        p=(c[0]+dx,c[1]+dy,side*(c[2]+bulge+.14*dy-.10*dx))
        n=norm((.28*r*COS(a),.34*r*SIN(a),side))
        line=.85+.19*COS(a-.4)*r+.09*SIN(a*2.1)-.27*smooth(.8,1,r)
        return p,n,tint(col,line),.52,0,bone
    s.surface(5,15,plate)


def bellback():
    s=Skin('Bellback');rng=s.random
    s.bone('Body',None,(0,.22,0));s.bone('Shell','Body',(-.035,.257,0))
    s.bone('Neck','Body',(.22,.23,0));s.bone('Head','Neck',(.331,.255,0));s.bone('Jaw','Head',(.348,.241,0))
    for i,p in enumerate([(-.269,.218,0),(-.374,.205,0),(-.438,.185,0)]):
        s.bone('Tail'+str(i),'Body' if i==0 else 'Tail'+str(i-1),p)
    s.body([(0,-.35,.237,.015,.022),(.16,-.27,.234,.075,.133),(.39,-.1,.228,.109,.151),
            (.64,.105,.218,.103,.14),(.85,.22,.229,.082,.13),(1,.26,.232,.034,.047)],
           (rgb('4c463b'),rgb('313b35')),'Body',30,30,groove=.07)
    def shell(u,v):
        p=shell_point(u,v);n=shell_normal(u,v);a=v*TAU
        stripes=.52+.25*COS(13*a+1.6*u+1.1*SIN(3*a))+.16*SIN(71*u+2*COS(6*a))+.11*COS(67*p[0]+43*p[2])
        color=vec(rgb('23312f'),rgb('828475'),clamp(stripes))
        edge=smooth(.92,1,u)*(.4+.27*COS(8*a))
        color=vec(color,rgb('b1a58a'),edge)
        lichen=(.5+.5*SIN(71*p[0]+4*COS(59*p[2])+2*SIN(31*p[1])))**4
        color=vec(color,rgb('777654'),.32*lichen)
        return p,n,tint(color,shades(*p)),.47+.19*u,0,'Shell'
    s.surface(40,112,shell)
    def lip(u,v):
        p=shell_point(1,v);a=v*TAU
        q=(-.045+(p[0]+.045)*(1-.11*u),p[1]-.020*SIN(PI*u*.8),p[2]*(1-.14*u))
        n=norm((COS(a)*.5,.23-u*1.7,SIN(a)))
        return q,n,vec(rgb('98917d'),rgb('35413a'),u),.42,0,'Shell'
    s.surface(3,112,lip)
    # The outer edge rolls over a dark, laminated inner rim. It can be seen
    # from below when the kaiju rocks away from the harbor camera.
    def mantle_under(u,v):
        p=shell_point(1,v);a=v*TAU; inset=.11+.39*u
        pos=(-.045+(p[0]+.045)*(1-inset),p[1]-.012+.017*u,p[2]*(1-inset))
        return pos,(COS(a)*.48,-.82,SIN(a)*.45),vec(rgb('766e59'),rgb('313f36'),u),.57,0,'Shell'
    s.surface(3,80,mantle_under)
    # Broad asymmetric countries of worn overlapping plates divide the mantle
    # into readable volcanic slabs at a distance. Exposed channels stay dark.
    for centerU,centerV,count in ((.50,.68,12),(.74,.87,9),(.40,.39,9),(.76,.19,11),(.31,.98,7)):
        for j in range(count):
            u=clamp(rng.gauss(centerU,.12),.10,.90);v=rng.gauss(centerV,.10)
            mantle_plate(s,u,v,rng.uniform(.018,.037),rng.uniform(.060,.117),
                         rng.uniform(.004,.012),rng.uniform(-.35,.35),
                         vec(rgb('50554c'),rgb('787963'),rng.random()))
    for j in range(7):
        u=.10+j*.057;v=.462+.022*SIN(j*1.7)
        mantle_plate(s,u,v,.048,.082,.015+(j==2)*.008,-.35,rgb('535a50'))
    # A broken crescent of calcified rosettes distinguishes the animal's left and right profiles.
    for i in range(116):
        group=i%4
        center=[(.64,.55),(.79,.39),(.39,.70),(.60,.15)][group]
        u=clamp(rng.gauss(center[0],.1),.14,.94);v=(rng.gauss(center[1],.076))%1
        p=shell_point(u,v);n=shell_normal(u,v)
        barnacle(s,p,n,rng.uniform(.0028,.0095),rng.uniform(.75,1.5),rng.random()*TAU,vec(rgb('a3a795'),rgb('6b7467'),rng.random()))
    # Large compressed mantle ridges interrupt the skyline and catch rain light.
    for side in [-1,1]:
        for i in range(5):
            u=.17+.096*i;v=(.43 if side==1 else .57)+(.028 if side==1 else -.028)*i
            p=shell_point(u,v);n=shell_normal(u,v)
            barnacle(s,p,n,.012+(.004 if i==2 else 0),1.45,.3,rgb('747e70'))
    for i in range(15):
        v0=(i+rng.uniform(-.27,.27))/15
        length0=rng.uniform(.036,.092)
        for j in range(rng.randint(3,7)):
            v=v0+rng.uniform(-.009,.009);a=v*TAU;p=shell_point(.992,v)
            length=length0*rng.uniform(.44,1.18); drift=rng.uniform(.003,.016)
            basewidth=rng.uniform(.0023,.0063)
            pts=[p,add(p,(-.001,-length*.20,.001*SIN(a))),add(p,(-drift,-length*.66,.003*SIN(4*a))),
                 add(p,(-drift*.72,-length,.003*COS(a)))]
            col=vec(rgb('454b35'),rgb('777247'),rng.random())
            s.pipe(pts,[(basewidth,basewidth*.54),(basewidth*.65,basewidth*.37),
                        (basewidth*.47,basewidth*.41),(.00024,.00028)],col,'Shell',5,rough=.56)
    # Overlapping vertebral armor protects the tapered, flexing tail.
    tailcenter=[(-.26,.22,0),(-.32,.213,0),(-.38,.197,0),(-.42,.186,0),(-.46,.181,0),(-.495,.193,0)]
    s.pipe(tailcenter,[(.047,.06),(.039,.045),(.032,.036),(.024,.025),(.013,.016),(.0005,.001)],
           rgb('525c50'),[weighted_chain('Tail',3,i/5) for i in range(6)],13)
    for i in range(6):
        t=i/7; p=vec(tailcenter[min(4,int(t*5))],tailcenter[min(5,int(t*5)+1)],t*5%1)
        s.ellipsoid(add(p,(0,.011,0)),(.027*(1-.6*t),.025*(1-.62*t),.052*(1-.72*t)),
                    rgb('697062'),weighted_chain('Tail',3,t),5,12,.42)
    # Neck has a deep hanging throat, angled head shield, and articulated lower beak.
    head_keys=[(0,.197,.238,.038,.066),(.12,.237,.248,.072,.103),(.29,.295,.250,.077,.103),
            (.44,.341,.264,.072,.093),(.57,.372,.268,.069,.086),(.69,.404,.258,.056,.077),
            (.81,.444,.246,.046,.064),(.90,.472,.238,.035,.050),(.96,.494,.227,.024,.033),(1,.507,.214,.013,.014)]
    def head_weights(u):
        return ('Body','Neck',1-smooth(0,.23,u)) if u<.25 else ('Neck','Head',1-smooth(.27,.49,u))
    head_sections=[(k[1],k[0],*k[2:]) for k in head_keys]
    def throat(x,y):
        u,cy,ry,rz=interp(head_sections,x)
        q=clamp((y-cy)/ry,-1,1)
        radius=rz*math.sqrt(max(.001,1-q*q))
        return radius,head_weights(u)
    s.body(head_keys,(rgb('615c4a'),rgb('4a554b')),head_weights,39,32,.54,.036)
    s.body([(0,.318,.232,.032,.055),(.19,.346,.221,.044,.078),(.40,.388,.219,.040,.078),
            (.61,.421,.210,.032,.069),(.82,.467,.208,.025,.050),(.93,.486,.213,.017,.036),(1,.494,.219,.005,.014)],
           (rgb('806f55'),rgb('4a473d')),'Jaw',26,26,.55,.038)
    for side in [-1,1]:
        z=side
        for i,(x,depth) in enumerate([(.262,.040),(.279,.052),(.300,.041),(.318,.034)]):
            pts=[];lights=[];owners=[]
            for j in range(7):
                u=j/6; px=x+.0035*SIN(PI*u)-(.005+i*.001)*u
                py=.275-depth*u+.0018*SIN(PI*u*(1+.12*i))
                radius,owner=throat(px,py)
                pts.append((px,py,side*(radius+.0015)))
                lights.append((px-.0022,py,side*(radius+.0032)))
                owners.append(owner)
            rad=[.0012,.0037,.0047,.0043,.0038,.0025,.0007]
            s.pipe(pts,rad,rgb('3d382c'),owners,8,rough=.51)
            s.pipe(lights,[r*.71 for r in rad],rgb('b78248'),owners,8,rough=.39,glow=.27)
        for j in range(3):
            cheek_plate(s,(.327+j*.022,.263-.004*j,.079-.002*j),.039-j*.004,.037-j*.003,
                        .010-.001*j,side,rgb('67705d'),'Head')
        eye=(.414,.276,z*.070)
        s.ellipsoid(eye,(.016,.008,.006),rgb('202a25'),'Head',7,14,.18)
        s.ellipsoid(add(eye,(.001,.0004,z*.005)),(.0072,.0042,.0025),rgb('a68245'),'Head',7,14,.17,.38)
        s.ellipsoid(add(eye,(.002,-.0003,z*.007)),(.0024,.0032,.0014),rgb('111c1a'),'Head',5,10,.1)
        s.pipe([(.379,.273,z*.067),(.408,.279,z*.058),(.429,.272,z*.049),(.458,.249,z*.036)],
               [.0036,.0054,.0038,.0005],rgb('777969'),'Head',7,.39)
        # Wide overlapping facial folds turn the brow into a structural mass.
        for i in range(4):
            x=.345+i*.012; q=.066-i*.0012
            path=[(x-.012,.299-i*.001,z*(q-.014)),(x+.003,.297-i*.002,z*(q-.001)),
                  (x+.011,.275-i*.005,z*(q+.004)),(x+.010,.248-i*.003,z*q),(x-.001,.230-i*.002,z*(q-.006))]
            s.pipe(path,[(.006,.003),(.008,.004),(.006,.003),(.004,.002),(.0011,.0013)],
                   rgb('626a58'),'Head',8,rough=.61)
        s.pipe([(.369,.279,z*.062),(.387,.285,z*.065),(.410,.283,z*.061),(.429,.268,z*.055),(.458,.247,z*.038)],
               [.002,.007,.008,.005,.0007],rgb('59604f'),'Head',9,.47)
        s.ellipsoid((.465,.244,z*.032),(.005,.002,.002),rgb('27322c'),'Head',4,8)
        for i in range(3):
            p=(.376+i*.023,.201+i*.001,z*(.047-i*.008))
            s.pipe([p,add(p,(-.002,-.018,0)),add(p,(-.012,-.034,.001*z)),add(p,(-.010,-.043,.002*z))],
                   [.0029,.002,.0011,.00015],rgb('7c785f'),'Jaw',6,.53)
    # Limb coordinates are shared by the pose solver through the bind skeleton.
    for front in [True,False]:
        for side in [-1,1]:
            name=('F' if front else 'R')+('N' if side<0 else 'F')
            hip=(.179 if front else -.203,.246,side*.115)
            knee=(.149 if front else -.157,.125,side*.164)
            ankle=(.209 if front else -.231,.037,side*.187)
            foot=(ankle[0]+.018,.023,side*.19)
            s.bone(name+'Hip','Body',hip);s.bone(name+'Knee',name+'Hip',knee);s.bone(name+'Foot',name+'Knee',ankle)
            path=[hip,vec(hip,knee,.26),vec(hip,knee,.59),vec(hip,knee,.83),knee,
                  vec(knee,ankle,.24),vec(knee,ankle,.62),vec(knee,ankle,.86),ankle,foot]
            rad=[(.075,.070),(.070,.065),(.059,.058),(.054,.055),(.058,.056),(.048,.050),
                 (.039,.041),(.038,.043),(.037,.043),(.027,.042)]
            limb=[name+'Hip']*3+[(name+'Hip',name+'Knee',.78),(name+'Hip',name+'Knee',.46),(name+'Hip',name+'Knee',.12),
                                 name+'Knee',(name+'Knee',name+'Foot',.73),(name+'Knee',name+'Foot',.36),name+'Foot']
            s.pipe(path,rad,[rgb(c) for c in ('313d39','46514a','515e52','626e5e','687160','575f53','727966','7c806e','626958','677263')],limb,18,.47)
            # Thick radial folds at elbow, wrist and instep replace a smooth tube.
            for joint,lower,w,owner in [(hip,knee,.061,name+'Hip'),(knee,ankle,.054,name+'Knee')]:
                for j in range(3):
                    f=(.39+j*.16) if joint==hip else (.15+j*.21)
                    center=vec(joint,lower,f);direction=norm(sub(lower,joint)); radius=w*(1-.21*j)
                    points=[add(center,mul(direction,k)) for k in (-.014,-.005,.002,.009)]
                    widths=[radius*.96,radius*1.105,radius*1.04,radius*.93]
                    s.pipe(points,[(r,r*.96) for r in widths],rgb('6c7463'),owner,16,rough=.62)
            s.ellipsoid(foot,(.052,.023,.049),rgb('677367'),name+'Foot',8,16,rough=.56)
            for j in range(3):
                lateral=(j-1)*.027
                p=add(foot,(.015,.001,lateral))
                s.pipe([p,add(p,(.024,-.004,lateral*.24)),add(p,(.047-j*.002,-.009,lateral*.38)),add(p,(.054-j*.002,-.009,lateral*.46))],
                       [(.017,.014),(.012,.011),(.006,.005),(.001,.001)],rgb('908c71'),name+'Foot',8,.3)
    return s


def ray_wing(u,v,side,top):
    # A muscular leading spar makes the pectorals read in profile. The finer ribs
    # end in scallops, with a second sweep in the trailing edge near the body.
    sweep=smooth(.06,1,u)
    lead=.147-.336*u**1.60+.050*SIN(PI*u)
    chord=(.311+.094*SIN(PI*u)-.105*u)*(max(.00002,1-u**2.18))**.8
    scallop=.024*(.5-.5*COS(TAU*(7.95*u+.32*SIN(9.1*u))))**1.8*SIN(PI*u)**.37
    scallop+=.013*max(0,COS(61*u+.77))**11*SIN(PI*u)
    x=lead-(chord-scallop)*v
    z=side*(.036+.464*u+.003*SIN(PI*v)*SIN(PI*u))
    arc=COS(TAU*(7.4*u+.38*v+.3*SIN(PI*u)))
    section=max(.0001,SIN(PI*v))**.57
    thickness=(.0013+.032*(1-u)**1.35)*section*(1-.35*v)
    y=.02+.078*SIN(u*2.4)-.064*sweep-.052*v*(1-.61*u)
    y+=.013*SIN(PI*u)*SIN(PI*v)+.0051*arc*section*SIN(PI*u)*v
    return (x,y+top*thickness,z)


def ray_wing_weights(prefix,u):
    if u<.13:return 'Body',prefix+'0',1-smooth(0,.13,u)
    nodes=(.13,.31,.56,.82)
    for k in range(3):
        if u<=nodes[k+1]:
            alpha=smooth(nodes[k],nodes[k+1],u)
            return prefix+str(k),prefix+str(k+1),1-alpha
    return prefix+'3'


def ribbonray():
    s=Skin('RibbonRay')
    s.bone('Body',None,(0,0,0));s.bone('Head','Body',(.084,.006,0))
    s.bone('Jaw','Head',(.128,-.007,0))
    for k in range(5):
        p=(-.132-.096*k,-.011-.014*k,0)
        s.bone('Tail'+str(k),'Body' if k==0 else 'Tail'+str(k-1),p)
    for side,prefix in [(-1,'WingN'),(1,'WingF')]:
        for k,u in enumerate((0,.27,.56,.82)):
            p=ray_wing(u,.38,side,0)
            s.bone(prefix+str(k),'Body' if k==0 else prefix+str(k-1),p)
        for top in (-1,1):
            def surface(u,v):
                p=ray_wing(u,v,side,top)
                du=sub(ray_wing(min(1,u+.0005),v,side,top),ray_wing(max(0,u-.0005),v,side,top))
                dv=sub(ray_wing(u,min(1,v+.0005),side,top),ray_wing(u,max(0,v-.0005),side,top))
                n=norm(cross(du,dv))
                if n[1]*top<0:n=mul(n,-1)
                # Mottled herringbone bands converge toward the raised leading edge.
                wave=(.5+.5*COS(TAU*(5.4*u+.072*SIN(19*v)+1.58*v+.22*SIN(6*u))))**4
                amber=smooth(.72,.92,COS(TAU*(4.15*u+1.62*v)))*smooth(.28,.48,v)*(1-smooth(.74,.98,v))
                margin=smooth(.76,.995,v)+.5*(1-smooth(.015,.1,v))
                if top==1:
                    col=vec(rgb('2c454c'),rgb('71988d'),.34+.20*SIN(u*8+.7*v)+.44*wave)
                    col=vec(col,rgb('a8a486'),amber*.62)
                else:
                    col=vec(rgb('6e8a84'),rgb('c4d0b6'),.24+.26*SIN(3.8*u)+.46*wave)
                col=vec(col,rgb('324c52'),clamp(margin)*.50)
                return p,n,tint(col,shades(*p)),.41+.19*v,.024*wave,ray_wing_weights(prefix,u)
            s.surface(42,29,surface)
        # Skin closes over both long edges. Solid silk shines by grazing light.
        for v in (0,1):
            path=[ray_wing(i/30,v,side,0) for i in range(31)]
            weights=[ray_wing_weights(prefix,i/30) for i in range(31)]
            radii=[.0006+(.0095 if v==0 else .0035)*(1-i/30)**.65 for i in range(31)]
            s.pipe(path,radii,rgb('53675e') if v==0 else rgb('516568'),weights,7,.33)
        for j in range(9):
            root=.05+.093*j
            path=[];weights=[];rad=[]
            for k in range(10):
                v=k/9
                u=clamp(root+.056*SIN(2.75*v)+.024*v,0,.988)
                p=ray_wing(u,v,side,-1)
                path.append(add(p,(0,-.0006,0)));weights.append(ray_wing_weights(prefix,u))
                rad.append(.00030+.00095*SIN(PI*v)*(1-.48*u))
            s.pipe(path,rad,rgb('4f716f'),weights,6,.40)
        # A line of bilateral photophores remain distinguishable when seen from below.
        for line in range(1):
            path=[];weights=[];rad=[]
            for k in range(27):
                u=.080+k/26*.76
                v=.16+.105*line+.090*SIN(6.1*u+.65*line)
                p=ray_wing(u,v,side,-1)
                path.append(add(p,(0,-.0018,0)));weights.append(ray_wing_weights(prefix,u))
                rad.append(.00025+.0014*max(0,SIN(PI*k/26))**.55*(.6+.4*COS(.58*k)**2))
            s.pipe(path,rad,rgb('95b2a0'),weights,7,.39,.25)
    # A single weighted mantle continues all the way into the skull. Broad gill
    # muscles run under the pectorals without an open cylinder at the throat.
    mantle=[(0,-.245,-.019,.001,.001),(.09,-.187,-.006,.026,.030),(.29,-.088,.012,.056,.077),
            (.43,-.012,.019,.065,.093),(.57,.062,.017,.060,.088),(.71,.108,.016,.054,.076),
            (.80,.140,.018,.051,.075),(.88,.172,.016,.039,.067),(.94,.199,.010,.025,.054),
            (.98,.226,-.001,.012,.026),(1,.246,-.008,.001,.003)]
    def flank(x,y):
        sections=[(k[1],*k[2:]) for k in mantle]
        cy,ry,rz=interp(sections,x)
        return rz*math.sqrt(max(.001,1-((y-cy)/max(.001,ry))**2))
    s.body(mantle,(rgb('989986'),rgb('3d6263')),lambda u:('Body','Head',1-smooth(.56,.82,u)),50,34,.46,.016)
    # Three curved fins rise from the dorsal keel with closed rounded bases.
    # The longer middle blade flares like the back of a cuttlebone.
    for which in (0,-1,1):
        def fin(u,v):
            a=TAU*v
            ox=0 if which==0 else -.026
            u0=0.0002 if u==1 else 1-u
            halfspan=(.134 if which==0 else .073)*u0**.84
            x=-.036+ox-.10*u+halfspan*COS(a)
            z=which*(.033+.015*u)+(.013 if which==0 else .009)*u0*SIN(a)
            y=.049+.010*COS(a)+(.092 if which==0 else .061)*u
            n=norm((COS(a)*.18,.29,SIN(a)*1.8))
            color=vec(rgb('476563'),rgb('93a697'),smooth(.20,.94,u)+.12*SIN(8*a)*SIN(PI*u))
            return (x,y,z),n,color,.52,0,'Body'
        s.surface(9,16,fin)
    s.body([(0,.125,-.006,.019,.041),(.48,.160,-.012,.022,.051),(.76,.192,-.014,.015,.039),(1,.226,-.011,.003,.013)],
           (rgb('a9aa96'),rgb('737967')),'Jaw',14,22,.48)
    for side in (-1,1):
        eyeX,eyeY=.155,.030
        eye=(eyeX,eyeY,side*(flank(eyeX,eyeY)+.0008))
        s.ellipsoid(eye,(.014,.009,.006),rgb('293b35'),'Head',8,14,.24)
        s.ellipsoid(add(eye,(.0005,.0004,side*.0045)),(.0072,.004,.0025),rgb('ab8952'),'Head',7,14,.2,.24)
        s.ellipsoid(add(eye,(.001,.0005,side*.0069)),(.0047,.0021,.001),rgb('202f2a'),'Head',5,10,.13)
        path=[]
        for x,y,h in [(.130,.034,.002),(.147,.040,.004),(.165,.038,.003),(.183,.030,.001)]:
            path.append((x,y,side*(flank(x,y)+h)))
        s.pipe(path,[.002,.005,.004,.001],rgb('6d8370'),'Head',8,.56)
        # Paired cephalic lobes fold across the temples, sweeping aft into
        # tapered filaments. The mouth stays visible between their rounded roots.
        pts=[(.188,.005,side*.043),(.197,.013,side*.060),(.191,.027,side*.075),(.173,.047,side*.081),
             (.150,.062,side*.077),(.124,.073,side*.072),(.104,.077,side*.069)]
        s.pipe(pts,[(.011,.016),(.012,.016),(.009,.015),(.007,.011),(.005,.008),(.003,.004),(.0006,.001)],
               [rgb(c) for c in ('637a70','657e70','81917a','899981','8c977c','728c80','819d8f')],
               'Head',11,.52)
        # Lower flaps belong to the mantle of a cuttlefish. Each presents a
        # continuous convex, veined surface, embedded at both forward edges.
        for flap in range(2):
            def veil(u,v):
                a=TAU*v; slide=.066 if flap==0 else .076
                cx=.125-.041*flap-slide*u
                cy=-.003-.062*u+.014*u*u+.006*flap
                cz=.060+.009*flap+.013*SIN(PI*u)-.015*u
                w=(.040-.008*flap)*(1-u)**.64+.00025
                pt=(cx+w*COS(a),cy+.18*w*COS(a),side*(cz+.0045*(1-u)*SIN(a)))
                n=norm((.16*COS(a),-.13*COS(a),side*SIN(a)))
                c=vec(rgb('60716a'),rgb('a3a68c'),.40+.23*SIN(3*a+u)+.15*u)
                return pt,n,tint(c,shades(*pt)),.54,0,('Head','Body',.75-.25*flap)
            s.surface(8,14,veil)
        # Gill clefts are set into the lower flank. An irregular, low emission
        # lip supplies a color cue without imitating mechanical wiring.
        for j,x0 in enumerate((.101,.084,.066,.047)):
            path=[];lip=[]
            for k in range(7):
                u=k/6
                x=x0-.016*u+.003*SIN(u*PI)
                y=.008-.034*u+.0025*SIN(u*PI+j)
                zz=flank(x,y)
                path.append((x,y,side*(zz+.0007)))
                lip.append((x-.0014,y-.0002,side*(zz+.0010)))
            rad=[.0005,.0019,.0024,.0027,.0024,.0017,.0004]
            owner=('Head','Body',max(0,.31-j*.09))
            s.pipe(path,rad,rgb('3d5350'),owner,7,.51)
            s.pipe(lip,[r*.51 for r in rad],rgb('86a696'),owner,6,.44,.17)
    for which in (-1,0,1):
        # Three independent scarf-like appendages share axial bones. The side veils
        # diverge in the bind pose while the thicker axial streamer trails longest.
        length=.49 if which==0 else (.417 if which<0 else .367)
        for top in (-1,1):
            def ribbon(u,v):
                width=(.0065+.014*(1-u)**.65+.003*SIN(4*PI*u+which)**2)*(1-.97*u**4)
                ang=.55*which+1.3*SIN((5.1+which*.48)*u+which*.71)
                ctr=(-.139-length*u,-.013-.107*u+.033*SIN((8.6+which*.6)*u+which*.8)*u,
                     which*(.029+.093*u)+.045*SIN(6.8*u+which*.9)*u)
                edge=(v-.5)*width*2;curl=.0020*SIN(PI*v)*(1-u)+top*.0015*(1-u)
                return (ctr[0],ctr[1]+edge*SIN(ang)+curl*COS(ang),ctr[2]+edge*COS(ang)-curl*SIN(ang))
            def cloth(u,v):
                p=ribbon(u,v)
                du=sub(ribbon(min(1,u+.0005),v),ribbon(max(0,u-.0005),v))
                dv=sub(ribbon(u,min(1,v+.0005)),ribbon(u,max(0,v-.0005)))
                n=mul(norm(cross(du,dv)),top)
                col=vec(rgb('425e5b'),rgb('9bac95'),.4+.36*SIN(PI*v)+.17*COS(27*u+which))
                col=vec(col,rgb('a08f74'),(.5+.5*COS(30*u+which))**4*.46)
                return p,n,tint(col,shades(*p)),.50,.012*(1-abs(2*v-1)),weighted_chain('Tail',5,min(1,length*u/.384))
            s.surface(29,5,cloth)
    return s


def make_detail():
    # Seamless hide pattern. A nearest-cell edge produces raised plates, while
    # periodic harmonics break up equal cell size and add capillary mottling.
    size=256
    rnd=random.Random(112)
    cells=13
    offsets=[[(rnd.random(),rnd.random(),rnd.random()) for _ in range(cells)] for _ in range(cells)]
    def value(x,y):
        u=x/size;v=y/size
        ax=cells*u+.38*SIN(TAU*(2*v+u)); ay=cells*v+.30*SIN(TAU*(v-2*u))
        ix=math.floor(ax);iy=math.floor(ay)
        first=30;second=40;tone=0
        for j in (-1,0,1):
            for i in (-1,0,1):
                dx,dy,r=offsets[(iy+j)%cells][(ix+i)%cells]
                dist=(ix+i+dx-ax)**2+(iy+j+dy-ay)**2
                if dist<first:second=first;first=dist;tone=r
                elif dist<second:second=dist
        groove=smooth(.008,.18,math.sqrt(second)-math.sqrt(first))
        grain=.028*SIN(TAU*(49*u-11*v)+3*COS(22*PI*v))+.026*SIN(TAU*(28*v+15*u))
        return clamp(.29+.36*groove+.10*tone+.065*COS(TAU*(u+2*v))+.085*SIN(TAU*(4*u-v))+grain)
    def chunk(key,data):
        return struct.pack('>I',len(data))+key+data+struct.pack('>I',zlib.crc32(key+data)&0xffffffff)
    raw=bytearray()
    for y in range(size):
        raw.append(0)
        for x in range(size):raw.append(round(value(x,y)*255))
    with output_file(OUT/'HideDetail.png') as f:
        f.write(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',size,size,8,0,0,0,0))+
                chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b''))


if __name__=='__main__':
    bellback().save()
    ribbonray().save()
    make_detail()
