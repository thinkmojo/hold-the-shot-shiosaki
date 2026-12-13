using UnityEngine;
using static HarborMesh;

internal sealed partial class HarborWorld {
    void SetupReflection(){
        reflection=new GameObject("Quarter-resolution sea reflection").AddComponent<Camera>();
        reflection.transform.SetParent(root,false);reflection.clearFlags=CameraClearFlags.SolidColor;reflection.backgroundColor=C("68808c");
        reflection.depth=-8;reflection.cullingMask=~((1<<4)|(1<<29));camera.cullingMask=~(1<<29);reflection.nearClipPlane=1;reflection.farClipPlane=6500;
        reflection.allowHDR=false;reflection.allowMSAA=false;reflection.useOcclusionCulling=false;
        reflected=new RenderTexture(512,288,16,RenderTextureFormat.ARGB32){name="Reflected harbour",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        reflected.Create();reflection.targetTexture=reflected;sea.SetTexture("_HarborReflection",reflected);
    }
    public void Live(bool enabled){camera.enabled=enabled;if(!enabled&&reflection)reflection.enabled=false;}
    float lastReflectionTime=-100;
    public void Reflect(bool expose=true,int exposure=0,float seconds=-30){
        if(!reflection)return;
        Vector3 dir=camera.transform.forward;dir.y*=-1;Vector3 at=camera.transform.position;reflection.transform.SetPositionAndRotation(V(at.x,-at.y,at.z),Quaternion.LookRotation(dir,Vector3.up));
        reflection.aspect=camera.aspect;reflection.fieldOfView=camera.fieldOfView;
        reflection.enabled=expose&&(Mathf.Abs(seconds-lastReflectionTime)>.24f||exposure%2==0);
        if(reflection.enabled){
            lastReflectionTime=seconds;Matrix4x4 vp=GL.GetGPUProjectionMatrix(reflection.projectionMatrix,true)*reflection.worldToCameraMatrix;
            sea.SetMatrix("_ReflectionVP",vp);sea.SetFloat("_HasReflection",1);
        }
    }
    void ConstructPeriodDetails(){
        var m=new HarborMesh();
        // Timber drying sheds, punts and a tide gauge occupy the later refinery frontage.
        for(int i=0;i<41;i++){
            float x=-1150+i*58+Mathf.Sin(i*5.17f)*19,z=440+(i%3)*43,w=19+i%5*3;
            float h=5+i%4*1.4f; m.Box(V(x,h*.5f+1,z),V(w,h,13+i%4*2),C("6a6052"));
            Vector3 a=V(x-w*.54f,h+1,z-9),b=V(x-w*.54f,h+6,z),c=V(x-w*.54f,h+1,z+9),d=V(w*1.08f,0,0);
            m.Quad(a,b,b+d,a+d,C("565a5a"));m.Quad(b,c,c+d,b+d,C("6c716e"));
            for(int j=0;j<3;j++)m.Box(V(x-w*.35f+j*6,h*.58f+1,z-7),V(3.5f,h*.7f,.3f),iron);
            if(i%3==0){m.Beam(V(x+15,1,z-9),V(x+15,18,z-9),.52f,C("4d4845"));m.Box(V(x+15,17,z-9),V(6,.4f,.4f),iron);}
        }
        village46=m.Make("1946 • fishing quarter",root,surface);
        m=new HarborMesh();
        m.Cylinder(V(18,21.2f,1),.28f,4.3f,cream,6);m.Box(V(18,25.4f,1),V(5.6f,.68f,.8f),cream);
        m.Cylinder(V(-17,17.1f,0),2,6,steel,10);m.Cylinder(V(-17,21.6f,0),2.1f,1.5f,redPaint,10);
        m.Box(V(-.4f,8,-6.7f),V(47,.7f,.22f),C("467d87"));modernDeck=m.Make("1986 • radar and ferry livery",ferry,surface);
        m=new HarborMesh();m.Beam(V(-20,13.6f,0),V(-20,28,0),.57f,C("72634d"));m.Beam(V(-20,27,0),V(-35,9,0),.19f,iron);
        for(int j=0;j<4;j++)m.Box(V(-27+j*4.4f,14.1f,-3),V(3.5f,1.6f,2),C("8b765a"));oldDeck=m.Make("1946 • fishing gear",ferry,surface);
    }
    readonly Color redPaint=C("c17045");
    void SetEra(int era){
        if(activeEra==era)return;activeEra=era;bool modern=era==1;
        if(industry86)industry86.SetActive(era!=0);if(village46)village46.SetActive(!modern);
        if(oldDeck)oldDeck.SetActive(!modern);if(modernDeck)modernDeck.SetActive(modern);
        backdrop.mainTexture=era!=0||!coast46?coast86:coast46;
    }
}
