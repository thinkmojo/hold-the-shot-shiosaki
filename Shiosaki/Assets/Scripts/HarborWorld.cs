using System;
using System.Collections.Generic;
using UnityEngine;
using static HarborMesh;

internal sealed partial class HarborWorld {
    public readonly Transform root;
    public readonly Camera camera; public readonly HarborTuning tuning;
    readonly Material surface,sea,cloud;
    Material backdrop;Texture2D coast86,coast46;
    GameObject industry86,village46,modernDeck,oldDeck;
    Camera reflection;RenderTexture reflected;int activeEra=-1;
    readonly System.Random random=new System.Random(19460817);
    readonly List<Bounds> occluders=new List<Bounds>();
    Transform boom,mast,ferry,flag,deckhand;
    HarborCreatureRig adult,ray,calf;
    Transform[] gulls, passengers, vapour, surf, debris;
    readonly Color steel=C("657780"),rust=C("ad6244"),concrete=C("8c9390"),iron=C("38434b"),cream=C("d4ceb3"),glass=C("4f6f75");
    public Vector3 BirdCenter {get;private set;}
    public float Fog {get;private set;}
    int weather, seed;
    float variation;
    readonly Vector3 strikeSite=V(26,68,191);
    public static readonly Vector3 Tower=V(0,54,-1030);
    public HarborWorld(Transform owner) {
        tuning=HarborTuning.Read();
        root=new GameObject("Shiosaki Harbour • 1:1 metres").transform;root.SetParent(owner,false);
        camera=new GameObject("Field camera").AddComponent<Camera>();camera.transform.SetParent(root,false);
        camera.transform.position=Tower;camera.nearClipPlane=1;camera.farClipPlane=6500;camera.allowHDR=false;camera.allowMSAA=false;
        camera.backgroundColor=C("50606a");camera.clearFlags=CameraClearFlags.SolidColor;camera.depth=-5;
        surface=new Material(Resources.Load<Shader>("Optics/HarborSurface"));surface.SetTexture("_Details",Resources.Load<Texture2D>("Field/PortSurfaces"));sea=new Material(Resources.Load<Shader>("Optics/HarborSea"));
        cloud=new Material(Resources.Load<Shader>("Optics/SeaMist"));
        var key=new GameObject("Late sun over the breakwater").AddComponent<Light>();key.transform.SetParent(root,false);key.type=LightType.Directional;key.color=C("ffe1bc");key.intensity=1.3f;key.shadows=LightShadows.None;
        key.transform.rotation=Quaternion.LookRotation(V(-.56f,-.46f,-.68f));
        RenderSettings.ambientLight=C("a1b4bc");
        Environment();ConstructQuays();ConstructFleet();ConstructWildlife();ConstructEffects();ConstructPeriodDetails();WeatherKit();SetupReflection();
        SetAssignment(0,1); Evaluate(0);
    }
    float Rand(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
    static Mesh cardMesh;
    static GameObject Card(string name,Transform parent,Material mat){
        if(cardMesh==null){
            cardMesh=new Mesh{name="Film card"};
            cardMesh.vertices=new[]{V(-.5f,-.5f,0),V(-.5f,.5f,0),V(.5f,.5f,0),V(.5f,-.5f,0)};
            cardMesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
            cardMesh.triangles=new[]{0,1,2,0,2,3};cardMesh.RecalculateBounds();
        }
        var go=new GameObject(name);go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=cardMesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;return go;
    }
    void Environment(){
        backdrop=new Material(Resources.Load<Shader>("Optics/Backdrop"));coast86=Resources.Load<Texture2D>("Field/HarborPlate");coast46=Resources.Load<Texture2D>("Field/Harbor1946");backdrop.mainTexture=coast86;
        var back=Card("Photographic mountain coast",root,backdrop).transform;
        back.position=V(0,673,3750);back.localScale=V(6200,2067,1);
        var ocean=new HarborMesh();ocean.Quad(V(-6500,0,-1500),V(-6500,0,3745),V(6500,0,3745),V(6500,0,-1500),Color.white);
        ocean.Make("Seto Inland Sea",root,sea).layer=4;
    }
    void ConstructQuays(){
        var m=new HarborMesh();
        for(int i=0;i<85;i++){
            float x=Rand(-1650,1650),z=Rand(440,880),w=Rand(13,55),h=Rand(7,29);
            m.Box(V(x,h*.5f+2,z),V(w,h,Rand(13,46)),Color.Lerp(steel,concrete,Rand(.1f,.9f)));
            if(i%3==0) m.Box(V(x+2,h+4,z),V(w*.45f,5,12),iron);
            if(i%4==0) m.Cylinder(V(x-w*.31f,h+1,z),Rand(1.1f,2.5f),Rand(13,39),concrete,8);
        }
        industry86=m.Make("1986 • south refinery",root,surface);m=new HarborMesh();
        m.Box(V(0,1,650),V(3800,6,330),concrete);
        for(int i=0;i<16;i++){
            float x=-820+i*106,z=338+(i%3)*27;
            Pier(m,x,5,z,90,52);
            Warehouse(m,x+7,6,z,40+i%4*8,22,12+i%4*2);
            if(i%2==0) Tanks(m,x-30,6,z+10);
            if(i%3==1) CraneBase(m,V(x+37,6,z+22),.55f,false);
        }
        Pier(m,23,5,144,157,24);var tower=new HarborMesh();Vector3 pivot=V(46,5,143);
        CraneBase(tower,pivot,1.36f,true);mast=new GameObject("No. 3 gantry hinge").transform;mast.SetParent(root,false);mast.position=pivot;
        tower.Make("No. 3 crane tower",root,surface).transform.SetParent(mast,true);boom.SetParent(mast,true);
        for(int i=0;i<9;i++) Container(m,V(-43+i%5*13,7+i/5*5,146+(i%2)*7),i);
        Pier(m,-365,4,117,129,17);SignalTower(m,V(-398,5,117),1.25f);
        Pier(m,310,3,262,146,15);SignalTower(m,V(365,4,260),.85f);
        for(int i=0;i<14;i++){float x=Rand(-585,585),z=Rand(290,330);m.Cylinder(V(x,0,z),1.1f,Rand(8,15),iron,8);}
        m.Make("Industrial coast, piers and fixed cranes",root,surface);
    }
    void Pier(HarborMesh m,float x,float y,float z,float w,float d){
        m.Box(V(x,y,z),V(w,3.2f,d),concrete);
        for(float dx=-w*.47f;dx<w*.5f;dx+=11){
            m.Cylinder(V(x+dx,-2,z-d*.4f),1.45f,y+1,iron,8);
            m.Box(V(x+dx,y-.2f,z-d*.5f-.1f),V(1.7f,4,1),iron);
        }
        for(float dx=-w*.43f;dx<w*.49f;dx+=24)m.Cylinder(V(x+dx,y+1.6f,z-d*.4f),.52f,1.2f,rust,7);
    }
    void Warehouse(HarborMesh m,float x,float y,float z,float w,float d,float h) {
        var wall=Color.Lerp(steel,concrete,Rand(.15f,.85f));m.Box(V(x,y+h*.5f,z),V(w,h,d),wall);
        float yy=y+h;Vector3 a=V(x-w*.52f,yy,z-d*.55f),b=V(x-w*.52f,yy+3.7f,z),c=V(x-w*.52f,yy,z+d*.55f);
        Vector3 e=Vector3.right*w*1.04f;m.Quad(a,b,b+e,a+e,iron);m.Quad(b,c,c+e,b+e,steel);
        for(float dx=-w*.48f;dx<w*.48f;dx+=3.4f)m.Box(V(x+dx,y+h*.46f,z-d*.5f-.08f),V(.30f,h*.91f,.3f),concrete);
        m.Box(V(x+4,y+h*.32f,z-d*.5f-.3f),V(9,h*.64f,.5f),iron);
        for(float dx=-w*.4f;dx<w*.45f;dx+=4.5f)m.Box(V(x+dx,y+h*.82f,z-d*.5f-.26f),V(3.2f,1.6f,.3f),glass);
        occluders.Add(new Bounds(V(x,y+h*.5f,z),V(w,h,d)));
    }
    void Tanks(HarborMesh m,float x,float y,float z){for(int j=0;j<2;j++){float zz=z+j*12;m.Cylinder(V(x,y,zz),6.1f,13,cream,16);m.Cylinder(V(x,y+13,zz),6.4f,2.2f,steel,16,4.4f);m.Cylinder(V(x,y+5,zz),6.2f,1,rust,16);}}
    void Container(HarborMesh m,Vector3 pos,int variant){
        Color paint=variant%3==0?rust:(variant%3==1?steel:C("838868"));
        m.Box(pos+V(0,2.1f,0),V(12,4.2f,4.8f),paint);
        for(int i=0;i<9;i++)m.Box(pos+V(-5+i*1.2f,2.1f,-2.45f),V(.16f,3.7f,.2f),paint*.81f);
    }
    void SignalTower(HarborMesh m,Vector3 p,float s){
        m.Cylinder(p,3.1f*s,17*s,cream,12,2.2f*s);m.Cylinder(p+Vector3.up*8*s,2.68f*s,4*s,rust,12,2.55f*s);
        m.Cylinder(p+Vector3.up*17*s,3.2f*s,1*s,iron);m.Cylinder(p+Vector3.up*18*s,1.9f*s,3.3f*s,C("d4b363"));
        m.Cylinder(p+Vector3.up*21*s,2.5f*s,2*s,rust,12,.4f*s);
    }
    void CraneBase(HarborMesh m,Vector3 p,float s,bool hero) {
        Vector3 P(float x,float y,float z)=>p+V(x,y,z)*s;
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            m.Beam(P(i*9,0,j*6),P(i*4,26,j*3),2.1f*s,rust);
            m.Beam(P(i*9,2,j*6),P(-i*5,18,j*4),.76f*s,steel);
            m.Beam(P(i*4,26,j*3),P(i*2.1f,61,j*1.9f),1.35f*s,rust);
            for(int h=26;h<60;h+=7)m.Beam(P(i*3.2f,h,j*2.5f),P(-i*3.2f,h+7,j*2.5f),.74f*s,rust);
        }
        m.Box(P(0,25.5f,0),V(15,3,11)*s,iron);
        m.Box(P(5,33,-3),V(13,11,8)*s,cream);m.Box(P(4,35,-7.1f),V(10,4,.4f)*s,glass);
        var arm=hero?new HarborMesh():m;Vector3 origin=hero?Vector3.zero:P(0,31,0);
        Vector3 A(float x,float y,float z)=>origin+V(x,y,z)*s;
        for(int k=-1;k<=1;k+=2){
            arm.Beam(A(0,0,k*2),A(-57,26,k*.65f),1.4f*s,rust);
            arm.Beam(A(0,7,k*2),A(-57,26,k*.65f),1.26f*s,cream);
            for(int n=0;n<8;n++){float f=n/8f,g=(n+1)/8f;arm.Beam(A(-57*f,Mathf.Lerp(0,26,f),k*(2-f)),A(-57*g,Mathf.Lerp(7,26,g),k*(2-g)),.7f*s,rust);}
            arm.Beam(A(0,29,k*1.6f),A(-53,25,k*.7f),.39f*s,iron);
        }
        arm.Beam(A(-56,26,0),A(-56,4,0),.48f*s,iron);
        arm.Box(A(-56,3.5f,0),V(3,2.2f,2)*s,iron);
        if(hero){boom=arm.Make("No. 3 crane • hinged boom",root,surface).transform;boom.position=P(0,31,0);}
    }
}
