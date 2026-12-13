using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Opt-in batch check for the real play-mode authoring preview.</summary>
public static class HarborPreviewCheck {
    const string Key="shiosaki.preview.check";
    static BroadcastGame game;
    static int step=-1;
    static double deadline;
    static readonly string[] Names={"press-ferry","launch-clear","launch-turned","launch-squall","tape-calf"};
    [InitializeOnLoadMethod]static void Resume(){
        if(!SessionState.GetBool(Key,false))return;
        deadline=EditorApplication.timeSinceStartup+120;EditorApplication.update-=Tick;EditorApplication.update+=Tick;
    }
    public static void Run(){
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SHIOSAKI_PREVIEW_CHECK")))throw new ArgumentException("Set SHIOSAKI_PREVIEW_CHECK to an output directory");
        EditorSceneManager.OpenScene("Assets/Scenes/Harbor.unity");
        SessionState.SetBool(Key,true);Resume();EditorApplication.EnterPlaymode();
    }
    static void Tick(){
        if(EditorApplication.timeSinceStartup>deadline){Finish(3,"Timed out waiting for a recorded gate");return;}
        if(!EditorApplication.isPlaying)return;
        if(!game){game=UnityEngine.Object.FindAnyObjectByType<BroadcastGame>();if(!game)return;}
        if(step<0){
            if(!game.BeginEditorPreview())return;
            step=0;Pose();return;
        }
        if(!game.EditorPreviewReady)return;
        var bytes=game.DevelopEditorPrint();if(bytes==null||bytes.Length<3000){Finish(4,"Empty preview");return;}
        string dir=Environment.GetEnvironmentVariable("SHIOSAKI_PREVIEW_CHECK");Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir,Names[step]+".jpg"),bytes);
        if(++step<Names.Length){Pose();return;}
        string parent=Environment.GetEnvironmentVariable("SHIOSAKI_CAMERA_ARRAY");
        if(!string.IsNullOrEmpty(parent)){
            EditorApplication.update-=Tick;
            game.PoseEditorPreview(2,0,47,4,8,false);
            EditorApplication.delayCall+=()=>HarborArray.Start(game,parent,(ok,message)=>{
                game.EndEditorPreview();Finish(ok?0:5,message);
            });
            return;
        }
        game.EndEditorPreview();Finish(0,"Verified five recorded gates and returned to the desk");
    }
    static void Pose(){
        if(step==0)game.PoseEditorPreview(0,1,20.3f,2,7,false);
        else if(step==4)game.PoseEditorPreview(1,0,62.6f,5,5,true);
        else game.PoseEditorPreview(2,step==3?2:0,47,4,8,step>=2);
        EditorApplication.QueuePlayerLoopUpdate();
    }
    public static void ExportPackage(){
        string output=Environment.GetEnvironmentVariable("SHIOSAKI_EDITOR_PACKAGE");
        if(string.IsNullOrEmpty(output))throw new ArgumentException("Set SHIOSAKI_EDITOR_PACKAGE to an output path");
        AssetDatabase.ExportPackage(new[]{"Assets/Editor/HarborPreview.cs","Assets/Editor/HarborPreviewCheck.cs","Assets/Editor/HarborArray.cs","Assets/Scripts/EditorFieldPreview.cs"},output,ExportPackageOptions.Default);
    }
    static void Finish(int code,string message){
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        Debug.Log("SHIOSAKI PREVIEW "+message);EditorApplication.Exit(code);
    }
}
