using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class HarborPreview : EditorWindow {
    const string HarborScene="Assets/Scenes/Harbor.unity";
    static readonly string[] cameras={"1946 · 16 mm","1976 · Super 8 launch","1986 · field tape"};
    static readonly int[] formats={0,2,1};
    static readonly string[] skies={"Last light","Sea fog","Crosswind"};
    static readonly string[] subjects={"Station operator","Bellback","Birds","Ferry","Ribbon Ray","Crane No. 3","Calf","Two subjects"};
    [SerializeField] int cameraIndex=2,weatherIndex,subjectIndex;
    [SerializeField] float seconds=20,fieldOfView=7.8f;
    [SerializeField] bool signal;
    BroadcastGame game;
    [SerializeField] bool waiting;
    double nextPaint;
    bool tuningOpen;Vector2 scroll;UnityEditor.Editor tuningInspector;
    string notice="";
    [MenuItem("Shiosaki/Harbor preview")]
    public static void Open(){
        var window=GetWindow<HarborPreview>("Harbor preview");window.minSize=new Vector2(410,475);
    }
    void OnEnable(){EditorApplication.update+=Poll;}
    void OnDisable(){EditorApplication.update-=Poll;if(game&&game.EditorPreviewActive)game.EndEditorPreview();if(tuningInspector)DestroyImmediate(tuningInspector);}
    void Poll(){
        if(!EditorApplication.isPlaying){game=null;return;}
        if(!game)game=FindAnyObjectByType<BroadcastGame>();
        if(waiting&&game){waiting=false;Begin();}
        if(game&&game.EditorPreviewActive&&EditorApplication.timeSinceStartup>=nextPaint){nextPaint=EditorApplication.timeSinceStartup+.08;Repaint();}
    }
    void Begin(){
        if(game&&game.BeginEditorPreview()){notice="";Apply();}
        else notice="Return to the station desk to open a preview while a take is in progress.";
    }
    void Enter(){
        if(EditorApplication.isPlaying){Begin();return;}
        if(EditorSceneManager.GetActiveScene().path!=HarborScene){
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(HarborScene);
        }
        waiting=true;EditorApplication.EnterPlaymode();
    }
    void Apply(){
        if(!game||!game.EditorPreviewActive||HarborArray.Busy)return;
        game.PoseEditorPreview(formats[cameraIndex],weatherIndex,seconds,subjectIndex-1,fieldOfView,signal);
        EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();
    }
    void OnGUI(){
        using(var area=new EditorGUILayout.ScrollViewScope(scroll)){
            scroll=area.scrollPosition;DrawControls();
        }
    }
    void DrawControls(){
        EditorGUILayout.Space(8);EditorGUILayout.LabelField("Shiosaki harbor preview",EditorStyles.boldLabel);
        if(!game||!game.EditorPreviewActive){
            EditorGUILayout.HelpBox("Scrub the incident, change cameras and compare two ferry routes in a live harbor scene.",MessageType.Info);
            using(new EditorGUI.DisabledScope(waiting||EditorApplication.isCompiling))
                if(GUILayout.Button(waiting?"Opening the harbor…":EditorApplication.isPlaying?"Open preview at the station":"Open harbor in Play Mode",GUILayout.Height(32)))Enter();
            if(!string.IsNullOrEmpty(notice))EditorGUILayout.HelpBox(notice,MessageType.None);
            return;
        }
        Rect screen=GUILayoutUtility.GetRect(40,Mathf.Clamp(position.width*.47f,180,340),GUILayout.ExpandWidth(true));EditorGUI.DrawRect(screen,new Color(.035f,.06f,.064f));
        if(game.EditorNegative){
            float width=Mathf.Min(screen.width,screen.height*game.EditorGateAspect),height=width/game.EditorGateAspect;
            var crop=new Rect(screen.center.x-width/2,screen.center.y-height/2,width,height);
            GUI.DrawTextureWithTexCoords(crop,game.EditorNegative,game.EditorGateRect,false);
        }
        if(HarborArray.Busy){EditorGUILayout.HelpBox("Exposing 27 calibrated camera positions…",MessageType.Info);return;}
        EditorGUILayout.Space(5);
        EditorGUI.BeginChangeCheck();
        cameraIndex=EditorGUILayout.Popup("Camera",cameraIndex,cameras);
        weatherIndex=EditorGUILayout.Popup("Weather",weatherIndex,skies);
        subjectIndex=EditorGUILayout.Popup("Frame",subjectIndex,subjects);
        using(new EditorGUI.DisabledScope(subjectIndex==0))fieldOfView=EditorGUILayout.Slider("Vertical field of view",fieldOfView,1.9f,22);
        seconds=EditorGUILayout.Slider("Incident seconds",seconds,0,76);
        signal=EditorGUILayout.Toggle("Relay the flag at 20 s",signal);
        bool changed=EditorGUI.EndChangeCheck();
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button("First call")){seconds=12.8f;changed=true;}
            if(GUILayout.Button("Flag")){seconds=20.3f;changed=true;}
            if(GUILayout.Button("Crane")){seconds=46.5f;changed=true;}
            if(GUILayout.Button("Third call")){seconds=62.6f;changed=true;}
        }
        if(changed)Apply();
        EditorGUILayout.Space(6);
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button("Locate tuning asset"))Selection.activeObject=AssetDatabase.LoadAssetAtPath<HarborTuning>("Assets/Resources/FieldTuning.asset");
            using(new EditorGUI.DisabledScope(!game.EditorPreviewReady))
                if(GUILayout.Button("Save gate JPEG"))SavePrint();
            if(GUILayout.Button("Return to desk")){game.EndEditorPreview();Repaint();}
        }
        using(new EditorGUI.DisabledScope(!game.EditorPreviewReady||HarborArray.Busy)){
            if(GUILayout.Button(HarborArray.Busy?"Exposing the camera array…":"Export 27 calibrated views")){
                string directory=EditorUtility.OpenFolderPanel("Choose a parent folder for the camera array","","");
                if(!string.IsNullOrEmpty(directory))HarborArray.Start(game,directory);
            }
        }
        tuningOpen=EditorGUILayout.Foldout(tuningOpen,"Harbor tuning",true);
        if(tuningOpen){
            var asset=AssetDatabase.LoadAssetAtPath<HarborTuning>("Assets/Resources/FieldTuning.asset");
            UnityEditor.Editor.CreateCachedEditor(asset,null,ref tuningInspector);
            EditorGUI.BeginChangeCheck();tuningInspector.OnInspectorGUI();
            if(EditorGUI.EndChangeCheck())Apply();
        }
    }
    void SavePrint(){
        string path=EditorUtility.SaveFilePanel("Save the camera gate","","Shiosaki-"+cameras[cameraIndex].Substring(0,4)+"-"+seconds.ToString("0.0")+".jpg","jpg");
        if(string.IsNullOrEmpty(path))return;
        byte[] bytes=game.DevelopEditorPrint();if(bytes!=null)File.WriteAllBytes(path,bytes);
    }
}
