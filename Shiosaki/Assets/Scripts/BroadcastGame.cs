using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class BroadcastGame : MonoBehaviour {
    enum Room { Desk, Field, Contact, Replay, Manual, Negatives, Survey, Dispatches }
    Room room=Room.Desk;
    HarborWorld world;
    FieldAudio sound;
    RenderTexture raw,print;
    Material optics;
    Texture2D stationArt;
    int era=1,weather,seed=817,combo,coveragePoints,markPoints,archiveSlot;
    float t,x,y,fov,desiredX,desiredY,desiredFov,speed,coverageExact,quality,steady,focus,archiveFlash,capturedFlash;
    float relayTime=-1;bool bridgeSpoke;
    float feedbackUntil,captionUntil,lastMark=-5,lastRecord=-1,previousTime;
    string feedback="",caption="",creditTitle="",contactDetail="";
    bool paused,muted,subtitles=true,softOptics,gyro,demonstration,hold,menuCredits;
    bool stateDirty=true;
    readonly List<LensSample> track=new List<LensSample>();
    readonly List<ShotCard> cards=new List<ShotCard>();
    TapeRecord record; readonly TapeRecord[] saved=new TapeRecord[3];
    int bestMoment=-1, cuesSent, lensSelection,contactPage,manualPage;
    readonly float[] lensStops={18f,11f,6.6f,3.9f,2.6f,1.9f};
    readonly string[] weatherNames={"Last light","Sea fog","Crosswind"};
    readonly float[] cueTimes={.7f,3.2f,8.6f,14.0f,19.0f,23.5f,34.1f,41.0f,48.8f,54.1f,59.9f,66.7f};
    readonly string[] cueKeys={"RadioWest","GullsLift","BellbackCall","RadioFerry","FerryHorn","RadioEast","RadioPair","RadioCrane","CraneImpact","RadioReply","CalfReply","BellbackCall"};
    readonly string[] lines={"Watch the west quay.","[Gulls lift from the west mole]","[A low, double call across the water]","Follow the ferry.","[Two blasts from the ferry]","Look east. Above the water.","Get both in the same frame.","Hold on the crane.","[Metal strikes water]","Listen for the reply.","[A higher call, from the east]","[Two voices, heading out to sea]"};
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int ShiosakiCameraPreset();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern float ShiosakiTakePinch();
#endif
    void Awake(){
        Application.targetFrameRate=60; QualitySettings.vSyncCount=0;Screen.sleepTimeout=SleepTimeout.NeverSleep;
        #if UNITY_IOS || UNITY_ANDROID
        Screen.orientation=ScreenOrientation.AutoRotation;
        #endif
        stationArt=Resources.Load<Texture2D>("Field/StationArt");
        world=new HarborWorld(transform);sound=new FieldAudio(gameObject);
        optics=new Material(Resources.Load<Shader>("Optics/ArchiveLens"));
        // A display camera supplies the back buffer. The long lens exposes a separate film gate.
        var display=new GameObject("Presentation camera").AddComponent<Camera>();display.transform.SetParent(transform,false);
        display.clearFlags=CameraClearFlags.SolidColor;display.backgroundColor=Color.black;display.cullingMask=0;display.depth=0;display.allowHDR=false;
        era=Mathf.Clamp(PlayerPrefs.GetInt("shio.era",1),0,2);weather=Mathf.Clamp(PlayerPrefs.GetInt("shio.weather",0),0,2);
#if UNITY_WEBGL && !UNITY_EDITOR
        int kit=ShiosakiCameraPreset();if(kit>=0)era=kit;
#endif
        muted=PlayerPrefs.GetInt("shio.mute",0)!=0;subtitles=PlayerPrefs.GetInt("shio.subtitles",1)!=0;softOptics=PlayerPrefs.GetInt("shio.soft",0)!=0;
        sound.Muted(muted);sound.Bed(true);PrepareGate();SetLens(-190,41,15);CameraPose();
        for(int i=0;i<saved.Length;i++)saved[i]=Restore(i);
        ReadBook();LoadPlates();rangeSurvey=new RangeSurvey(world);PrepareTest();
        RenderPipelineManager.endCameraRendering+=PrintFrame;
    }
    void OnApplicationPause(bool background){if(background&&!testing&&!paused&&(room==Room.Field||room==Room.Replay))TogglePause();}
    void OnDestroy(){RenderPipelineManager.endCameraRendering-=PrintFrame;if(raw)raw.Release();if(print)print.Release();}
    void PrepareGate(){
        float aspect=Mathf.Clamp((float)Mathf.Max(Screen.width,1)/Mathf.Max(Screen.height,1),1.33f,2.36f);
        int w=Application.isMobilePlatform?960:1280;
        #if UNITY_STANDALONE || UNITY_EDITOR
        if(allFrames)w=1920;
        #endif
        int h=Mathf.RoundToInt(w/aspect/2)*2;
        if(raw&&raw.width==w&&raw.height==h)return;
        if(raw){world.camera.targetTexture=null;raw.Release();print.Release();Destroy(raw);Destroy(print);}
        raw=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){name="Field negative",filterMode=FilterMode.Bilinear,antiAliasing=1};
        print=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){name="Graded transmission",filterMode=FilterMode.Bilinear};
        raw.Create();print.Create();world.camera.targetTexture=raw;world.camera.aspect=(float)w/h;
    }
    int lastExposure=-1;
    void PrintFrame(ScriptableRenderContext context,Camera cam){
        if(cam!=world.camera)return;
        float seconds=(room==Room.Field||room==Room.Replay)?t:Time.unscaledTime;
        int exposure=Mathf.FloorToInt(seconds*(era==1?29.97f:18f));
        if(exposure==lastExposure&&!stateDirty)return;lastExposure=exposure;stateDirty=false;
        optics.SetFloat("_LocalRain",world.Rain);optics.SetFloat("_Period",era);optics.SetFloat("_Seconds",seconds);optics.SetFloat("_Focus",focus);
        optics.SetFloat("_Signal",.15f+((room==Room.Field||room==Room.Replay)?Incident.Pulse(t,48.8f,1)*.85f:0));optics.SetFloat("_Intensity",softOptics?.4f:1);
        UpdatePlateExposure();Graphics.Blit(raw,print,optics);
    }
    void SetLens(float nx,float ny,float nfov){x=desiredX=nx;y=desiredY=ny;fov=desiredFov=nfov;speed=0;}
    void CameraPose(){
        float magnify=10f/fov,wind=weather==2?(1.2f+world.Gust*2.3f)*world.tuning.crosswindStrength:1;
        float wobble=world.tuning.handheldSway*(hold?.16f:1f)*(softOptics?.36f:1f)*wind*(era==0?.91f:era==2?1.16f:.60f);
        float sx=Incident.Noise(t*.93f,17.12f)*wobble*3,sy=Incident.Noise(t*.7f,54.81f)*wobble*2;
        float blast=t>=48.8f?Mathf.Sin((t-48.8f)*32)*Incident.Pulse(t,48.8f,.74f)*1.2f:0;
        Vector3 center=new Vector3(x+sx,y+sy+blast,180);
        Vector3 station=CameraStation();world.camera.transform.position=station;
        float roll=era==2?(Mathf.Sin(t*.71f)*1.28f+Mathf.Sin(t*.28f+2)*.53f)*(hold?.51f:1f)*(softOptics?.46f:1f):0;
        world.camera.transform.rotation=Quaternion.LookRotation(center-station,Vector3.up)*Quaternion.Euler(0,0,wobble*.12f*Mathf.Sin(t*.61f)*magnify+roll);
        if(room==Room.Replay&&replayHasRotation)world.camera.transform.rotation=replayRotation;
        world.camera.fieldOfView=fov;
        int exposure=Mathf.FloorToInt(t*(era==1?29.97f:18f));
        bool open=stateDirty||exposure!=lastExposure;
        world.camera.enabled=open;world.Reflect(open,exposure,t);
    }
    void StartRoll(bool preview=false){
        commission=0;plateIndex=-1;matching=registered=printRaised=false;rollStart=0;rollEnd=Incident.Duration;editBonus=0;editName="";shutter=0;braceLatch=false;
        DisposeLiveCards(); track.Clear();cards.Clear();stateDirty=true;record=null;demoMarked=0;
        relayTime=-1;bridgeSpoke=false;SetLens(-225,40,14.7f);t=previousTime=0;paused=false;demonstration=preview;room=Room.Field;quality=0;combo=0;steady=0;
        focus=0;coverageExact=0;coveragePoints=markPoints=cuesSent=0;bestMoment=-1;lastRecord=-1;lastMark=-5;feedbackUntil=captionUntil=-1;
        creditTitle="";archiveFlash=capturedFlash=0;hold=false;menuCredits=false;FingerReset();
        seed=world.tuning.incidentSeed+weather*137;world.Live(true);world.SetAssignment(weather,seed,era);world.Evaluate(0);CameraPose();sound.Pause(false);sound.StopCues();sound.Bed(false);
        if(!testing){PlayerPrefs.SetInt("shio.era",era);PlayerPrefs.SetInt("shio.weather",weather);PlayerPrefs.Save();}
    }
    void Update(){
        PrepareGate();if(printingLoop){if(Input.GetKeyDown(KeyCode.Escape))cancelLoop=true;return;}if(TestTick())return;ReportPlayerState();
#if UNITY_WEBGL && !UNITY_EDITOR
        float pinchFactor=ShiosakiTakePinch();
        if(!Mathf.Approximately(pinchFactor,1)){
            if(room==Room.Field&&!paused&&!demonstration)Zoom(pinchFactor);
            else if(room==Room.Survey&&study!=null)study.Zoom(pinchFactor);
        }
#endif
        world.Live(!paused&&(room==Room.Field||room==Room.Replay));
        if(room==Room.Survey){UpdateStudy(Time.unscaledDeltaTime);return;}
        if(room==Room.Field||room==Room.Replay){
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.P))TogglePause();
            if(paused)return;
            float dt=Time.unscaledDeltaTime;Advance(dt);
        }else if(room==Room.Desk){if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))StartRoll();}
        else if(Input.GetKeyDown(KeyCode.Escape))Desk();
    }
    void Advance(float dt){
        bool replay=room==Room.Replay;
        previousTime=t;t=Mathf.Min(rollEnd,t+dt);
        world.Evaluate(t);
        if(replay)SampleReplay();else if(demonstration)Director(dt);else Operate(Mathf.Min(dt,.16f));
        shutter=Mathf.Max(0,shutter-dt*5.3f);CameraPose();ReadRegister();Cues();sound.Weather(world.Rain);archiveFlash=Mathf.Max(0,archiveFlash-dt);capturedFlash=Mathf.Max(0,capturedFlash-dt);
        if(!replay){
            FrameScore(Mathf.Min(dt,.28f));
            if(t-lastRecord>=.095f||track.Count==0){track.Add(CaptureLens());lastRecord=t;}
            if(demonstration)DirectorMark();
            if(Input.GetKeyDown(KeyCode.Space)&&!demonstration)Mark();
        }
        if(t>=rollEnd){if(replay){room=Room.Contact;sound.StopCues();sound.Bed(true);}else Finish();}
    }
    void Cues(){
        if(relayTime>=0&&!bridgeSpoke&&t>=relayTime+1.1f){bridgeSpoke=true;sound.Radio("RadioTurn");caption="They got the signal. Turning east.";captionUntil=t+3.25f;}

        if(weather==1&&((previousTime<27.6f&&t>=27.6f)||(previousTime<52.5f&&t>=52.5f)))sound.Emit("FogBell",.58f,.62f);
        while(cuesSent<cueTimes.Length&&t>=cueTimes[cuesSent]){
            int i=cuesSent++;if(cueKeys[i].StartsWith("Radio"))sound.Radio(cueKeys[i]);
            else sound.Emit(cueKeys[i],i==10?.64f:i<=2?-.52f:i==8?.11f:0);
            caption=lines[i];captionUntil=t+(cueKeys[i].StartsWith("Radio")?3.6f:2.5f);
        }
    }
    float Measure(Subject subject){
        if(subject==Subject.Pair){
            Subject b=t<54?Subject.Ray:Subject.Calf;
            Vector3 p1=GatePoint(world.camera.WorldToViewportPoint(world.Center(Subject.Bellback,t))),p2=GatePoint(world.camera.WorldToViewportPoint(world.Center(b,t)));
            if(Mathf.Min(p1.x,p2.x)<.045f||Mathf.Max(p1.x,p2.x)>.955f||Mathf.Min(p1.y,p2.y)<.065f||Mathf.Max(p1.y,p2.y)>.935f)return 0;
        }
        Vector3 p=world.Center(subject,t),v=GatePoint(world.camera.WorldToViewportPoint(p));
        if(v.z<=0||v.x<.015f||v.x>.985f||v.y<.02f||v.y>.98f)return 0;
        float fraction=world.Span(subject,t)/(2*v.z*Mathf.Tan(fov*.5f*Mathf.Deg2Rad)*world.camera.aspect*Gate().width);
        float size=Mathf.Clamp01(fraction/.29f)*Mathf.Clamp01((1.83f-fraction)/.62f);
        float comp=Mathf.Clamp01(1.13f-Mathf.Max(Mathf.Abs(v.x-.5f)*1.45f,Mathf.Abs(v.y-.5f)*1.58f));
        float stable=Mathf.Clamp01(1.08f-speed/270);
        return size*comp*world.Sight(subject,t)*(.55f+.45f*stable);
    }
    void FrameScore(float dt){
        float q=0;int pick=-1;
        if(shutter>.35f){quality=0;bestMoment=-1;steady=Mathf.Max(0,steady-dt);return;}
        for(int i=0;i<Incident.Moments.Length;i++){
            var m=Incident.Moments[i];if(t<m.start||t>m.end)continue;
            float value=Measure(m.subject);if(value>q){q=value;pick=i;}
        }
        bestMoment=pick;quality=q;
        float baseQ=Mathf.Max(Measure(Subject.Bellback)*.65f,Measure(Subject.Ferry)*.52f);
        steady=Mathf.MoveTowards(steady,Mathf.Max(q,baseQ)>.53f?1:0,dt*(q>.53f?.52f:1.5f));
        coverageExact+=dt*Mathf.Max(q,baseQ)*(6+4*steady);coveragePoints=Mathf.FloorToInt(coverageExact);
    }
    void Mark(){
        if(room!=Room.Field||paused||shutter>.18f||t-lastMark<.48f)return;
        lastMark=t;bool good=bestMoment>=0&&quality>=.37f;
        if(!good){sound.Mark(false);feedback="Nothing legible in that cut";feedbackUntil=t+1.65f;combo=0;return;}
        var m=Incident.Moments[bestMoment];float timing=Mathf.Clamp01(1-Mathf.Abs(t-m.peak)/Mathf.Max(3.5f,m.end-m.start));
        float q=Mathf.Clamp01(quality*(.72f+.28f*timing)*(.86f+.14f*steady));int val=Mathf.RoundToInt(80+q*245);
        var old=cards.Find(c=>c.moment==bestMoment);
        if(old!=null&&old.score>=val){if(TryRegister()){feedback=editName;feedbackUntil=t+2.4f;sound.Mark(true);return;}sound.Mark(false);feedback="Already filed a stronger frame";feedbackUntil=t+1.5f;return;}
        Texture2D shot=Still();if(old!=null){markPoints-=old.score;if(old.picture)Destroy(old.picture);cards.Remove(old);}else combo++;
        var card=new ShotCard{moment=bestMoment,score=val,quality=q,time=t,picture=shot,ranges=rangeSurvey.Take(shot,Gate()),anchor=world.Center(m.subject,t),span=world.Span(m.subject,t)};
        cards.Add(card);if(bestMoment==2&&relayTime<0){relayTime=t;world.RelayAt(t);}
        markPoints+=val;sound.Mark(true);editName="";if(old==null)PairBonus(bestMoment);TryRegister();feedback=editName.Length>0?editName:m.slug.ToUpperInvariant()+"   +"+val;feedbackUntil=t+2.3f;capturedFlash=.22f;
    }
    Texture2D Still(){
        int w=640;return ReadPrint(w,Mathf.RoundToInt(w/(era==0?1.37f:1.33333f)),Gate(),true);
    }
    Texture2D ReadPrint(int width,int height,Rect crop,bool clean){
        var old=RenderTexture.active;var tile=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
        RenderTexture source=print,cleanFrame=null;
        if(clean&&matching&&printRaised){cleanFrame=RenderTexture.GetTemporary(print.width,print.height,0,RenderTextureFormat.ARGB32);optics.SetFloat("_ShowPlate",0);Graphics.Blit(raw,cleanFrame,optics);source=cleanFrame;stateDirty=true;}
        Graphics.Blit(source,tile,crop.size,crop.position);RenderTexture.active=tile;
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply(false);RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(tile);if(cleanFrame)RenderTexture.ReleaseTemporary(cleanFrame);return tex;
    }
    void Finish(){
        bool calf=cards.Exists(c=>c.moment==7),family=cards.Exists(c=>c.moment==8),crane=cards.Exists(c=>c.moment==5),ferry=cards.Exists(c=>c.moment==2||c.moment==6);
        string line=calf&&family?"THE THIRD CALL":calf?"A VOICE FROM THE EAST":crane&&ferry?"THE FERRY THAT HELD COURSE":crane?"CRANE LOST AT WEST QUAY":ferry?"ALL EYES ON THE FERRY":cards.Count>0?"WITNESSES ON THE WATER":"THE UNSEEN INCIDENT";
        string deck=calf?"Your recording places a smaller animal beyond the east breakwater.":crane?"Your recording fixes the moment the No. 3 crane fell into the harbor.":ferry?"The ferry crew's response leads the evening edition.":cards.Count>0?"Your field pictures entered the Shiosaki station archive.":"The desk received a continuous feed without a marked observation.";
        track.Add(CaptureLens());cards.Sort((l,r)=>l.time.CompareTo(r.time));
        if(relayTime>=0&&cards.Exists(c=>c.moment==6)&&!calf){line="THE SIGNAL GOT THROUGH";deck="Your producer relayed the deckhand's flag. The ferry changed course before the crane fell.";}
        if(plateIndex>=0){line=matching?(registered?"FORTY YEARS APART":"A DIFFERENT ANGLE"):"THE PRINT IN MOTION";deck=matching?(registered?"Your field frame registers against the 1946 negative. The two shorelines line up.":"Your contact sheet preserves the part of the present that you found."):"Fourteen seconds of moving observations from the recovered exposure.";}
        record=new TapeRecord{dispatch=commission,relayed=relayTime>=0,relayTime=relayTime,era=era,weather=weather,seed=seed,score=coveragePoints+markPoints+(int)editBonus,coverage=coveragePoints,bonus=(int)editBonus,start=rollStart,end=rollEnd,plate=plateIndex,excerpt=plateIndex>=0,registered=registered,duration=t-rollStart,headline=line,byline=deck,track=track.ToArray(),cards=cards.ToArray()};
        if(!demonstration&&!testing&&plateIndex<0){
            FileDispatch(record);StoreRecord(record);var previous=saved[era];saved[era]=record;
            if(previous!=null&&previous!=record)foreach(var c in previous.cards)if(c.picture)Destroy(c.picture);
        }
        room=Room.Contact;contactPage=calf?cards.FindIndex(c=>c.moment==7):crane?cards.FindIndex(c=>c.moment==5):0;contactDetail="";paused=false;sound.StopCues();sound.Bed(true);
    }
    void StoreRecord(TapeRecord r){
        try{foreach(var c in r.cards)if(c.picture)c.file=Convert.ToBase64String(c.picture.EncodeToJPG(78));
            WriteTape(r,JsonUtility.ToJson(r));}
        catch(Exception e){Debug.LogWarning("Field archive save: "+e.Message);}
    }
    TapeRecord Restore(int index){
        string path=TapePath(index);
        foreach(string candidate in new[]{path,path+".next",path+".previous",null}){
            TapeRecord restored=null;
            try{
                string json;
                if(candidate==null)json=PlayerPrefs.GetString("shio.tape2."+index,"");
                else{if(!System.IO.File.Exists(candidate))continue;json=System.IO.File.ReadAllText(candidate);}
                if(string.IsNullOrEmpty(json))continue;
                restored=JsonUtility.FromJson<TapeRecord>(json);
                if(restored==null||restored.schema!=2||restored.era!=index||restored.track==null||restored.track.Length<2||restored.cards==null)continue;
                if(Array.Exists(restored.cards,c=>c==null||c.moment<0||c.moment>=Incident.Moments.Length))continue;
                foreach(var c in restored.cards)if(!string.IsNullOrEmpty(c.file)){
                    c.picture=new Texture2D(2,2);
                    if(!c.picture.LoadImage(Convert.FromBase64String(c.file)))throw new FormatException("Unreadable field print");
                }
                return restored;
            }catch(Exception){
                if(restored?.cards!=null)foreach(var card in restored.cards)if(card!=null&&card.picture)Destroy(card.picture);
            }
        }
        return null;
    }
    void DisposeLiveCards(){foreach(var c in cards)if(c.picture&&Array.FindIndex(saved,s=>s!=null&&Array.IndexOf(s.cards,c)>=0)<0)Destroy(c.picture);}
    LensSample CaptureLens()=>new LensSample(t,x,y,fov){rotation=world.camera.transform.rotation,blur=focus,shut=shutter};
    Quaternion replayRotation;bool replayHasRotation;
    int replayIndex;
    void PlayTape(TapeRecord r,float start=0){
        if(r==null)return;record=r;era=r.era;weather=r.weather;seed=r.seed;rollStart=r.start;rollEnd=r.end>r.start?r.end:Incident.Duration;t=Mathf.Clamp(start,rollStart,rollEnd-.1f);
        room=Room.Replay;paused=false;replayIndex=0;cuesSent=0;while(cuesSent<cueTimes.Length&&cueTimes[cuesSent]<t)cuesSent++;
        captionUntil=feedbackUntil=-1;sound.Pause(false);sound.StopCues();sound.Bed(false);world.Live(true);world.SetAssignment(weather,seed,era);relayTime=r.relayed?r.relayTime:-1;bridgeSpoke=relayTime>=0&&t>=relayTime+1.1f;world.RelayAt(relayTime);world.Evaluate(t);SampleReplay();CameraPose();stateDirty=true;
    }
    void SampleReplay(){var a=record.track;while(replayIndex+1<a.Length-1&&a[replayIndex+1].time<=t)replayIndex++;
        LensSample p=a[replayIndex],q=a[Mathf.Min(a.Length-1,replayIndex+1)];
        float f=Mathf.InverseLerp(p.time,q.time,t);SetLens(Mathf.Lerp(p.x,q.x,f),Mathf.Lerp(p.y,q.y,f),Mathf.Lerp(p.fov,q.fov,f));
        replayHasRotation=Quaternion.Dot(p.rotation,p.rotation)>.5f&&Quaternion.Dot(q.rotation,q.rotation)>.5f;
        if(replayHasRotation)replayRotation=Quaternion.Slerp(p.rotation,q.rotation,f);focus=Mathf.Lerp(p.blur,q.blur,f);shutter=Mathf.Lerp(p.shut,q.shut,f);}
    void TogglePause(){paused=!paused;sound.Pause(paused);FingerReset();}
    void Desk(){room=Room.Desk;paused=false;contactDetail="";menuCredits=false;sound.Pause(false);sound.StopCues();sound.Bed(true);FingerReset();}
}
