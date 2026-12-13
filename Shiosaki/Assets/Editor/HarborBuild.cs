using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class HarborBuild {
    const string ScenePath="Assets/Scenes/Harbor.unity";
    [MenuItem("Shiosaki/Rebuild harbor entry scene")]
    public static void Prepare(){
        if(!AssetDatabase.LoadAssetAtPath<HarborTuning>("Assets/Resources/FieldTuning.asset"))
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<HarborTuning>(),"Assets/Resources/FieldTuning.asset");
        if(!File.Exists(ScenePath)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Shiosaki Broadcasting").AddComponent<BroadcastGame>();EditorSceneManager.SaveScene(scene,ScenePath);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        var pipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        GraphicsSettings.defaultRenderPipeline=pipeline;
        PlayerSettings.productName="Hold the Shot";PlayerSettings.companyName="Shiosaki Field Service";PlayerSettings.bundleVersion="0.1.0";
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
        PlayerSettings.SplashScreen.show=false;PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"studio.shiosaki.holdtheshot");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,"studio.shiosaki.holdtheshot");PlayerSettings.iOS.targetOSVersionString="16.0";
        PlayerSettings.iOS.cameraUsageDescription="";PlayerSettings.iOS.microphoneUsageDescription="";
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Brand/FieldIcon.png");
        if(icon)PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
        AssetDatabase.SaveAssets();
    }
    static string Destination(string relative){
        string p=Environment.GetEnvironmentVariable("SHIOSAKI_BUILD_PATH");
        return string.IsNullOrWhiteSpace(p)?Path.GetFullPath(Path.Combine(Application.dataPath,"../../Release",relative)):p;
    }
    static void Build(BuildTarget target,string name){
        Prepare();string path=Destination(name);Directory.CreateDirectory(Path.GetDirectoryName(path));
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},target=target,locationPathName=path,options=BuildOptions.None});
        Debug.Log("SHIOSAKI BUILD "+r.summary.result+" / "+r.summary.totalSize+" bytes");
        if(r.summary.result!=BuildResult.Succeeded)throw new Exception(r.summary.result+" / "+r.summary.totalErrors+" errors");
    }
    [MenuItem("Shiosaki/Build/macOS")]public static void Mac(){Build(BuildTarget.StandaloneOSX,"macOS/Hold the Shot.app");}
    [MenuItem("Shiosaki/Build/iOS device Xcode")]public static void IOS(){PlayerSettings.iOS.sdkVersion=iOSSdkVersion.DeviceSDK;Build(BuildTarget.iOS,"iOS");}
    [MenuItem("Shiosaki/Build/iOS Simulator Xcode")]public static void Simulator(){PlayerSettings.iOS.sdkVersion=iOSSdkVersion.SimulatorSDK;PlayerSettings.iOS.simulatorSdkArchitecture=AppleMobileArchitectureSimulator.ARM64;Build(BuildTarget.iOS,"Simulator");}
    [MenuItem("Shiosaki/Build/Web")]public static void Web(){
        // The assignment reads back the viewfinder when a frame is marked. WebGL2
        // supplies synchronous readback on desktop and mobile browser event loops.
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL,new[]{GraphicsDeviceType.OpenGLES3});
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;PlayerSettings.WebGL.decompressionFallback=true;
        PlayerSettings.WebGL.template="PROJECT:FieldDesk";PlayerSettings.WebGL.nameFilesAsHashes=false;
        Build(BuildTarget.WebGL,"site/dist/play");
    }
}
