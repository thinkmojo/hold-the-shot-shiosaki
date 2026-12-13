using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Expose a narrow three-row light field and its calibrated, Z-up camera transforms.</summary>
public sealed class HarborArray {
    const int Columns=9, Rows=3, Width=768;
    static HarborArray active;
    public static bool Busy=>active!=null;
    readonly BroadcastGame game;
    readonly string root,working;
    readonly Action<bool,string> complete;
    readonly Vector3 origin,aim,right;
    readonly Quaternion rotation;
    readonly float aspect,verticalFov;
    readonly int height;
    readonly List<string> frames=new List<string>();
    readonly List<string> training=new List<string>(),validation=new List<string>(),test=new List<string>();
    int index;
    bool exposed;
    double deadline;

    HarborArray(BroadcastGame game,string parent,Action<bool,string> complete){
        this.game=game;this.complete=complete;
        var camera=game.EditorFieldCamera;origin=camera.transform.position;rotation=camera.transform.rotation;
        aim=game.EditorAimPlanePoint();right=Vector3.ProjectOnPlane(camera.transform.right,Vector3.up).normalized;
        aspect=camera.aspect;verticalFov=camera.fieldOfView;height=Mathf.RoundToInt(Width/aspect);
        root=Path.Combine(parent,"Shiosaki-array-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture));
        working=root+"-"+Guid.NewGuid().ToString("N")+".partial";
        Directory.CreateDirectory(Path.Combine(working,"images"));deadline=EditorApplication.timeSinceStartup+120;
    }
    public static void Start(BroadcastGame game,string parent,Action<bool,string> done=null){
        if(Busy||!game||!game.EditorPreviewActive){done?.Invoke(false,"Open a harbor preview first");return;}
        try{
            active=new HarborArray(game,parent,done);
            EditorApplication.update+=active.Step;
        }catch(Exception error){done?.Invoke(false,error.Message);Debug.LogException(error);}
    }
    void Step(){
        try{
            if(!EditorApplication.isPlaying||!game||!game.EditorPreviewActive)throw new InvalidOperationException("The preview closed during the capture.");
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("The camera did not expose its next view.");
            if(!exposed){
                float lateral=(index%Columns-4)*10;
                float elevation=(index/Columns)*10;
                Vector3 position=origin+right*lateral+Vector3.up*elevation;
                game.PoseEditorArray(position,Quaternion.LookRotation(aim-position,Vector3.up));
                exposed=true;EditorApplication.QueuePlayerLoopUpdate();return;
            }
            if(!game.EditorPreviewReady)return;
            string path="images/view-"+index.ToString("D2",CultureInfo.InvariantCulture)+".png";
            File.WriteAllBytes(Path.Combine(working,path),game.ReadEditorArrayImage(Width,height));
            var pose=game.EditorFieldCamera.transform;
            frames.Add("{\"file_path\":\""+path+"\",\"transform_matrix\":"+Matrix(pose)+"}");
            // Interior holdouts have measured neighbours on either side.
            var split=index==12||index==14?test:index==3||index==23?validation:training;
            split.Add("\""+path+"\"");
            index++;exposed=false;
            if(index==Rows*Columns){WriteManifest();Directory.Move(working,root);Finish(true,root);}
        }catch(Exception error){Debug.LogException(error);Finish(false,error.Message);}
    }
    static string N(float n)=>n.ToString("R",CultureInfo.InvariantCulture);
    static Vector3 ZUp(Vector3 p)=>new Vector3(p.x,p.z,p.y);
    static string Matrix(Transform transform){
        Vector3 x=ZUp(transform.right),y=ZUp(transform.up),z=-ZUp(transform.forward),p=ZUp(transform.position);
        var rows=new string[4];
        for(int i=0;i<3;i++)rows[i]="["+N(x[i])+","+N(y[i])+","+N(z[i])+","+N(p[i])+"]";
        rows[3]="[0,0,0,1]";return "["+string.Join(",",rows)+"]";
    }
    void WriteManifest(){
        float tan=Mathf.Tan(verticalFov*Mathf.Deg2Rad*.5f);
        var content="{\n\"camera_model\":\"OPENCV\",\"w\":"+Width+",\"h\":"+height+
            ",\"fl_x\":"+N(Width/(2f*aspect*tan))+",\"fl_y\":"+N(height/(2f*tan))+
            ",\"cx\":"+N(Width*.5f)+",\"cy\":"+N(height*.5f)+",\"k1\":0,\"k2\":0,\"p1\":0,\"p2\":0,\n"+
            "\"camera_angle_x\":"+N(2*Mathf.Atan(aspect*tan))+",\"camera_angle_y\":"+N(verticalFov*Mathf.Deg2Rad)+",\n"+
            "\"train_filenames\":["+string.Join(",",training)+"],\n\"val_filenames\":["+string.Join(",",validation)+"],\n"+
            "\"test_filenames\":["+string.Join(",",test)+"],\n\"frames\":[\n"+string.Join(",\n",frames)+"\n]}";
        File.WriteAllText(Path.Combine(working,"transforms.json"),content);
        File.WriteAllText(Path.Combine(working,"Capture.txt"),
            "Shiosaki harbor camera array\n"+game.EditorIncidentYear+" / "+N(game.EditorIncidentTime)+" s / incident seed "+game.EditorIncidentSeed+
            " / flag relayed "+game.EditorFlagRelayed+"\n27 ungraded RGB observations of one frozen simulated instant. "+
            "Nine lateral stations at 10 m intervals on each of three rows, with 10 m vertical separation. "+
            "Image paths and pinhole intrinsics are in transforms.json. Distances are metres. "+
            "Camera-to-world matrices use a right-handed, Z-up world and OpenGL camera axes (+X right, +Y up, -Z forward). "+
            "The split contains 23 training, 2 validation and 2 held-out test cameras.\n");
    }
    void Finish(bool ok,string message){
        EditorApplication.update-=Step;active=null;
        if(game&&game.EditorPreviewActive)game.PoseEditorArray(origin,rotation);
        if(!ok&&Directory.Exists(working)){
            try{Directory.Delete(working,true);}catch(IOException error){Debug.LogWarning(error.Message);}
        }
        Debug.Log("SHIOSAKI ARRAY "+message);
        if(complete!=null)complete(ok,message);
        else if(ok)EditorUtility.RevealInFinder(root);
        else EditorUtility.DisplayDialog("Camera array",message,"Close");
    }
}
