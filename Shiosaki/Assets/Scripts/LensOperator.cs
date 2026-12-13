using UnityEngine;

public sealed partial class BroadcastGame {
    Vector2 pointer; bool dragging; int touchId=-1, demoMarked; float pinch, gyroX,gyroY,turretInput;
    void FingerReset(){dragging=false;touchId=-1;pinch=0;turretInput=0;}
    void Operate(float dt){
        float oldX=x,oldY=y; float metersPerPixel=2*1210*Mathf.Tan(fov*Mathf.Deg2Rad*.5f)/Mathf.Max(Screen.height,1);
        float dx=(Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.A)?1:0);
        float dy=(Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.DownArrow)||Input.GetKey(KeyCode.S)?1:0);
        float pace=45+fov*9.5f;desiredX+=dx*dt*pace;desiredY+=dy*dt*pace*.72f;
        hold=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||braceLatch;
        float wheel=Input.mouseScrollDelta.y;if(Mathf.Abs(wheel)>.001f)Zoom(Mathf.Pow(.89f,Mathf.Clamp(wheel,-4,4)));
        if(Input.GetKey(KeyCode.Equals)||Input.GetKey(KeyCode.KeypadPlus)||Input.GetKey(KeyCode.E))Zoom(Mathf.Exp(-dt*1.2f));
        if(Input.GetKey(KeyCode.Minus)||Input.GetKey(KeyCode.KeypadMinus)||Input.GetKey(KeyCode.Q))Zoom(Mathf.Exp(dt*1.2f));
        if(Input.GetKeyDown(KeyCode.B))braceLatch=!braceLatch;
        if(Input.touchCount>1){
            Touch a=Input.GetTouch(0),b=Input.GetTouch(1);float dist=Vector2.Distance(a.position,b.position);
            if(pinch>1&&dist>1)Zoom(pinch/dist);pinch=dist;dragging=false;touchId=-1;
        }else if(Input.touchCount==1){
            Touch a=Input.GetTouch(0);
            if(a.phase==TouchPhase.Began){touchId=CanPan(a.position)?a.fingerId:-1;pointer=a.position;}
            if(pinch>0){pointer=a.position;touchId=CanPan(a.position)?a.fingerId:-1;pinch=0;}
            if(touchId==a.fingerId&&a.phase==TouchPhase.Moved){Vector2 d=a.position-pointer;Pan(d,metersPerPixel);pointer=a.position;}
            if(a.phase==TouchPhase.Ended||a.phase==TouchPhase.Canceled)touchId=-1;
        }else {
            pinch=0;
            Vector2 p=Input.mousePosition;
            if(Input.GetMouseButtonDown(0)){dragging=CanPan(p);pointer=p;}
            if(Input.GetMouseButton(0)&&dragging){Pan(p-pointer,metersPerPixel);pointer=p;}
            if(Input.GetMouseButtonUp(0))dragging=false;
        }
        if(gyro&&SystemInfo.supportsGyroscope){
            var r=Input.gyro.rotationRateUnbiased;gyroX=Mathf.Clamp(r.y,-1.8f,1.8f);gyroY=Mathf.Clamp(r.x,-1.8f,1.8f);
            desiredX+=gyroX*dt*135;desiredY-=gyroY*dt*82;
        }
        desiredX=Mathf.Clamp(desiredX,-570,610);desiredY=Mathf.Clamp(desiredY,-37,235);
        float smooth=1-Mathf.Exp(-dt*(era==0?10.4f:14));
        x=Mathf.Lerp(x,desiredX,smooth);y=Mathf.Lerp(y,desiredY,smooth);
        float priorFov=fov;fov=Mathf.Lerp(fov,desiredFov,1-Mathf.Exp(-dt*8));
        speed=Mathf.Lerp(speed,new Vector2(x-oldX,y-oldY).magnitude/Mathf.Max(dt,.001f),1-Mathf.Exp(-dt*7));
        focus=Mathf.Lerp(focus,Mathf.Clamp01(Mathf.Abs(fov-priorFov)/Mathf.Max(dt,.001f)*.025f),1-Mathf.Exp(-dt*6));
    }
    void Pan(Vector2 d,float scale){desiredX-=d.x*scale;desiredY-=d.y*scale;}
    bool CanPan(Vector2 p){Vector2 n=ScreenToDesk(p);return n.y>75&&n.y<DeskHeight-102;}
    void Zoom(float factor){
        if(era==0){turretInput+=Mathf.Log(factor);if(Mathf.Abs(turretInput)>.09f&&shutter<.05f){LensClick(turretInput<0?1:-1);turretInput=0;}return;}
        desiredFov=Mathf.Clamp(desiredFov*factor,era==2?4.15f:world.tuning.tapeTelephotoDegrees,era==2?18.7f:world.tuning.tapeWideDegrees);
    }
    void LensClick(int direction){
        if(era==0){
            float next=direction>0?(desiredFov>10?9.6f:4.6f):(desiredFov<9?9.6f:18.2f);
            if(Mathf.Abs(desiredFov-next)>.1f){desiredFov=next;fov=next;shutter=1;focus=.5f;}return;
        }
        float target=direction>0?1.9f:20.7f;
        foreach(float f in lensStops){if(direction>0&&f<desiredFov-.45f){target=f;break;}if(direction<0&&f>desiredFov+.45f)target=f;}
        desiredFov=Mathf.Clamp(target,era==2?4.15f:world.tuning.tapeTelephotoDegrees,era==2?18.7f:world.tuning.tapeWideDegrees);
    }
    void Director(float dt){
        Subject s;float angle;
        if(t<6.4f){s=Subject.Birds;angle=7.6f;}
        else if(t<16.7f){s=Subject.Bellback;angle=9.4f;}
        else if(t<23.4f){s=Subject.Ferry;angle=5.1f;}
        else if(t<34.4f){s=Subject.Ray;angle=7.9f;}
        else if(t<41.6f){s=Subject.Pair;angle=10.1f;}
        else if(t<51.7f){s=Subject.Crane;angle=7.9f;}
        else if(t<56.5f){s=Subject.Ferry;angle=5.7f;}
        else if(t<65.4f){s=Subject.Calf;angle=4.65f;}
        else {s=Subject.Pair;angle=9.7f;}
        var p=world.Center(s,t);Vector3 eye=CameraStation();float d=(180-eye.z)/(p.z-eye.z);
        desiredX=eye.x+(p.x-eye.x)*d;desiredY=eye.y+(p.y-eye.y)*d;
        desiredFov=angle*1.24f;float smooth=1-Mathf.Exp(-dt*2.1f);
        float ox=x;x=Mathf.Lerp(x,desiredX,smooth);y=Mathf.Lerp(y,desiredY,smooth);fov=Mathf.Lerp(fov,desiredFov,smooth);
        speed=Mathf.Abs(x-ox)/Mathf.Max(.001f,dt);hold=true;focus=Mathf.Clamp01(speed/370)*.44f;
    }
    readonly float[] demoBeats={5.3f,12.8f,20.3f,30.3f,39.7f,47.2f,54.7f,62.55f,71.4f};
    void DirectorMark(){if(demoMarked<demoBeats.Length&&t>=demoBeats[demoMarked]){Mark();demoMarked++;}}
}
