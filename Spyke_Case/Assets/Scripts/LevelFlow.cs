using System;
using System.IO;
using UnityEngine;

// One installation, no device identifiers. No network calls. The last snapshot
// survives mobile process eviction; a background/resume pair is not an exit.
[DefaultExecutionOrder(450)]
public sealed class LevelFlow : MonoBehaviour
{
    [Serializable] public sealed class Attempt
    {
        public string id, install, session, version, build, outcome, source;
        public long started, updated;
        public int level, attempt, winsBefore, total, remaining, missed, deliveries, crashes;
        public bool shieldEarned, shieldUsed; public int taps, column, row, speedChanges, pauses, stalls, revision;
        public float active, firstTap=-1, longestGap, startSpeed, endSpeed;
    }

    [Serializable] sealed class Counters { public int attempts, wins; }
    static string session, install;
    static bool recovered;
    static LevelFlow current;
    const string Campaign="aurora100-v2";
    public static string Folder => Path.Combine(Application.persistentDataPath,
        Application.isEditor ? "FlowPlaytest" : "Flow", "winter100-v1");
    static string Pending => Path.Combine(Folder,"pending.json");
    static string Ledger => Path.Combine(Folder,"attempts.jsonl");
    static string Counts(int level) => Path.Combine(Folder,Campaign+"-level-"+level+".json");
    static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    Attempt a;
    string relayAtStart;
    Counters counts;
    bool paused, stalled, won;
    float gap, nextSave;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        current=null;
        recovered=false;
        session=Guid.NewGuid().ToString("N");
        install=null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Recover()
    {
        if(recovered)return;
        try {
            if(File.Exists(Pending)){
                Attempt old=null;
                try {old=JsonUtility.FromJson<Attempt>(File.ReadAllText(Pending));}
                catch(ArgumentException e){Warn(e);}
                if(old!=null && !string.IsNullOrEmpty(old.id)){
                    if(old.outcome=="playing" || old.outcome=="background" || old.outcome=="loading"){
                        old.outcome="interrupted";
                        old.revision++;
                    }
                    Append(old);
                }
                File.Delete(Pending);
            }
            recovered=true;
        }catch(Exception e){Warn(e);}
    }

    static void Warn(Exception e) => Debug.LogWarning("Level analytics: "+e.GetType().Name);
    static void Store(string path, string json)
    {
        string tmp=path+".tmp";
        File.WriteAllText(tmp,json);
        if(File.Exists(path)){
            try {File.Replace(tmp,path,null);}
            catch(PlatformNotSupportedException){File.Copy(tmp,path,true);File.Delete(tmp);}
        }
        else File.Move(tmp,path);
    }

    static void Append(Attempt item)
    {
        const int limit=4*1024*1024;
        if(File.Exists(Ledger) && new FileInfo(Ledger).Length>=limit){
            string prior=Path.Combine(Folder,"previous.jsonl");
            if(File.Exists(prior))File.Delete(prior);
            File.Move(Ledger,prior);
        }
        File.AppendAllText(Ledger,JsonUtility.ToJson(item)+"\n");
    }

    void Start()
    {
        try {
            Recover();
            if(!recovered || !ResourceManager.Instance)return;
            var spawner=FindFirstObjectByType<LevelSpawner>();
            if(!spawner || !spawner.levelToSpawn)return;
            int level=ResourceManager.Instance.CurrentLevel+1;
            if(spawner.levelToSpawn.name!="Level_"+level)return;
            Directory.CreateDirectory(Folder);
            string key=Path.Combine(Folder,"installation.txt");
            if(install==null){
                install=File.Exists(key)?File.ReadAllText(key):Guid.NewGuid().ToString("N");
                if(!File.Exists(key))Store(key,install);
            }
            try {if(File.Exists(Counts(level)))counts=JsonUtility.FromJson<Counters>(File.ReadAllText(Counts(level)));}
            catch(ArgumentException e){Warn(e);}
            if(counts==null)counts=new Counters();
            int size=spawner.levelToSpawn.wagons.Count;
            a=new Attempt { id=Guid.NewGuid().ToString("N"),install=install,session=session,
                version=Campaign,build=Application.version,level=level,started=Now,
                total=size,remaining=size,source="none",winsBefore=counts.wins };
            current=this;
            relayAtStart=FlowRelay.Endpoint;
            InputManager.OnPassengerGroupTapped+=Tapped;
            Snapshot("loading");
        }catch(Exception e){Warn(e);enabled=false;}
    }

