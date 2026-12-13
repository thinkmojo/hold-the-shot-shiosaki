using UnityEngine;

public sealed partial class BroadcastGame {
    static int Year(int format)=>format==0?1946:format==2?1976:1986;
    Vector3 CameraStation(){
        if(era!=2)return HarborWorld.Tower;
        // The launch drifts abeam of the towpath. Period footage has real translation and parallax.
        return new Vector3(-157+72*Incident.Ease(0,76,t)+3.3f*Mathf.Sin(t*.24f),
            9.5f+Mathf.Sin(t*.81f)*(.63f+world.Rain*.74f),-932+20*Mathf.Sin(t*.047f));
    }
    Rect Gate(){
        float aspect=era==0?1.37f:1.33333f,h=.70f;
        float w=Mathf.Min(.94f,h*aspect/world.camera.aspect);
        return new Rect(.5f-w*.5f,(1-h)*.5f,w,h);
    }
    Vector3 GatePoint(Vector3 viewport){Rect g=Gate();return new Vector3((viewport.x-g.x)/g.width,(viewport.y-g.y)/g.height,viewport.z);}
    void FinderGate(float w,float h){
        Rect g=Gate();float x=g.x*w,y=(1-g.yMax)*h,gw=g.width*w,gh=g.height*h;
        Color shade=new Color(.01f,.02f,.02f,.23f);Block(new Rect(0,63,x,h-63),shade);Block(new Rect(x+gw,63,w-x-gw,h-63),shade);
        Corners(x,y,gw,gh,20,new Color(.98f,.96f,.84f,.72f));
    }
    void CameraLabel(float x,float y,float w,string year,string stock,bool chosen){
        Block(new Rect(x,y,w,61),chosen?paper:new Color(.08f,.112f,.116f,.96f));
        Label(x+12,y+4,w-18,31,year,24,chosen?ink:paper);Label(x+13,y+38,w-18,19,stock,12,chosen?ink:mutedText,true);
        if(!chosen)Rule(x,y+60,w,rule);
    }
}
