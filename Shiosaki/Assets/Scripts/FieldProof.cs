#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class BroadcastGame {
    IEnumerator TestCases(){
        var results=new List<string>();bool ok=plates.Length==3;
        room=Room.Negatives;yield return null;yield return new WaitForEndOfFrame();CaptureScreen("negatives.jpg");
        for(int i=0;i<plates.Length;i++){
            VisitPlate(i,true);var p=plates[i];
            yield return null;yield return new WaitForEndOfFrame();CaptureScreen("registration-start-"+i+".jpg");
            float initial=registry;
            while(t<p.time-.16f){
                float dt=.12f;t+=dt;world.Evaluate(t);var u=Incident.Ease(p.time-4.8f,p.time-.32f,t);
                float nx=Mathf.Lerp(p.x+38,p.x,u),ny=Mathf.Lerp(p.y+9,p.y,u),nf=Mathf.Lerp(p.fov*1.38f,p.fov,u);
                SetLens(nx,ny,nf);hold=true;CameraPose();ReadRegister();FrameScore(dt);track.Add(CaptureLens());
                yield return null;
            }
            yield return new WaitForEndOfFrame();CaptureScreen("registration-aligned-"+i+".jpg");Mark();
            bool passed=registered&&cards.Count>0&&registry>.83f;ok&=passed;
            results.Add("plate="+i+" registered="+registered+" alignment="+registry+" shots="+cards.Count+" passed="+passed);
            t=rollEnd;Finish();yield return null;yield return new WaitForEndOfFrame();CaptureScreen("registration-filed-"+i+".jpg");
            VisitPlate(i,false);yield return new WaitForEndOfFrame();CaptureScreen("enter-print-"+i+".jpg");Advance(.14f);
            ok&=era==0&&room==Room.Field&&t>p.time;
        }
        // Compare the bridge response at one instant, then restore exactly the same branch.
        era=1;StartRoll(true);t=47;world.Evaluate(t);Vector3 normal=world.Center(Subject.Ferry,t);
        world.RelayAt(20);world.Evaluate(t);Vector3 turned=world.Center(Subject.Ferry,t);
        world.RelayAt(-1);world.Evaluate(t);float restored=Vector3.Distance(normal,world.Center(Subject.Ferry,t));
        bool branch=Vector3.Distance(turned,normal)>15&&restored<.001f;ok&=branch;results.Add("ferry displacement="+Vector3.Distance(normal,turned)+"m restored error="+restored+" branch="+branch);
        era=0;StartRoll();SetLens(-217,40,18.2f);LensClick(1);bool turret=shutter>.9f&&Mathf.Approximately(fov,9.6f);ok&=turret;results.Add("turret="+turret);
        era=2;StartRoll(true);Vector3 start=CameraStation();t=58;world.Evaluate(t);float baseline=Vector3.Distance(start,CameraStation());ok&=baseline>40;results.Add("launch baseline="+baseline+"m");
        for(int i=0;i<dispatches.Length;i++){
            SendToDesk(i);demonstration=true;
            while(room==Room.Field){Advance(.22f);yield return null;}
            int filed=CountFiled(dispatches[i],record.cards);
            bool complete=record.dispatch==i+1&&filed==3&&record.era==dispatches[i].camera&&record.weather==dispatches[i].conditions;
            ok&=complete;results.Add("dispatch="+(i+1)+" requested="+filed+"/3 relay="+record.relayed+" passed="+complete);
        }
        room=Room.Dispatches;yield return null;yield return new WaitForEndOfFrame();CaptureScreen("assignment-book.jpg");
        results.Add("PASS="+ok);File.WriteAllLines(Path.Combine(captureDirectory,"case-results.txt"),results);
        Debug.Log("FIELD CASE TEST "+ok);Application.Quit(ok?0:4);
    }
}
#endif
