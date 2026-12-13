using UnityEngine;
using static HarborMesh;

internal sealed partial class HarborWorld {
    Transform[] banks,fishers,dockers,bells,plume;
    Material mistBank;
    float relay=-1;
    public float Gust{get;private set;}
    public float Rain{get;private set;}
    public float FrontX{get;private set;}
    public void RelayAt(float second){relay=second;}
    float TurnAt(float t)=>relay<0?0:Incident.Ease(relay+tuning.bridgeResponseSeconds,relay+tuning.bridgeResponseSeconds+13.4f,t);
    void WeatherKit(){
        mistBank=new Material(cloud);mistBank.SetColor("_Cloud",new Color(.57f,.66f,.66f,.12f));
        banks=new Transform[12];for(int i=0;i<banks.Length;i++)banks[i]=Card("Traveling sea mist",root,mistBank).transform;
        var spray=new Material(cloud);spray.SetColor("_Cloud",new Color(.82f,.84f,.77f,.79f));
        plume=new Transform[25];for(int i=0;i<plume.Length;i++)plume[i]=Card("Impact plume",root,spray).transform;
        dockers=new Transform[23];for(int i=0;i<dockers.Length;i++)dockers[i]=Figure(root,31+i);
        fishers=new Transform[6];var paint=C("917359");
        for(int i=0;i<fishers.Length;i++){
            var m=new HarborMesh();float k=.7f+i%3*.15f;
            for(int side=-1;side<=1;side+=2){
                Vector3 a=V(-9,0,0),b=V(-5,2.3f,2.2f*side),c=V(5,2.3f,2.2f*side),d=V(9,1.7f,0);
                if(side<0)m.Quad(a,b,c,d,paint);else m.Quad(d,c,b,a,paint);
                m.Beam(b,c,.23f,cream);
            }
            m.Box(V(-.7f,1.5f,0),V(12,.4f,3.5f),iron);m.Box(V(-2.6f,2.55f,0),V(3,2,2.8f),cream);
            m.Beam(V(1,1.5f,0),V(1,9.2f,0),.23f,paint);m.Beam(V(1,9,0),V(6.5f,2.8f,0),.08f,iron);
            fishers[i]=m.Make("Inshore fishing boat",root,surface).transform;fishers[i].localScale=Vector3.one*k;
        }
        bells=new Transform[5];for(int i=0;i<bells.Length;i++){
            var m=new HarborMesh();m.Cylinder(V(0,-.85f,0),1.8f,2.1f,iron,8,1.3f);
            m.Cylinder(V(0,1,0),1.04f,2.1f,rust,7,.77f);m.Cylinder(V(0,3,0),.48f,2.2f,cream,6);
            m.Cylinder(V(0,5,0),.82f,.6f,redPaint,6,.2f);bells[i]=m.Make("Channel buoy",root,surface).transform;
        }
    }
    void AdvanceWeather(float t){
        float s=seed*.00176f;
        FrontX=Mathf.Lerp(-355,353,Incident.Ease(11,64,t))+38*Mathf.Sin(s*4.5f);
        Gust=Mathf.Clamp01(.24f+.41f*Mathf.Sin(t*.31f+s)+.31f*Mathf.Sin(t*.097f+1.5f)+.12f*Mathf.Sin(t*1.24f+s));
        Rain=weather==2?Mathf.Clamp01(.16f+.58f*Incident.Ease(6,22,t)*(1-Incident.Ease(52,71,t))+.24f*Gust)*tuning.squallIntensity:0;
        Fog=weather==1?tuning.seaFogDensity+.31f*Mathf.Sin(t*.085f+s):weather==2?1.05f+.37f*Rain:.78f+.12f*Mathf.Sin(t*.051f+s);
        Shader.SetGlobalFloat("_Gust",Gust*(weather==2?1:.28f));Shader.SetGlobalFloat("_Rain",Rain);
        mistBank.SetColor("_Cloud",new Color(.67f,.71f,.68f,weather==1?.28f:weather==2?.11f:.048f));
        for(int i=0;i<banks.Length;i++){
            float phase=i*2.49f;
            float x=FrontX+(i%4-1.5f)*184+Mathf.Cos(phase)*47;
            banks[i].position=V(x,8+i%3*10+5*Mathf.Sin(t*.055f+phase),73+(i/4)*105+Mathf.Sin(phase)*24);
            float width=weather==1?195:134;banks[i].localScale=V(width+38*Mathf.Sin(phase),22+(i%4)*10,1);
        }
        for(int i=0;i<plume.Length;i++){
            float age=t-44.35f-(i%7)*.115f;bool live=age>0&&age<4.8f;var p=plume[i];
            if(p.gameObject.activeSelf!=live)p.gameObject.SetActive(live);if(!live)continue;
            float angle=i*2.39996f,velocity=13+(i*13%28);float rise=age*velocity-5.5f*age*age;
            p.position=V(-8+Mathf.Cos(angle)*(7+age*(4+i%8)),Mathf.Max(1,4+rise),153+Mathf.Sin(angle)*(17+age*3));
            float envelope=Mathf.Min(1,age*5,(4.8f-age)*1.5f);p.localScale=V(3+age*4.2f,10+age*2.6f+(i%5),1)*envelope;
        }
        float warn=TurnAt(t);
        for(int i=0;i<dockers.Length;i++){
            bool close=i<15;float x=close?-37+(i*19%109):-418+i%6*13;float z=close?135+(i%4)*4:110+i%3*4;
            float react=Incident.Ease(36+(i*7%14)-warn*2,49+(i%5)*1.1f,t);
            float walk=react*(1-Incident.Ease(50,65,t));float shelter=(weather==2?Rain*2.1f:0);
            dockers[i].position=V(x+(close?1:-1)*(react*(i%2==0?8:14)+shelter),close?6.6f:5.6f,z+react*(2+i%4));
            dockers[i].rotation=Quaternion.Euler(2*walk,24*Mathf.Sin(t*.16f+i),-walk*(7+Mathf.Sin(t*7+i)*4));
        }
        for(int i=0;i<fishers.Length;i++){
            float moor=i%2==1?3:12;fishers[i].position=V(-455+i*157+Mathf.Sin(t*.036f+i)*moor,.5f+Mathf.Sin(t*.74f+i)*(.37f+Rain*.3f),286-i%3*20);
            fishers[i].rotation=Quaternion.Euler(Mathf.Cos(t*.9f+i)*3,15*Mathf.Sin(i*2.1f)+t*.08f,Mathf.Sin(t*.7f+i)*2.4f);
        }
        for(int i=0;i<bells.Length;i++){
            bells[i].position=V(-348+i*151,.45f+Mathf.Sin(t*1.16f+i*1.8f)*.52f,46+24*(i%3));
            bells[i].rotation=Quaternion.Euler(Gust*5,0,Mathf.Sin(t*.83f+i)*5.6f*(1+Rain));
        }
    }
}
