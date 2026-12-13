#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class BroadcastGame {
    string sourceTape;
    IEnumerator FilmStudy(){
        record=JsonUtility.FromJson<TapeRecord>(File.ReadAllText(sourceTape));demonstration=true;
        if(record?.cards==null||record.cards.Length<2){Debug.LogError("Study capture needs a filed take.");Application.Quit(2);yield break;}
        int selection=Array.FindIndex(record.cards,c=>c.moment==1);OpenStudy(Mathf.Max(0,selection));spinning=false;world.Live(false);
        yield return null;
        for(int i=0;i<144;i++){
            float u=i/143f;float eased=Mathf.SmoothStep(0,1,u),prev=Mathf.SmoothStep(0,1,Mathf.Max(0,i-1)/143f);
            study.Orbit((eased-prev)*66,(eased-prev)*12);yield return new WaitForEndOfFrame();
            CaptureScreen("study-"+i.ToString("00000")+".jpg");yield return null;
        }
        File.WriteAllText(Path.Combine(captureDirectory,"study.txt"),"144 rendered frames at 24 fps. "+study.Count+" returned surfaces.");Application.Quit();
    }
}
#endif