    void Begin()
    {
        if(a.attempt!=0)return;
        a.attempt=++counts.attempts;
        a.startSpeed=a.endSpeed=MetroManager.Instance?MetroManager.Instance.PlaySpeed:1;
        a.started=Now;
        SaveCounts();
        Snapshot("playing");
        SendIfAllowed();
    }

    void SaveCounts()
    {
        try {Store(Counts(a.level),JsonUtility.ToJson(counts));}
        catch(Exception e){Warn(e);}
    }

    void Tapped(PassengerGroup g)
    {
        if(a==null || !g || paused || Time.timeScale<=0)return;
        Begin();
        if(a.taps++==0)a.firstTap=a.active;
        a.source=g.onConveyorBelt?"belt":g.OriginUnderpass?"tunnel":"grid";
        a.column=g.onConveyorBelt?0:g.gridPos.x;
        a.row=g.onConveyorBelt?0:g.gridPos.y;
    }

    void ReadProgress()
    {
        if(WagonManager.Instance){
            int left=WagonManager.Instance.ActiveCount;
            if(left<a.remaining){gap=0;stalled=false;}
            a.remaining=left;
        }
        if(UberManager.Instance){
            var rival=UberManager.Instance;
            a.missed=rival.MissedGifts;
            a.shieldEarned=rival.ShieldReady || rival.ShieldUsed;
            a.shieldUsed=rival.ShieldUsed;
        }
        var inv=GameManager.Instance?GameManager.Instance.CurrentInvoice:null;
        if(inv!=null){a.crashes=inv.crashCount;a.deliveries=inv.completedPassengers;}
        if(a.attempt>0 && MetroManager.Instance){
            a.endSpeed=MetroManager.Instance.PlaySpeed;
            a.speedChanges=MetroManager.Instance.ManualSpeedChanges;
        }
    }

    void LateUpdate()
    {
        // BoardingManager updates the invoice after it removes the final gift.
        if(won){Finish("win");won=false;return;}
        if(a==null || paused || Time.timeScale<=0)return;
        Begin();
        float dt=Time.unscaledDeltaTime;
        a.active+=dt; gap+=dt;
        a.longestGap=Mathf.Max(gap,a.longestGap);
        if(!stalled && gap>=20f){stalled=true;a.stalls++;}
        if(WagonManager.Instance && a.remaining!=WagonManager.Instance.ActiveCount ||
           MetroManager.Instance && (a.endSpeed!=MetroManager.Instance.PlaySpeed || a.speedChanges!=MetroManager.Instance.ManualSpeedChanges))ReadProgress();
        if(a.active>=nextSave)Snapshot("playing");
    }

    void Snapshot(string state)
    {
        if(a==null)return;
        ReadProgress();
        a.updated=Now;a.outcome=state;a.revision++;
        nextSave=a.active+5;
        try {Store(Pending,JsonUtility.ToJson(a));}
        catch(Exception e){Warn(e);}
    }

    public static void End(string reason)
    {
        if(!current)return;
        if(reason=="win")current.won=true;
        else current.Finish(reason);
    }

    void SendIfAllowed()
    {
        if(!string.IsNullOrEmpty(relayAtStart) && relayAtStart==FlowRelay.Endpoint)
            FlowRelay.Enqueue(a);
    }

    void Finish(string reason)
    {
        if(a==null)return;
        if(won)reason="win";
        if(reason=="win"){counts.wins++;SaveCounts();}
        Snapshot(reason);
        SendIfAllowed();
        try {Append(a);File.Delete(Pending);}
        catch(Exception e){Warn(e);}
        a=null;
        if(current==this)current=null;
    }

    void OnApplicationPause(bool value)
    {
        if(paused==value)return;
        paused=value;
        if(a==null)return;
        if(value)a.pauses++;
        Snapshot(value?"background":a.attempt==0?"loading":"playing");
        if(a.attempt>0)SendIfAllowed();
    }
    void OnApplicationQuit()=>Finish("quit");
    void OnDestroy()
    {
        InputManager.OnPassengerGroupTapped-=Tapped;
        Finish("scene_exit");
    }
}