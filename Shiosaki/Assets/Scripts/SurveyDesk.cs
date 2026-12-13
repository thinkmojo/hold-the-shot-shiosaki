using System;
using System.IO;
using UnityEngine;

public sealed partial class BroadcastGame {
    RangeSurvey rangeSurvey;SurveyViewer study;int studyIndex;
    bool allReturns,spinning,studyDrag;Vector2 studyPointer;float studyPinch;
    void OpenStudy(int idx){
        if(record==null||record.cards.Length==0)return;
        studyIndex=Mathf.Clamp(idx,0,record.cards.Length-1);allReturns=false;spinning=true;studyDrag=false;studyPinch=0;
        if(study==null)study=new SurveyViewer(transform);
        study.Show(record,studyIndex,allReturns);room=Room.Survey;sound.StopCues();
    }
    void CloseStudy(){if(study!=null)study.Close();room=Room.Contact;contactPage=studyIndex;}
    void UpdateStudy(float dt){
        if(Input.GetKeyDown(KeyCode.Escape)){CloseStudy();return;}
        float dx=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
        float dy=(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0);
        if(dx!=0||dy!=0){spinning=false;study.Orbit(dx*dt*42,dy*dt*33);}
        if(Input.touchCount==2){
            float p=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);
            if(studyPinch>2&&p>2)study.Zoom(studyPinch/p);studyPinch=p;studyDrag=false;
        }else{
            studyPinch=0;Vector2 mouse=Input.mousePosition;var ui=ScreenToDesk(mouse);
            if(Input.GetMouseButtonDown(0)){studyDrag=ui.y>100&&ui.y<DeskHeight-106;studyPointer=mouse;if(studyDrag)spinning=false;}
            if(Input.GetMouseButton(0)&&studyDrag){Vector2 d=(mouse-studyPointer)/Mathf.Max(1,Screen.height);study.Orbit(-d.x*157,d.y*99);studyPointer=mouse;}
            if(Input.GetMouseButtonUp(0))studyDrag=false;
        }
        if(Mathf.Abs(Input.mouseScrollDelta.y)>.001f)study.Zoom(Mathf.Pow(.9f,Input.mouseScrollDelta.y));
        if(spinning)study.Orbit(dt*5.8f,0);
    }
    void ExportStudy(){
        if(study==null||study.Count==0)return;
        string name=allReturns?"Shiosaki-"+Year(record.era)+"-complete-survey.ply":MediaName(record.cards[studyIndex],".ply");
        try{SaveMedia(study.PointFile(Year(record.era)),name,"application/octet-stream","Survey");}
        catch(Exception){ExportNotice("The survey could not be saved");}
    }
    void SurveyRoom(){
        float l=Left,r=Right,w=DeskWidth,h=DeskHeight;Block(new Rect(0,0,w,h),ink);
        Picture(new Rect(0,0,w,h),study.Image,ScaleMode.ScaleToFit);
        Block(new Rect(0,0,w,83),new Color(.026f,.049f,.055f,.96f));Station(l,20);
        Label(l,53,420,23,"DEPTH STUDY   /   SHIOSAKI ARCHIVE",13,mutedText,true);
        Label(w*.5f-180,23,360,37,study.Count.ToString("N0")+" SURFACE RETURNS",16,amber,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(r-333,17,150,48),"EXPORT PLY",false,false,14))ExportStudy();
        if(Time.unscaledTime<exportUntil)Label(l,93,430,28,exportMessage,15,amber,true);
        if(Button(new Rect(r-172,17,172,48),"CONTACT SHEET",false,false,14))CloseStudy();
        var c=record.cards[studyIndex];float by=h-92-Foot;
        Block(new Rect(0,by-9,w,h-by+9),new Color(.025f,.046f,.051f,.96f));Rule(l,by-9,r-l,rule);
        Label(l,by,435,43,allReturns?"COMBINED COVERAGE":Incident.Moments[c.moment].slug.ToUpperInvariant(),28,paper);
        Label(l,by+49,450,30,"DRAG TO ORBIT   /   PINCH OR SCROLL TO ZOOM",12,mutedText,true);
        float sx=r-655;
        if(Button(new Rect(sx,by+8,62,53),"<",false,false,20)){allReturns=false;studyIndex=(studyIndex+record.cards.Length-1)%record.cards.Length;study.Show(record,studyIndex,false);}
        if(Button(new Rect(sx+70,by+8,62,53),">",false,false,20)){allReturns=false;studyIndex=(studyIndex+1)%record.cards.Length;study.Show(record,studyIndex,false);}
        if(Button(new Rect(sx+151,by+8,173,53),spinning?"ORBIT   ON":"ORBIT   OFF",false,spinning,14))spinning=!spinning;
        if(Button(new Rect(sx+337,by+8,212,53),allReturns?"ALL FRAMES":"COMBINE FRAMES",false,allReturns,14)){allReturns=!allReturns;study.Show(record,studyIndex,allReturns);}
        Label(r-89,by+12,89,43,TC(c.time),18,paper,true,TextAnchor.MiddleRight);
    }
    static string TapePath(int id)=>Path.Combine(Application.persistentDataPath,"field-tape-"+id+".json");
    void WriteTape(TapeRecord r,string json){
        string path=TapePath(r.era),temp=path+".next";Directory.CreateDirectory(Application.persistentDataPath);
        File.WriteAllText(temp,json);if(File.Exists(path)){string backup=path+".previous";if(File.Exists(backup))File.Delete(backup);File.Move(path,backup);}
        File.Move(temp,path);
    }
}
