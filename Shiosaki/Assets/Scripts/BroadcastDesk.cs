using System.Collections.Generic;
using UnityEngine;

public sealed partial class BroadcastGame {
    static readonly Color ink=new Color(.041f,.063f,.069f),paper=new Color(.953f,.935f,.85f),mutedText=new Color(.69f,.74f,.71f),red=new Color(.979f,.351f,.215f),rule=new Color(.78f,.82f,.77f,.31f),amber=new Color(.94f,.76f,.46f);
    Font displayFont,monoFont;
    Texture2D fadeTexture,disc;
    readonly Dictionary<int,GUIStyle> typography=new Dictionary<int,GUIStyle>();
    bool braceLatch;
    float Scale=>Mathf.Min(Screen.width/1200f,Screen.height/720f);
    float DeskWidth=>Screen.width/Mathf.Max(.01f,Scale);
    float DeskHeight=>Screen.height/Mathf.Max(.01f,Scale);
    float Left=>Mathf.Max(36,Screen.safeArea.xMin/Mathf.Max(.01f,Scale)+16);
    float Right=>DeskWidth-Mathf.Max(36,(Screen.width-Screen.safeArea.xMax)/Mathf.Max(.01f,Scale)+16);
    float Foot=>Mathf.Max(16,Screen.safeArea.yMin/Mathf.Max(.01f,Scale)+8);
    Vector2 ScreenToDesk(Vector2 p)=>new Vector2(p.x,Screen.height-p.y)/Mathf.Max(.01f,Scale);
    void PrepareUI(){
        if(fadeTexture)return;
        displayFont=Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");monoFont=Resources.Load<Font>("Fonts/IBMPlexMono-Medium");
        fadeTexture=new Texture2D(256,1,TextureFormat.RGBA32,false);fadeTexture.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<256;i++){float q=i/255f;fadeTexture.SetPixel(i,0,new Color(.015f,.035f,.042f,Mathf.Lerp(.98f,0,Mathf.SmoothStep(0,1,q))));}fadeTexture.Apply();
        disc=new Texture2D(32,32,TextureFormat.RGBA32,false);for(int y=0;y<32;y++)for(int x=0;x<32;x++)disc.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(15.3f-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f)))));disc.Apply();
    }
    static void Block(Rect r,Color c){var o=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=o;}
    void Dot(float x,float y,float size,Color c){var o=GUI.color;GUI.color=c;GUI.DrawTexture(new Rect(x,y,size,size),disc);GUI.color=o;}
    void Rule(float x,float y,float w,Color c){Block(new Rect(x,y,w,1),c);}
    void Label(float x,float y,float w,float h,string value,int size,Color color,bool mono=false,TextAnchor align=TextAnchor.UpperLeft,bool wrap=false){
        int id=size*128+(mono?64:0)+(wrap?32:0)+(int)align;
        if(!typography.TryGetValue(id,out var st)){
            st=new GUIStyle {font=mono?monoFont:displayFont,fontSize=size,alignment=align,wordWrap=wrap,clipping=TextClipping.Clip,richText=false,padding=new RectOffset(0,0,0,0)};
            typography.Add(id,st);
        }
        st.normal.textColor=color;GUI.Label(new Rect(x,y,w,h),value,st);
    }
    bool Button(Rect r,string s,bool primary=false,bool selected=false,int size=17){
        bool hot=r.Contains(Event.current.mousePosition);
        Color bg=primary?red:selected?paper:hot?new Color(.19f,.23f,.23f,.97f):new Color(.08f,.112f,.116f,.95f);
        Block(r,bg);if(!primary&&!selected)Rule(r.x,r.yMax-1,r.width,rule);
        Label(r.x+4,r.y,r.width-8,r.height,s,size,primary||selected?ink:paper,true,TextAnchor.MiddleCenter);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void Station(float left,float top){
        Block(new Rect(left,top+1,5,22),red);Block(new Rect(left+8,top+6,5,17),red);Block(new Rect(left+16,top+11,5,12),red);
        Label(left+31,top-1,390,26,"SHIOSAKI  /  FIELD SERVICE",14,paper,true,TextAnchor.MiddleLeft);
    }
    void Picture(Rect r,Texture tex,ScaleMode mode=ScaleMode.ScaleAndCrop){if(tex)GUI.DrawTexture(r,tex,mode,false);}
    string TC(float seconds)=>string.Format("{0:00}:{1:00}",Mathf.FloorToInt(seconds)/60,Mathf.FloorToInt(seconds)%60);
    void OnGUI(){
        PrepareUI();float s=Scale;var before=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));GUI.depth=0;
        if(printingLoop)PrintProgress();else if(room==Room.Dispatches)DispatchDesk();else if(room==Room.Survey)SurveyRoom();else if(room==Room.Negatives)Negatives();else if(room==Room.Desk)Menu();else if(room==Room.Manual)Manual();else if(room==Room.Field||room==Room.Replay)Field();else ContactSheet();
        GUI.matrix=before;
    }
    void Menu(){
        float w=DeskWidth,h=DeskHeight,l=Left,r=Right;
        Picture(new Rect(0,0,w,h),stationArt);GUI.DrawTexture(new Rect(0,0,w*.78f,h),fadeTexture);
        Block(new Rect(0,h-60,w,60),new Color(.025f,.045f,.051f,.91f));
        Station(l,34);Label(r-300,29,300,28,"FIELD ASSIGNMENT   /   01",14,paper,true,TextAnchor.MiddleRight);
        float mid=(h-720)*.47f;
        Label(l,124+mid,460,24,"THE THIRD CALL     /     SETO INLAND SEA",14,amber,true);
        Label(l-4,149+mid,665,106,"HOLD THE SHOT",99,paper);
        Rule(l,274+mid,443,rule);
        Label(l,290+mid,494,78,"Two giants off the west quay. You have the long lens.\nWhat makes the evening edition is up to you.",24,paper,false,TextAnchor.UpperLeft,true);
        Label(l,382+mid,300,23,"CAMERA DEPARTMENT",13,mutedText,true);
        float ey=407+mid;
        CameraLabel(l,ey,143,"1946","16 MM REEL",era==0);if(GUI.Button(new Rect(l,ey,143,61),GUIContent.none,GUIStyle.none))era=0;
        CameraLabel(l+151,ey,143,"1976","SUPER 8",era==2);if(GUI.Button(new Rect(l+151,ey,143,61),GUIContent.none,GUIStyle.none))era=2;
        CameraLabel(l+302,ey,143,"1986","FIELD TAPE",era==1);if(GUI.Button(new Rect(l+302,ey,143,61),GUIContent.none,GUIStyle.none))era=1;
        if(Button(new Rect(l,476+mid,445,41),"WEATHER   /   "+weatherNames[weather].ToUpperInvariant()+"    >",false,false,14))weather=(weather+1)%weatherNames.Length;
        if(Button(new Rect(l,538+mid,287,62),era==1?"GO ON AIR     >":"ROLL FILM     >",true,false,20))StartRoll();
        if(Button(new Rect(l+296,538+mid,149,62),"FIELD GUIDE",false,false,15)){room=Room.Manual;manualPage=0;}
        if(Button(new Rect(l,607+mid,287,41),"ASSIGNMENT BOOK",false,false,14))room=Room.Dispatches;
        Label(r-365,h-138,365,31,"THE THIRD CALL",25,paper,false,TextAnchor.MiddleRight);
        Label(r-365,h-100,365,27,"SHIOSAKI BAY  /  JAPAN",13,paper,true,TextAnchor.MiddleRight);
        float by=h-54;
        if(Button(new Rect(l,by,158,43),"WATCH A TAKE",false,false,13))StartRoll(true);
        if(plates.Length>0&&Button(new Rect(l+167,by,179,43),"NEGATIVE FILE",false,false,13)){room=Room.Negatives;galleryIndex=0;}
        if(saved[era]!=null&&Button(new Rect(l+355,by,193,43),"LAST FIELD TAPE",false,false,13)){record=saved[era];contactPage=0;contactDetail="";demonstration=false;room=Room.Contact;}
        if(Button(new Rect(r-134,by,134,43),muted?"SOUND  OFF":"SOUND  ON",false,false,13))SetMute(!muted);
        if(Button(new Rect(r-267,by,123,43),"CREDITS",false,false,13)){room=Room.Manual;manualPage=2;}
    }
    void SetMute(bool value){muted=value;sound.Muted(value);PlayerPrefs.SetInt("shio.mute",value?1:0);PlayerPrefs.Save();}
    void Manual(){
        float w=DeskWidth,h=DeskHeight,l=Left,r=Right;
        Block(new Rect(0,0,w,h),ink);Station(l,33);if(Button(new Rect(r-153,24,153,44),"BACK TO DESK",false,false,14))Desk();
        Rule(l,83,r-l,rule);Label(l,107,800,77,manualPage==2?"TRANSMISSION CREDITS":"THE FIELD GUIDE",62,paper);
        int page=manualPage;
        if(Button(new Rect(l,205,187,43),"THE ASSIGNMENT",false,page==0,14))manualPage=0;
        if(Button(new Rect(l+196,205,178,43),"CAMERA SETUP",false,page==1,14))manualPage=1;
        if(Button(new Rect(l+383,205,138,43),"CREDITS",false,page==2,14))manualPage=2;
        if(manualPage==0){
            ManualRow(285,"01  /  FIND","Drag the picture to pan. Follow motion, calls and the producer's radio. The shoreline scale tells you which way to look.");
            ManualRow(382,"02  /  FRAME","Pinch or scroll to zoom. Keep subjects readable. Wide shots can establish a relationship that a close-up misses.");
            ManualRow(479,"03  /  MARK","Press MARK SHOT or Space when a story breaks. Sustained coverage earns points between marks. File a better frame to replace an earlier one.");
            Label(l,h-73,r-l,46,"KEYBOARD    Arrows / WASD pan     Q / E zoom     B brace     P pause",15,amber,true);
        }else if(manualPage==1){
            ManualRow(278,"EQUIPMENT",era==0?"The 16 mm reel exposes 18 frames a second. A softer long lens and an unsteady gate give this reconstruction its press-film character.":era==2?"The 1976 colour-reversal cartridge runs at 18 frames a second aboard a drifting launch. Brace your elbows to steady the horizon. Bright areas bleed warm light into the emulsion.":"The 1986 tape records 29.97 pictures a second. Its zoom reaches further. Horizontal colour bleed and tracking noise build during impact.");
            if(Button(new Rect(l,410,275,53),subtitles?"CAPTIONS   ON":"CAPTIONS   OFF",false,subtitles)){subtitles=!subtitles;PlayerPrefs.SetInt("shio.subtitles",subtitles?1:0);PlayerPrefs.Save();}
            if(Button(new Rect(l+287,410,324,53),softOptics?"GRAIN & SWAY   LOW":"GRAIN & SWAY   FULL",false,softOptics)){softOptics=!softOptics;PlayerPrefs.SetInt("shio.soft",softOptics?1:0);PlayerPrefs.Save();}
            if(Application.platform!=RuntimePlatform.WebGLPlayer&&SystemInfo.supportsGyroscope&&Button(new Rect(l,480,275,53),gyro?"GYRO TRIM   ON":"GYRO TRIM   OFF",false,gyro)){gyro=!gyro;Input.gyro.enabled=gyro;}
            Label(l,h-82,r-l,44,"Brace reduces camera sway. Touch controls work with captions and sound independently.",20,mutedText);
        }else{
            ManualRow(277,"PRODUCTION","Original creatures, harbor miniatures, score and field recordings synthesized for this fictional broadcast. Photographic harbor plates and assignment art generated with AI.");
            ManualRow(385,"STATION VOICE","Japanese producer synthesized with Open JTalk and the NIT ATR503 M001 voice. Voice model distributed under Creative Commons Attribution 3.0.");
            ManualRow(488,"TYPE","Barlow Condensed by Jeremy Tribby and IBM Plex Mono by IBM. Both families distributed under the SIL Open Font License.");
            Label(l,h-78,r-l,48,"Full attributions and build sources accompany the release.",19,mutedText);
        }
    }
    void ManualRow(float y,string key,string value){
        float l=Left,r=Right;Rule(l,y,r-l,rule);Label(l,y+15,240,48,key,17,amber,true);
        Label(l+247,y+10,r-l-265,85,value,25,paper,false,TextAnchor.UpperLeft,true);
    }
    void Field(){
        float w=DeskWidth,h=DeskHeight,l=Left,r=Right;var bounds=new Rect(0,0,w,h);
        Picture(bounds,print,ScaleMode.StretchToFill);
        if(capturedFlash>0)Block(bounds,new Color(1,.96f,.82f,capturedFlash*.62f));
        Color bar=new Color(.026f,.043f,.047f,.94f);Block(new Rect(0,0,w,63),bar);
        bool playing=room==Room.Replay;
        Dot(l,24,13,playing?amber:red);Label(l+24,12,230,35,playing?"PLAYBACK":demonstration?"STATION TAKE":era==1?"ON AIR":"ROLLING",18,paper,true,TextAnchor.MiddleLeft);
        string fmt=era==0?"16 MM  /  1946":era==2?"SUPER 8  /  1976":"TAPE  /  1986";Label(w*.5f-130,12,260,35,fmt,16,mutedText,true,TextAnchor.MiddleCenter);
        Label(r-300,11,208,37,TC(t-rollStart)+"  /  "+TC(rollEnd-rollStart),16,paper,true,TextAnchor.MiddleRight);
        if(Button(new Rect(r-70,9,70,44),paused?"PLAY":"II",false,false,15))TogglePause();
        BriefInFinder(l,w);
        float edge=38,leg=20,top=89,bottom=h-114;Color line=new Color(.97f,.96f,.85f,.68f);
        FinderGate(w,h);
        if(matching&&!playing&&!paused&&plateIndex>=0){float px=r-282;Block(new Rect(px,top+13,228,69),bar);Label(px+10,top+18,208,22,"REGISTER  /  "+Mathf.RoundToInt(registry*100)+"%",13,amber,true);Label(px+10,top+43,205,27,RegisterHint(),17,paper,true);}
        // An optical centre is visible even against light sky.
        Color ret=new Color(1,.98f,.86f,.64f);float cx=w*.5f,cy=h*.5f;
        Block(new Rect(cx-13,cy,8,1.2f),ret);Block(new Rect(cx+5,cy,8,1.2f),ret);Block(new Rect(cx,cy-10,1.2f,6),ret);Block(new Rect(cx,cy+5,1.2f,6),ret);
        if(!paused){
            if(subtitles&&t<captionUntil){float cw=Mathf.Min(600,r-l-90);Block(new Rect(cx-cw*.5f,h-163,cw,37),new Color(.023f,.038f,.042f,.86f));Label(cx-cw*.5f+5,h-161,cw-10,33,caption,17,paper,true,TextAnchor.MiddleCenter);}
            if(!playing&&t<feedbackUntil){float fw=490;Block(new Rect(l+edge+11,top+15,fw,35),bar);Label(l+edge+21,top+17,fw-15,31,feedback,15,amber,true,TextAnchor.MiddleLeft);}
            if(!playing&&commission==0&&plateIndex<0&&t<4&&!demonstration){Label(l+edge+13,top+16,540,32,"WEST QUAY   /   FIND THE FIRST MOVEMENT",15,paper,true);}
        }
        Block(new Rect(0,h-90-Foot,w,90+Foot),bar);
        float yy=h-76-Foot;string loc=x< -118?"WEST MOLE":x>130?"EAST BASIN":"NO. 3 QUAY";
        Label(l,yy-3,248,24,loc,17,paper,true);Label(l,yy+27,265,34,playing?"RECORDED TRACK":string.Format("{0:0000} PTS   /   {1:00} MARKS",coveragePoints+markPoints+(int)editBonus,cards.Count),13,mutedText,true);
        if(playing){
            if(Button(new Rect(r-386,yy,105,55),"- 10 S",false,false,14))PlayTape(record,t-10);
            if(Button(new Rect(r-272,yy,104,55),"+ 10 S",false,false,14))PlayTape(record,t+10);
            if(Button(new Rect(r-158,yy,158,55),"CONTACT SHEET",false,false,14)){room=Room.Contact;sound.StopCues();sound.Bed(true);}
        }else if(demonstration){
            Label(cx-175,yy+4,350,47,"REFERENCE TAKE  /  AUTO CAMERA",14,mutedText,true,TextAnchor.MiddleCenter);
            if(Button(new Rect(r-209,yy,209,55),"TAKE THE CAMERA",true,false,15))StartRoll();
        }else{
            float zx=l+281;
            if(Button(new Rect(zx,yy,53,56),"-",false,false,23))LensClick(-1);
            Label(zx+55,yy,93,54,Mathf.RoundToInt(20.7f/fov*100)/100f+"x",17,paper,true,TextAnchor.MiddleCenter);
            if(Button(new Rect(zx+149,yy,53,56),"+",false,false,23))LensClick(1);
            if(matching){if(Button(new Rect(zx+216,yy,132,56),printRaised?"PRINT  ON":"PRINT  OFF",false,printRaised,14))printRaised=!printRaised;}
            else if(Button(new Rect(zx+216,yy,132,56),braceLatch?"BRACED":"BRACE",false,braceLatch,15))braceLatch=!braceLatch;
            float mw=211;if(Button(new Rect(r-mw,yy,mw,56),"MARK SHOT   +",true,false,18))Mark();
            float meterX=r-mw-139;Label(meterX,yy,128,24,quality>.62f?"GOOD FRAME":quality>.37f?"IN FRAME":"SEARCH",12,quality>.37f?amber:mutedText,true,TextAnchor.MiddleCenter);
            for(int i=0;i<9;i++)Block(new Rect(meterX+9+i*12.6f,yy+30,8,7),i/9f<quality?amber:rule);
        }
        float length=r-l;Block(new Rect(l,h-Foot-8,length,2),rule);Block(new Rect(l,h-Foot-8,length*Mathf.InverseLerp(rollStart,rollEnd,t),2),red);
        if(paused){
            Block(bounds,new Color(.019f,.032f,.038f,.83f));float px=cx-193,py=cy-118;
            Label(px,py,385,71,"TRANSMISSION PAUSED",48,paper,false,TextAnchor.MiddleCenter);
            if(Button(new Rect(px,py+89,386,57),"RESUME",true))TogglePause();
            if(Button(new Rect(px,py+156,386,52),"RETURN TO DESK"))Desk();
            PausedBrief(w,h);
        }
    }
    void Corners(float x,float y,float w,float h,float leg,Color c){
        for(int i=0;i<2;i++)for(int j=0;j<2;j++){float xx=x+w*i,yy=y+h*j;Block(new Rect(xx-(i==1?leg:0),yy,leg,1.3f),c);Block(new Rect(xx,yy-(j==1?leg:0),1.3f,leg),c);}
    }
    void ContactSheet(){
        if(record==null){Desk();return;}
        float w=DeskWidth,h=DeskHeight,l=Left,r=Right;Block(new Rect(0,0,w,h),ink);Station(l,31);
        Label(r-384,28,384,28,(demonstration?"STATION REFERENCE":"YOUR FIELD TAPE")+"   /   "+Year(record.era).ToString(),14,amber,true,TextAnchor.MiddleRight);
        Rule(l,77,r-l,rule);
        Label(l,92,r-l,84,record.headline,Mathf.Min(65,record.headline.Length>24?51:65),paper);
        Label(l,178,r-l,47,record.byline,23,mutedText);
        if(record.dispatch>0&&record.dispatch<=dispatches.Length){var brief=dispatches[record.dispatch-1];int filed=CountFiled(brief,record.cards);Label(l,218,r-l,26,brief.editor+"    /    "+filed+"/3 REQUESTED FRAMES"+(filed==3?"    /    FRONT PAGE":""),14,amber,true);}
        var all=record.cards;int count=all.Length;int index=count>0?Mathf.Clamp(contactPage,0,count-1):0;
        float contentW=r-l;float picW=Mathf.Min(contentW*.52f,560),picH=picW*9f/16;
        Rect shot=new Rect(l,251,picW,picH);
        if(count>0){
            Block(shot,new Color(.023f,.041f,.043f));Picture(shot,all[index].picture,ScaleMode.ScaleToFit);var m=Incident.Moments[all[index].moment];Block(new Rect(l,shot.yMax-34,picW,34),new Color(.018f,.032f,.033f,.83f));
            Label(l+12,shot.yMax-34,picW-24,34,"FRAME "+(index+1).ToString("00")+"      "+TC(all[index].time)+"      "+m.story.ToString().ToUpperInvariant(),14,paper,true,TextAnchor.MiddleLeft);
        }else{Block(shot,new Color(.09f,.13f,.14f));Label(l,shot.y,picW,picH,"NO FRAMES MARKED",21,mutedText,true,TextAnchor.MiddleCenter);}
        float tx=l+picW+38;float tw=r-tx;
        Label(tx,245,tw,28,"CONTACT SHEET    /    "+count.ToString("00")+" FRAMES",14,amber,true);
        string slug=count>0?Incident.Moments[all[index].moment].slug:"Rolling coverage";Label(tx,289,tw,66,slug.ToUpperInvariant(),39,paper);
        Label(tx,364,tw,84,count>0?Incident.Moments[all[index].moment].description:"Mark an observation from the field to include it in the station edition.",23,mutedText,false,TextAnchor.UpperLeft,true);
        if(count>0){
            if(Button(new Rect(tx,467,62,51),"<",false,false,20))contactPage=(index+count-1)%count;
            if(Button(new Rect(tx+70,467,62,51),">",false,false,20))contactPage=(index+1)%count;
            if(Button(new Rect(tx+143,467,Mathf.Min(170,tw-143),51),"CUE SHOT",false,false,14))PlayTape(record,Mathf.Max(0,all[index].time-2.6f));
            float slot=Mathf.Min(145,(tw-16)/3);
            if(!string.IsNullOrEmpty(all[index].ranges)&&Button(new Rect(tx,529,slot,54),"INSPECT IN 3D",true,false,14))OpenStudy(index);
            if(Button(new Rect(tx+slot+8,529,slot,54),"EXPORT STILL",false,false,13))ExportPrint(all[index]);
            if(Button(new Rect(tx+slot*2+16,529,slot,54),"EXPORT LOOP",false,false,13))ExportLoop(all[index]);
            if(Time.unscaledTime<exportUntil)Label(tx,587,tw,25,exportMessage,14,amber,true);
        }
        Rule(l,h-121,r-l,rule);Label(l,h-106,340,50,record.score.ToString("0000")+"  POINTS",33,paper);
        Label(l,h-62,420,26,record.coverage+" COVERAGE  /  "+(record.score-record.coverage-record.bonus)+" MARKS  /  "+record.bonus+" EDIT",13,amber,true);
        if(Button(new Rect(r-570,h-92,170,58),"REPLAY TAPE",false,false,15))PlayTape(record);
        if(Button(new Rect(r-390,h-92,156,58),"TO DESK",false,false,15))Desk();
        if(Button(new Rect(r-224,h-92,224,58),record.excerpt?"NEGATIVE FILE   >":demonstration?"YOUR TURN   >":"ANOTHER TAKE   >",true,false,16)){if(record.excerpt){room=Room.Negatives;galleryIndex=record.plate;}else StartRoll();}
    }
}
