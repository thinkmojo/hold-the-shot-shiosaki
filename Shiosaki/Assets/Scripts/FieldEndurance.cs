#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

public sealed partial class BroadcastGame {
    bool StartEndurance(string[] args){
        int f=Array.IndexOf(args,"-shiosaki-soak");if(f<0||f+2>=args.Length)return false;
        int count;if(!int.TryParse(args[f+2],out count))return false;
        string path=Path.GetFullPath(args[f+1]);Directory.CreateDirectory(Path.GetDirectoryName(path));
        testing=true;Application.runInBackground=true;StartCoroutine(Endurance(path,Mathf.Clamp(count,1,120)));return true;
    }
    IEnumerator Endurance(string path,int runs){
        File.WriteAllText(path,"run,era,weather,real_seconds,frames,median_ms,p95_ms,p99_ms,max_ms,allocated_mib,score,marks,returns,relay\n");
        var samples=new List<float>(5200);var clock=new Stopwatch();
        yield return null;
        for(int k=0;k<runs;k++){
            era=k%2;weather=k%3;StartRoll(true);sound.Muted(true);samples.Clear();clock.Restart();
            while(room==Room.Field){float dt=Mathf.Max(.001f,Time.unscaledDeltaTime);Advance(Mathf.Min(.15f,dt));samples.Add(dt*1000f);yield return null;}
            clock.Stop();samples.Sort();
            float Mid(float p)=>samples[Mathf.Clamp(Mathf.FloorToInt(p*samples.Count),0,samples.Count-1)];
            string line=string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0},{1},{2},{3:F2},{4},{5:F2},{6:F2},{7:F2},{8:F2},{9:F1},{10},{11},{12},{13}\n",
                k+1,era==0?1946:1986,weather,clock.Elapsed.TotalSeconds,samples.Count,Mid(.5f),Mid(.95f),Mid(.99f),Mid(1),
                Profiler.GetTotalAllocatedMemoryLong()/1048576.0,record.score,record.cards.Length,
                record.cards.Length>0?Convert.FromBase64String(record.cards[0].ranges).Length/8:0,record.relayed);
            File.AppendAllText(path,line);
            if(record.cards.Length<6||!record.relayed){UnityEngine.Debug.LogError("Endurance missed expected record");Application.Quit(3);yield break;}
            OpenStudy(Mathf.Min(1,record.cards.Length-1));yield return null;study.Orbit(22,1);yield return null;CloseStudy();
            PlayTape(record,43);for(int n=0;n<14;n++){Advance(1f/30);yield return null;}
            Desk();yield return null;
        }
        File.WriteAllText(path+".complete","Completed "+runs+" real-time assignments.");Application.Quit(0);
    }
}
#endif
