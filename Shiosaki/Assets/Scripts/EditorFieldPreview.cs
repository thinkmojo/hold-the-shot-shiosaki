#if UNITY_EDITOR
using UnityEngine;
public sealed partial class BroadcastGame {
    bool previewing;
    int previewOldEra,previewOldWeather;
    public Camera EditorFieldCamera=>world.camera;
    public float EditorIncidentTime=>t;
    public int EditorIncidentYear=>Year(era);
    public int EditorIncidentSeed=>seed;
    public bool EditorFlagRelayed=>relayTime>=0&&relayTime<=t;
    public Vector3 EditorAimPlanePoint(){
        var camera=world.camera.transform;
        float distance=(180-camera.position.z)/Mathf.Max(.01f,camera.forward.z);
        return camera.position+camera.forward*distance;
    }
    public void PoseEditorArray(Vector3 position,Quaternion rotation){
        world.Live(true);world.camera.transform.SetPositionAndRotation(position,rotation);
        stateDirty=true;world.Reflect(true,0,t);
    }
    public byte[] ReadEditorArrayImage(int width,int height){
        var previous=RenderTexture.active;var resized=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
        var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
        try{
            Graphics.Blit(raw,resized);RenderTexture.active=resized;
            frame.ReadPixels(new Rect(0,0,width,height),0,0);frame.Apply(false);
            return frame.EncodeToPNG();
        }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(resized);Destroy(frame);}
    }
    public bool EditorPreviewActive=>previewing;
    public bool EditorPreviewReady=>previewing&&!stateDirty&&print&&print.IsCreated();
    public RenderTexture EditorNegative=>print;
    public Rect EditorGateRect=>Gate();
    public float EditorGateAspect=>era==0?1.37f:4f/3;
    void LateUpdate(){if(previewing&&!stateDirty)world.Live(false);}
    public bool BeginEditorPreview(){
        if(previewing)return true;
        if(testing||room!=Room.Desk)return false;
        previewOldEra=era;previewOldWeather=weather;
        testing=true;previewing=true;StartRoll(true);sound.Muted(true);
        return true;
    }
    public void PoseEditorPreview(int format,int forecast,float seconds,int subject,float verticalFov,bool signal){
        if(!previewing)return;
        era=Mathf.Clamp(format,0,2);weather=Mathf.Clamp(forecast,0,2);
        seed=world.tuning.incidentSeed+weather*137;
        world.ApplyEditorCastScale();world.SetAssignment(weather,seed,era);
        relayTime=signal?20:-1;world.RelayAt(relayTime);
        t=previousTime=Mathf.Clamp(seconds,0,Incident.Duration);world.Live(true);world.Evaluate(t);
        hold=true;focus=0;shutter=0;
        if(subject<0)Director(8);
        else{
            Vector3 point=world.Center((Subject)Mathf.Clamp(subject,0,(int)Subject.Pair),t),eye=CameraStation();
            float scale=(180-eye.z)/Mathf.Max(1,point.z-eye.z);
            SetLens(eye.x+(point.x-eye.x)*scale,eye.y+(point.y-eye.y)*scale,Mathf.Clamp(verticalFov,1.9f,22));
        }
        stateDirty=true;CameraPose();
    }
    public byte[] DevelopEditorPrint(){
        if(!EditorPreviewReady)return null;
        var shot=Still();
        try{return shot.EncodeToJPG(94);}finally{Destroy(shot);}
    }
    public void EndEditorPreview(){
        if(!previewing)return;
        previewing=false;testing=false;era=previewOldEra;weather=previewOldWeather;
        lastExposure=-1;stateDirty=true;world.Live(false);Desk();sound.Muted(muted);
    }
}
internal sealed partial class HarborWorld {
    public void ApplyEditorCastScale(){
        adult.transform.localScale=Vector3.one*(tuning.adultLengthMetres/adult.SizeMetres);
        ray.transform.localScale=Vector3.one*(tuning.rayWingspanMetres/ray.SizeMetres);
        calf.transform.localScale=Vector3.one*(tuning.calfLengthMetres/calf.SizeMetres);
    }
}
#endif
