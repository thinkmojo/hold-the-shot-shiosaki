using UnityEngine;
using static HarborMesh;

internal sealed partial class HarborWorld {
    void ConstructFleet(){
        var m=new HarborMesh();
        // Station ferry, with flared ends, promenade decks, a bridge and a companionway.
        float[] x={-43,-36,-24,24,36,44},breadth={.6f,5.7f,8.1f,8.1f,5.2f,.4f};
        for(int j=0;j<x.Length-1;j++){
            for(int s=-1;s<=1;s+=2){
                Vector3 a=V(x[j],.3f,s*breadth[j]*.82f),b=V(x[j],4.3f,s*breadth[j]),c=V(x[j+1],4.3f,s*breadth[j+1]),d=V(x[j+1],.3f,s*breadth[j+1]*.82f);
                if(s<0)m.Quad(a,b,c,d,iron);else m.Quad(d,c,b,a,iron);
                a=b;b=V(x[j],7.1f,s*breadth[j]*1.07f);d=c;c=V(x[j+1],7.1f,s*breadth[j+1]*1.07f);
                if(s<0)m.Quad(a,b,c,d,cream);else m.Quad(d,c,b,a,cream);
            }
            m.Quad(V(x[j],7.1f,-breadth[j]*1.07f),V(x[j],7.1f,breadth[j]*1.07f),V(x[j+1],7.1f,breadth[j+1]*1.07f),V(x[j+1],7.1f,-breadth[j+1]*1.07f),concrete);
        }
        m.Box(V(-2,9.9f,0),V(54,5.6f,13),cream);m.Box(V(-1,12.9f,0),V(64,.85f,16.4f),cream);
        m.Box(V(2,14.9f,.8f),V(46,3.6f,11.7f),cream);m.Box(V(9,17.1f,.8f),V(32,.7f,13),cream);
        m.Box(V(19,18.7f,.6f),V(15,3.8f,11),cream);m.Box(V(19,21,.6f),V(17,.65f,12),iron);
        for(int i=-6;i<=6;i++)m.Box(V(i*3.7f,10.3f,-6.56f),V(2.75f,1.9f,.28f),glass);
        for(int i=-4;i<=4;i++)m.Box(V(i*4.3f,15.3f,-5.1f),V(3.7f,2,.32f),glass);
        for(int i=0;i<4;i++)m.Box(V(13+i*3.4f,19.2f,-4.99f),V(2.7f,1.9f,.45f),glass);
        for(int j=0;j<3;j++){m.Box(V(-24+j*18,5.5f,-8.7f),V(8,.63f,.22f),rust);m.Cylinder(V(-19+j*4.4f,16.8f,1.8f),1.5f,5.7f,rust,8);m.Cylinder(V(-19+j*4.4f,21.4f,1.8f),1.5f,1.3f,iron,8);}
        for(int s=-1;s<=1;s+=2){
            for(float dx=-27;dx<31;dx+=4)m.Beam(V(dx,13.1f,s*7.7f),V(dx,14.6f,s*7.7f),.17f,cream);
            m.Beam(V(-27,14.6f,s*7.7f),V(29,14.6f,s*7.7f),.19f,cream);
        }
        m.Beam(V(8,17,0),V(8,30,0),.56f,cream);m.Beam(V(2,25.5f,0),V(15,25.5f,0),.42f,cream);
        m.Beam(V(8,29,0),V(31,17,0),.16f,iron);m.Beam(V(8,29,0),V(-24,15,0),.16f,iron);
        ferry=m.Make("Shiosaki Maru • passenger ferry",root,surface).transform;
        m=new HarborMesh();m.Beam(V(0,0,0),V(0,6.8f,0),.28f,cream);
        m.Quad(V(0,6.8f,0),V(4.8f,6.45f,0),V(4.1f,3.8f,0),V(0,4.15f,0),C("ef643b"));
        flag=m.Make("Lookout's storm flag",ferry,surface).transform;
        passengers=new Transform[13];for(int i=0;i<passengers.Length;i++)passengers[i]=Figure(ferry,i);
        deckhand=Figure(ferry,16);
    }
    Transform Figure(Transform host,int i){
        var m=new HarborMesh();Color clothes=i%3==0?rust:(i%3==1?cream:steel);
        m.Cylinder(V(0,0,0),.29f,.88f,iron,5);
        m.Cylinder(V(0,.8f,0),.42f,1.1f,clothes,6,.32f);m.Cylinder(V(0,1.86f,0),.28f,.46f,C("b7987c"),7);
        return m.Make("Harbour witness",host,surface).transform;
    }
    void ConstructWildlife(){
        adult=HarborCreatureRig.Create(HarborCreatureRig.Species.Bellback,root,tuning.adultLengthMetres);
        ray=HarborCreatureRig.Create(HarborCreatureRig.Species.RibbonRay,root,tuning.rayWingspanMetres);
        calf=HarborCreatureRig.Create(HarborCreatureRig.Species.Bellback,root,tuning.calfLengthMetres,true);
        gulls=new Transform[25];var m=new HarborMesh();var feather=C("d1cbb9");
        Vector3 a=V(-.1f,0,-.53f),b=V(-1.9f,1.2f,0),c=V(-3.2f,.65f,.51f),d=V(0,0,.48f);
        m.Quad(a,b,c,d,feather);m.Quad(d,c,b,a,feather);
        a.x*=-1;b.x*=-1;c.x*=-1;
        m.Quad(a,b,c,d,feather);m.Quad(d,c,b,a,feather);
        gulls[0]=m.Make("Black-tailed gull",root,surface).transform;
        for(int i=1;i<gulls.Length;i++)gulls[i]=Object.Instantiate(gulls[0],root);
    }
    void ConstructEffects(){
        vapour=new Transform[22];surf=new Transform[18];
        for(int i=0;i<vapour.Length;i++)vapour[i]=Card("Crane dust / sea spray",root,cloud).transform;
        var spindrift=new Material(cloud);spindrift.SetColor("_Cloud",new Color(.78f,.81f,.77f,.47f));
        for(int i=0;i<surf.Length;i++)surf[i]=Card("Bow wave",root,spindrift).transform;
        debris=new Transform[19];
        for(int i=0;i<debris.Length;i++){
            var m=new HarborMesh();m.Box(Vector3.zero,V(Rand(.6f,1.8f),Rand(.5f,1.2f),Rand(2,5)),i%2==0?iron:rust);
            debris[i]=m.Make("Dislodged fittings",root,surface).transform;
        }
    }
    public void SetAssignment(int weather,int seed,int era=1){SetEra(era);relay=-1;this.weather=weather;this.seed=seed;variation=Mathf.Sin(seed*19.274f)*19f;}
    public void Evaluate(float t){
        AdvanceWeather(t);
        Shader.SetGlobalFloat("_HarborFog",Fog);Shader.SetGlobalFloat("_HarborTime",t);
        float move=Incident.Ease(1,73,t),under=1-Incident.Ease(2.5f,11.5f,t);
        float ax=Mathf.Lerp(-217,147,move)+variation*.36f;
        float shake=Incident.Pulse(t,Incident.Strike,1.7f);float brace=Incident.Ease(37.2f,42.8f,t)*(1-Incident.Ease(44.8f,49.3f,t));
        adult.transform.position=V(ax,-15-under*60+brace*7.8f+2.4f*Mathf.Sin(t*.72f),222+19*Mathf.Sin(t*.068f));
        adult.transform.rotation=Quaternion.Euler(0,Mathf.Lerp(-8,14,Incident.Ease(57,76,t)),Mathf.Sin(t*.64f)*1.7f+brace*5.6f-shake*3);
        adult.Pose(t, .72f+shake*.24f, Mathf.Max(brace*.52f,shake));
        float flight=Incident.Ease(22,45,t),exit=Incident.Ease(43,63,t);
        ray.transform.position=V(Mathf.Lerp(435,-36,flight)-340*exit+variation,83+Mathf.Sin(t*.26f)*11+Mathf.Sin(flight*Mathf.PI)*33-27*Incident.Pulse(t,44.5f,2.6f)+62*exit,285+42*Mathf.Cos(t*.074f)-105*Incident.Pulse(t,44.8f,6));
        ray.transform.rotation=Quaternion.Euler(52+21*Mathf.Sin(t*.20f)+shake*23,174+Mathf.Sin(t*.14f)*16+shake*11,-8+16*Mathf.Sin(t*.23f));
        ray.Pose(t,.85f,shake*.7f);
        calf.transform.position=V(223-56*Incident.Ease(58,76,t)+variation*.5f,-46+43*Incident.Ease(55,62,t)+Mathf.Sin(t*.95f)*1.8f,155+3*Mathf.Sin(t*.3f));
        calf.transform.rotation=Quaternion.Euler(0,166,0);calf.Pose(t+3.5f,.94f,Incident.Pulse(t,62,1.2f));
        float cut=Incident.Ease(44,50,t),turn=TurnAt(t);
        ferry.position=V(-143+114*Incident.Ease(0,48,t)+20*Incident.Ease(48,76,t)+variation*.33f+turn*38,Mathf.Sin(t*.56f)*(.48f+Rain*.28f),87+7*Mathf.Sin(t*.061f)-turn*30);
        ferry.rotation=Quaternion.Euler(Mathf.Sin(t*.93f)*1.5f,4+8*cut+turn*23,Mathf.Sin(t*.55f)*1.1f+shake*3);
        for(int i=0;i<passengers.Length;i++){
            float x=-25+(i*7%52);float flee=Mathf.Max(turn*.72f,Incident.Ease(39+i*tuning.crowdReactionSpread,49+i*tuning.crowdReactionSpread*.57f,t));
            passengers[i].localPosition=V(Mathf.Lerp(x,8+i*.64f,flee)+Mathf.Sin(t*.51f+i)*.48f,13.3f,-6.7f+i%2*.7f);
            passengers[i].localRotation=Quaternion.Euler(0,0,-flee*12+Mathf.Sin(t*.62f+i)*1.4f);
        }
        deckhand.localPosition=V(-23+12*Incident.Ease(11,16,t),13.3f,-7.6f);
        flag.localPosition=deckhand.localPosition+V(.4f,1.2f,0);flag.localRotation=Quaternion.Euler(0,Mathf.Sin(t*2)*(11+Gust*12),Mathf.Lerp(77,9,Incident.Ease(14,17,t)) +Mathf.Sin(t*3.4f)*10*(1-cut));
        float collapse=Incident.Ease(Incident.Strike,Incident.Strike+2.1f,t);
        mast.localRotation=Quaternion.Euler(collapse*2.4f,-collapse*3,collapse*9.5f+Mathf.Sin(t*9)*shake*.83f);
        boom.localRotation=Quaternion.Euler(0,collapse*-15,collapse*78+Mathf.Sin(t*12)*shake*(t>Incident.Strike?3f:.25f));
        float flock=Incident.Ease(1.2f,12,t);
        BirdCenter=V(-340+148*flock+(t>12?(t-12)*4.6f:0),13+56*flock+Mathf.Sin(t*.55f)*3,130+6*t);
        for(int i=0;i<gulls.Length;i++){
            gulls[i].position=BirdCenter+V(Mathf.Sin(i*13.15f+t*.12f)*28,Mathf.Sin(i*5.13f+t*.6f)*7,Mathf.Cos(i*3.36f)*21);
            gulls[i].rotation=Quaternion.Euler(13*Mathf.Sin(t*3.3f+i),Mathf.Sin(t*.34f+i)*23,Mathf.Sin(t*5+i)*28);
        }
        Effects(t,shake);
        Vector3 pos=adult.transform.position,fp=ferry.position,cp=calf.transform.position;
        Shader.SetGlobalVector("_HarborWake",new Vector4(pos.x,pos.z,66,Incident.Ease(3,10,t)));
        Shader.SetGlobalVector("_HarborWake2",new Vector4(fp.x-31,fp.z,30,.75f-.42f*cut));
        Shader.SetGlobalVector("_HarborWake3",new Vector4(cp.x,cp.z,27,Incident.Ease(55,60,t)));
    }
    void Effects(float t,float impact){
        for(int i=0;i<vapour.Length;i++){
            float age=t-Incident.Strike-i*.115f;bool show=age>0&&age<18;
            var q=vapour[i];if(q.gameObject.activeSelf!=show)q.gameObject.SetActive(show);if(!show)continue;
            float u=age/18, fade=Mathf.Sin(u*Mathf.PI);float x=Mathf.Sin(i*13.17f),z=Mathf.Cos(i*11.16f);
            q.position=V(11+x*(7+age*1.5f)+age*2,4+age*(1.2f+1.3f*Mathf.Abs(x)),136+z*17);
            q.localScale=V(13+fade*(19+i%5*3),8+fade*(15+i%4*3),1)*Mathf.Min(1,age*2,(18-age)*.7f);
        }
        for(int i=0;i<surf.Length;i++){
            float k=Mathf.Repeat(t*(.24f+i%3*.033f)+i*.323f,1);Transform target=i<10?adult.transform:i<15?ferry:calf.transform;
            float activity=i<10?Incident.Ease(2,10,t):i<15?1-.61f*Incident.Ease(43,51,t):Incident.Ease(55,62,t);
            float reach=i<10?63:i<15?24:22;float dx=Mathf.Sin(i*2.27f)*reach;
            surf[i].position=V(target.position.x+dx-8*k,1+k*7,target.position.z-(i<10?21:7)-i%4*2);
            float scale=Mathf.Sin(k*Mathf.PI)*activity;surf[i].localScale=V(12+reach*.22f,7+i%4*1.5f,1)*scale;
        }
        for(int i=0;i<debris.Length;i++){
            float a=t-Incident.Strike-(i%4)*.065f;bool v=a>0&&a<4.8f;
            if(debris[i].gameObject.activeSelf!=v)debris[i].gameObject.SetActive(v);if(!v)continue;
            debris[i].position=V(8+Mathf.Sin(i*1.4f)*a*(5+i%5),39+i%6+a*(7+i%4)-5*a*a,140+Mathf.Cos(i)*a*5);
            debris[i].rotation=Quaternion.Euler(a*69+i*17,a*106,i+a*(86+i));
        }
    }
    public Vector3 Center(Subject s,float t){
        switch(s){
            case Subject.Birds:return BirdCenter;
            case Subject.Bellback:return adult.transform.position+V(12,42,0);
            case Subject.Ferry:return ferry.position+V(0,12,-2);
            case Subject.Ray:return ray.transform.position;
            case Subject.Crane:return V(13,43+13*(1-Incident.Ease(45,48,t)),139);
            case Subject.Calf:return calf.transform.position+V(-5,16,0);
            default:return (Center(Subject.Bellback,t)+(t<54?Center(Subject.Ray,t):Center(Subject.Calf,t)))*.5f;
        }
    }
    public float Span(Subject s,float t){
        switch(s){case Subject.Bellback:return tuning.adultLengthMetres*.884f;case Subject.Ray:return tuning.rayWingspanMetres*.676f;case Subject.Calf:return tuning.calfLengthMetres*.937f;case Subject.Crane:return 97;case Subject.Ferry:return 83;case Subject.Birds:return 66;default:return Vector3.Distance(Center(Subject.Bellback,t),t<54?Center(Subject.Ray,t):Center(Subject.Calf,t))+97;}
    }
    public float Sight(Subject s,float t){
        if(s==Subject.Calf&&t<54||s==Subject.Bellback&&t<4||s==Subject.Ray&&(t<20||t>59))return 0;
        Vector3 pos=Center(s,t),eye=camera.transform.position,dir=pos-eye;var sight=new Ray(eye,dir.normalized);
        foreach(var box in occluders)if(box.IntersectRay(sight,out float d)&&d<dir.magnitude-18)return 0;
        float dust=(t>45&&t<58)?Incident.Pulse(t,49,3.2f)*Mathf.Clamp01(1-Mathf.Abs(pos.x-28)/68):0;
        float bank=weather==1?.19f*Mathf.Clamp01(1-Mathf.Abs(pos.x-FrontX)/165):0;return Mathf.Clamp01(1-.48f*dust-bank-(weather==1?.04f:0));
    }
}
