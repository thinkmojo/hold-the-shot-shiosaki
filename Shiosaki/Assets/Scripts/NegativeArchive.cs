using System;
using UnityEngine;

[Serializable] internal class HarborPlate {
    public string key,title,caption;
    public float time,x,y,fov,aspect,negativeFov;
    public Quaternion rotation;
    [NonSerialized] public Texture2D image;
}
[Serializable] internal class PlateLibrary {public HarborPlate[] plates;}

public sealed partial class BroadcastGame {
    HarborPlate[] plates=Array.Empty<HarborPlate>();
    int plateIndex=-1,galleryIndex;bool matching,registered,printRaised;
    float rollStart,rollEnd=Incident.Duration,registry,shutter,editBonus;
    string editName="";
    void LoadPlates(){
        var json=Resources.Load<TextAsset>("Archive/Plates");if(!json)return;
        var lib=JsonUtility.FromJson<PlateLibrary>(json.text);if(lib==null||lib.plates==null)return;
        plates=lib.plates;foreach(var p in plates)p.image=Resources.Load<Texture2D>("Archive/"+p.key);
    }
    void VisitPlate(int idx,bool compare){
        if(idx<0||idx>=plates.Length)return;var p=plates[idx];
        era=compare?1:0;StartRoll();matching=compare;registered=false;plateIndex=idx;galleryIndex=idx;printRaised=true;
        rollStart=compare?Mathf.Max(0,p.time-5):p.time;rollEnd=Mathf.Min(Incident.Duration,p.time+(compare?9:14));
        t=previousTime=rollStart;lastRecord=t-1.1f;cuesSent=0;
        while(cuesSent<cueTimes.Length&&cueTimes[cuesSent]<t)cuesSent++;
        world.Evaluate(t);
        SetLens(p.x+(compare?world.Span(Incident.Moments[idx==0?1:idx==1?5:7].subject,t)*.35f:0),p.y+(compare?8:0),p.fov*(compare?1.38f:1));
        CameraPose();caption=compare?"Match the recovered frame, then mark it.":"The photographed instant begins to move.";captionUntil=t+3.2f;
        lastExposure=-1;stateDirty=true;
    }
    void UpdatePlateExposure(){
        optics.SetFloat("_ShowPlate",0);optics.SetFloat("_Shutter",shutter);
        if(plateIndex<0||plateIndex>=plates.Length||room!=Room.Field||!printRaised)return;
        var p=plates[plateIndex];if(!p.image)return;
        if(!matching){
            float fade=1-Incident.Ease(rollStart+.6f,rollStart+2.8f,t);
            if(fade<=0)return;optics.SetFloat("_ShowPlate",fade);optics.SetFloat("_SplitPlate",0);
        }else{optics.SetFloat("_ShowPlate",.94f);optics.SetFloat("_SplitPlate",1);}
        optics.SetTexture("_OldPlate",p.image);
        optics.SetMatrix("_IntoPlate",Matrix4x4.Rotate(Quaternion.Inverse(p.rotation)*world.camera.transform.rotation));
        float v=Mathf.Tan(fov*Mathf.Deg2Rad*.5f),oldV=Mathf.Tan((p.negativeFov>0?p.negativeFov:p.fov)*Mathf.Deg2Rad*.5f);
        optics.SetVector("_Gates",new Vector4(v*world.camera.aspect,v,oldV*p.aspect,oldV));
    }
    void ReadRegister(){
        registry=0;if(!matching||plateIndex<0)return;
        var p=plates[plateIndex];Vector3 direction=Quaternion.Inverse(p.rotation)*world.camera.transform.forward;
        float position=new Vector2(direction.x,direction.y).magnitude/Mathf.Max(.01f,Mathf.Tan(p.fov*Mathf.Deg2Rad*.5f));
        float scale=Mathf.Abs(Mathf.Log(fov/p.fov));
        registry=Mathf.Clamp01(1f-.85f*position-scale*.95f);
    }
    bool TryRegister(){
        if(!matching||registered||registry<.72f||bestMoment<0||quality<.37f)return false;
        var p=plates[plateIndex];if(Mathf.Abs(t-p.time)>6)return false;
        int wanted=plateIndex==0?1:plateIndex==1?5:7;if(bestMoment!=wanted)return false;
        registered=true;printRaised=false;editBonus+=225;editName="REGISTERED  /  40 YEARS APART";return true;
    }
    string RegisterHint(){
        var p=plates[plateIndex];if(registered)return "REGISTERED";
        float dx=desiredX-p.x,dy=desiredY-p.y;
        if(Mathf.Abs(dx)>13)return dx>0?"PAN WEST":"PAN EAST";
        if(Mathf.Abs(dy)>9)return dy>0?"TILT DOWN":"TILT UP";
        if(fov>p.fov*1.13f)return "ZOOM IN";if(fov<p.fov*.87f)return "ZOOM OUT";
        return "HOLD & MARK";
    }
    void PairBonus(int moment){
        bool Has(int id)=>cards.Exists(c=>c.moment==id);
        if(moment==1&&Has(0)){editBonus+=80;editName="BIRDS & WAKE   +80";}
        if(moment==6&&Has(2)){editBonus+=120;editName="THE HUMAN ANGLE   +120";}
        if(moment==7&&Has(1)){editBonus+=150;editName="CALL & RESPONSE   +150";}
        if(moment==8&&Has(7)){editBonus+=90;editName="FAMILY PORTRAIT   +90";}
    }
    void Negatives(){
        float w=DeskWidth,h=DeskHeight,l=Left,r=Right;Block(new Rect(0,0,w,h),ink);Station(l,31);
        if(Button(new Rect(r-148,25,148,42),"TO DESK",false,false,14))Desk();Rule(l,79,r-l,rule);
        Label(l,99,r-l,83,"THE NEGATIVE FILE",64,paper);
        Label(l,183,r-l,58,"Three photographs from the first sighting. Choose an exposure to step inside it or find the same frame forty years later.",23,mutedText,false,TextAnchor.UpperLeft,true);
        if(plates.Length==0){Label(l,290,900,55,"The film library is loading.",27,paper);return;}
        float gap=18,pw=(r-l-gap*2)/3,ph=Mathf.Min(205,pw*.56f);
        for(int i=0;i<plates.Length;i++){
            float px=l+i*(pw+gap),py=253;var p=plates[i];bool on=i==galleryIndex;
            Rect border=new Rect(px,py,pw,ph+65);Block(border,on?paper:new Color(.12f,.15f,.15f));
            Rect image=new Rect(px+6,py+6,pw-12,ph-5);Picture(image,p.image);
            Label(px+14,py+ph+8,pw-28,35,p.title.ToUpperInvariant(),23,on?ink:paper);
            Label(px+14,py+ph+43,pw-28,20,"SHIO.46 / "+(i+1).ToString("00")+"       "+TC(p.time),12,on?ink:mutedText,true);
            if(GUI.Button(border,GUIContent.none,GUIStyle.none))galleryIndex=i;
        }
        var selected=plates[galleryIndex];Label(l,553,r-l,48,selected.caption,23,paper,false,TextAnchor.UpperLeft,true);
        Rule(l,h-106,r-l,rule);
        if(Button(new Rect(l,h-86,275,59),"ENTER PRINT  /  1946",false,false,15))VisitPlate(galleryIndex,false);
        if(Button(new Rect(l+288,h-86,337,59),"MATCH THE FRAME  /  1986",true,false,15))VisitPlate(galleryIndex,true);
    }
}
