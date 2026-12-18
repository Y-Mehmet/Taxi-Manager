using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Optional. Called by the host only after its consent flow. No endpoint is
// bundled and no historical local playtests are transmitted.
public sealed class FlowRelay : MonoBehaviour
{
    static FlowRelay live;
    static string url;
    internal static string Endpoint => live ? url : null;
    static string QueueDir => Path.Combine(LevelFlow.Folder,"outbox");
    const int QueueLimit=250;
    bool dirty;
    UnityWebRequest active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession(){live=null;url=null;}

    public static void SetConsent(string endpoint, bool allowed)
    {
        if(live){
            live.active?.Abort();
            live.StopAllCoroutines();
            Destroy(live.gameObject);
        }
        live=null;
        url=null;
        if(!allowed){
            try {
                if(Directory.Exists(QueueDir))
                    foreach(var f in Directory.GetFiles(QueueDir,"*.payload"))File.Delete(f);
            }catch(Exception e){Debug.LogWarning("Flow outbox: "+e.GetType().Name);}
            return;
        }
        if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri) ||
            uri.Scheme!=Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new ArgumentException("An HTTPS analytics endpoint is required.");
        url=uri.AbsoluteUri;
        live=new GameObject("Cargo analytics delivery").AddComponent<FlowRelay>();
        DontDestroyOnLoad(live.gameObject);
        live.dirty=true;
        live.StartCoroutine(live.Pump());
    }

    internal static void Enqueue(LevelFlow.Attempt row)
    {
        if(!live || row==null || string.IsNullOrEmpty(url) || !Guid.TryParseExact(row.id,"N",out _))return;
        try {
            Directory.CreateDirectory(QueueDir);
            string file=Path.Combine(QueueDir,row.id+"-"+row.revision+".payload");
            var entries=new DirectoryInfo(QueueDir).GetFiles("*.payload");
            if(entries.Length>=QueueLimit){
                Array.Sort(entries,(a,b)=>a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc));
                entries[0].Delete();
            }
            File.WriteAllLines(file,new[]{url,JsonUtility.ToJson(row)});
            live.dirty=true;
        }catch(Exception e){Debug.LogWarning("Flow delivery: "+e.GetType().Name);}
    }

    string[] Files()
    {
        try {if(Directory.Exists(QueueDir))return Directory.GetFiles(QueueDir,"*.payload");}
        catch(Exception e){Debug.LogWarning("Flow outbox: "+e.GetType().Name);}
        return Array.Empty<string>();
    }

    IEnumerator Pump()
    {
        while(true){
            if(!dirty){yield return new WaitForSecondsRealtime(2f);continue;}
            dirty=false;
            foreach(var path in Files()){
                string[] lines;
                try {lines=File.ReadAllLines(path);}
                catch(Exception){continue;}
                if(lines.Length!=2 || lines[0]!=url)continue;
                using(var req=new UnityWebRequest(url,"POST")){
                    active=req;
                    req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(lines[1]));
                    req.SetRequestHeader("Content-Type","application/json");
                    req.timeout=8;
                    req.redirectLimit=0;
                    yield return req.SendWebRequest();
                    active=null;
                    if(req.result==UnityWebRequest.Result.Success || req.responseCode==400){
                        try {File.Delete(path);}
                        catch(Exception){dirty=true;}
                    }else{
                        dirty=true;
                        yield return new WaitForSecondsRealtime(60f);
                        break;
                    }
                }
                yield return null;
            }
        }
    }
}