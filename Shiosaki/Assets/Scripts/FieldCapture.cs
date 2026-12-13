using System;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class BroadcastGame {
    bool testing;
#if UNITY_STANDALONE || UNITY_EDITOR
    string captureDirectory;
    bool allFrames,bakePlates;
    int captureFrame;
    float captureStep;
    Texture2D captureBuffer;
#endif
    void PrepareTest(){
#if UNITY_STANDALONE || UNITY_EDITOR
        string[] args=Environment.GetCommandLineArgs();if(StartEndurance(args))return;
        int flag=Array.IndexOf(args,"-shiosaki-capture");if(flag<0||flag+1>=args.Length)return;
        captureDirectory=Path.GetFullPath(args[flag+1]);Directory.CreateDirectory(captureDirectory);
        allFrames=Array.IndexOf(args,"-shiosaki-movie")>=0;bakePlates=Array.IndexOf(args,"-shiosaki-plates")>=0;testing=true;
        era=Array.IndexOf(args,"-shiosaki-silver")>=0?0:1;weather=Array.IndexOf(args,"-shiosaki-fog")>=0?1:Array.IndexOf(args,"-shiosaki-rain")>=0?2:0;
        captureStep=allFrames?1f/24f:.22f;Application.runInBackground=true;
        StartCoroutine(CaptureTake());
#endif
    }
    bool TestTick()=>testing;
#if UNITY_STANDALONE || UNITY_EDITOR
    IEnumerator CaptureTake(){
        yield return null;yield return new WaitForEndOfFrame();CaptureScreen("desk.jpg");
        if(bakePlates){yield return MakeNegatives();Application.Quit(0);yield break;}
        StartRoll(true);
        int snap=0;float[] times={4.9f,12.2f,20.3f,30.3f,39.7f,45.6f,47.2f,49.3f,55.2f,62.6f,71.3f};
        while(room==Room.Field){
            Advance(captureStep);yield return new WaitForEndOfFrame();
            if(allFrames)CaptureScreen("frame-"+captureFrame++.ToString("00000")+".jpg");
            if(snap<times.Length&&t>=times[snap]){CaptureScreen("shot-"+times[snap].ToString("00.0",System.Globalization.CultureInfo.InvariantCulture)+".jpg");snap++;}
            yield return null;
        }
        yield return new WaitForEndOfFrame();CaptureScreen("contact.jpg");
        if(record==null){Debug.LogError("FIELD TEST missing contact sheet");Application.Quit(2);yield break;}
        File.WriteAllText(Path.Combine(captureDirectory,"take.json"),JsonUtility.ToJson(record,true));
        OpenStudy(Mathf.Min(1,record.cards.Length-1));yield return new WaitForEndOfFrame();CaptureScreen("study.jpg");
        int rangeCount=study==null?0:study.Count;if(study!=null){study.Orbit(48,10);yield return null;yield return new WaitForEndOfFrame();CaptureScreen("study-orbit.jpg");CloseStudy();}
        string outcome="returns="+rangeCount+" marks="+record.cards.Length+" score="+record.score+" track="+record.track.Length+" time="+t+" headline="+record.headline;
        PlayTape(record,38);yield return null;Advance(.3f);yield return new WaitForEndOfFrame();CaptureScreen("replay.jpg");
        var sample=record.track[Mathf.Min(replayIndex,record.track.Length-1)];
        bool replayOk=Mathf.Abs(x-sample.x)<8&&Mathf.Abs(fov-sample.fov)<.6f;
        room=Room.Field;SetLens(600,210,3.9f);CameraPose();float away=Measure(Subject.Bellback);
        bool ok=rangeCount>1000&&record.cards.Length>=6&&record.score>1400&&record.track.Length>250&&replayOk&&away<.01f;
        File.WriteAllText(Path.Combine(captureDirectory,"result.txt"),outcome+" replay="+replayOk+" offscreen="+away+" pass="+ok);
        Debug.Log("FIELD TEST "+outcome+" pass="+ok);Application.Quit(ok?0:3);
    }
    IEnumerator MakeNegatives(){
        era=0;weather=0;StartRoll(true);
        string[] keys={"WestMole","CraneThree","EastWater"},titles={"The west mole","Crane No. 3","East of the ferry"};
        string[] captions={"A dark back rises behind the passenger ferry. Someone circled the gills in pencil.","The photograph catches the instant before the crane gives way.","The smallest return is visible in the silver on the east water."};
        float[] times={12.2f,44.6f,62.4f},angles={10.2f,7.7f,5.0f};Subject[] subjects={Subject.Bellback,Subject.Crane,Subject.Calf};
        var list=new PlateLibrary{plates=new HarborPlate[3]};
        for(int i=0;i<list.plates.Length;i++){
            t=times[i];world.Evaluate(t);var center=world.Center(subjects[i],t);
            Vector3 aim=HarborWorld.Tower+(center-HarborWorld.Tower)*((180-HarborWorld.Tower.z)/(center.z-HarborWorld.Tower.z));
            SetLens(aim.x,aim.y,angles[i]);hold=true;CameraPose();stateDirty=true;lastExposure=-1;
            yield return new WaitForEndOfFrame();yield return null;stateDirty=true;yield return new WaitForEndOfFrame();
            var prev=RenderTexture.active;RenderTexture.active=print;var pic=new Texture2D(print.width,print.height,TextureFormat.RGB24,false);
            pic.ReadPixels(new Rect(0,0,print.width,print.height),0,0);pic.Apply(false);RenderTexture.active=prev;
            File.WriteAllBytes(Path.Combine(captureDirectory,keys[i]+".jpg"),pic.EncodeToJPG(90));Destroy(pic);
            list.plates[i]=new HarborPlate{key=keys[i],title=titles[i],caption=captions[i],time=t,x=x,y=y,fov=fov,aspect=world.camera.aspect,rotation=world.camera.transform.rotation};
        }
        File.WriteAllText(Path.Combine(captureDirectory,"Plates.json"),JsonUtility.ToJson(list,true));
        era=1;world.SetAssignment(0,seed,1);foreach(var p in list.plates){
            t=p.time;world.Evaluate(t);SetLens(p.x,p.y,p.fov);CameraPose();world.camera.transform.rotation=p.rotation;world.Reflect();stateDirty=true;
            yield return new WaitForEndOfFrame();yield return null;stateDirty=true;yield return new WaitForEndOfFrame();
            var prev=RenderTexture.active;RenderTexture.active=print;var pic=new Texture2D(print.width,print.height,TextureFormat.RGB24,false);
            pic.ReadPixels(new Rect(0,0,print.width,print.height),0,0);pic.Apply(false);RenderTexture.active=prev;
            File.WriteAllBytes(Path.Combine(captureDirectory,"Now"+p.key+".jpg"),pic.EncodeToJPG(90));Destroy(pic);
        }
        Debug.Log("ARCHIVE: baked three real camera exposures");
    }
    void CaptureScreen(string file){
        if(!captureBuffer||captureBuffer.width!=Screen.width||captureBuffer.height!=Screen.height){
            if(captureBuffer)Destroy(captureBuffer);captureBuffer=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        }
        var previous=RenderTexture.active;RenderTexture.active=null;
        captureBuffer.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);captureBuffer.Apply(false);
        File.WriteAllBytes(Path.Combine(captureDirectory,file),captureBuffer.EncodeToJPG(allFrames?89:92));
        RenderTexture.active=previous;
    }
#endif
}
