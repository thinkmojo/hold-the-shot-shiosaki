using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed partial class BroadcastGame {
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void ShiosakiSharePrint(string filePath);
#elif UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void ShiosakiDownloadMedia(byte[] data,int length,string name,string mime);
#endif
    string exportMessage="";float exportUntil;
    void ExportNotice(string text){exportMessage=text;exportUntil=Time.unscaledTime+4;}
    string MediaName(ShotCard card,string extension){
        return "Shiosaki-"+Year(record.era)+"-"+Mathf.RoundToInt(card.time*10).ToString("000")+"-"+(card.moment+1)+extension;
    }
    void ExportPrint(ShotCard card){
        if(card==null||!card.picture)return;
        try { SaveMedia(card.picture.EncodeToJPG(92),MediaName(card,".jpg"),"image/jpeg","Print"); }
        catch(Exception){ExportNotice("The print could not be saved");}
    }
    void SaveMedia(byte[] data,string name,string mime,string label){
#if UNITY_STANDALONE || UNITY_EDITOR
        if(testing&&!string.IsNullOrEmpty(captureDirectory)){
            File.WriteAllBytes(Path.Combine(captureDirectory,name),data);ExportNotice("Print checked");return;
        }
#endif
#if UNITY_IOS && !UNITY_EDITOR
        string path=Path.Combine(Application.temporaryCachePath,name);File.WriteAllBytes(path,data);ShiosakiSharePrint(path);
        ExportNotice(label+" ready to share");
#elif UNITY_WEBGL && !UNITY_EDITOR
        ShiosakiDownloadMedia(data,data.Length,name,mime);ExportNotice(label+" sent to downloads");
#else
        string pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        string folder=Path.Combine(string.IsNullOrEmpty(pictures)?Application.persistentDataPath:pictures,"Shiosaki Prints");
        Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,name),data);ExportNotice("Saved in Shiosaki Prints");
#endif
    }
}
