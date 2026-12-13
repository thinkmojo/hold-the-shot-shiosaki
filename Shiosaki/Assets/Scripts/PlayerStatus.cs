using System.Runtime.InteropServices;
using UnityEngine;

public sealed partial class BroadcastGame {
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void ShiosakiStatus(string room,float t,int score,int marks,int era,int paused,float fov,float x,float y,int plate,float align,int registered);
    float nextStatus;
#endif
    void ReportPlayerState(){
#if UNITY_WEBGL && !UNITY_EDITOR
        if(Time.unscaledTime<nextStatus)return;nextStatus=Time.unscaledTime+.2f;
        bool done=(room==Room.Contact||room==Room.Replay)&&record!=null;
        ShiosakiStatus(room.ToString(),t,done?record.score:coveragePoints+markPoints+(int)editBonus,done?record.cards.Length:cards.Count,era==0?1946:1986,paused?1:0,fov,x,y,plateIndex,registry,registered?1:0);
#endif
    }
}
