using UnityEngine;
using UnityEngine.UI;
using GridSystem;
using GridSystem.Data;
using static YuleUI;

public class SleighGuide : MonoBehaviour {
    RectTransform area, shine;
    Image banner;
    Text copy;
    float idle, scan, intro;
    string tipKey,tip;
    int occupied=-1;
    PassengerGroup hint;
    int level, taps;
    bool first, snowOffered;
    Camera lens;
    static SleighGuide current;
    void Start(){
        current=this;
        area=Rect(transform,"Sleigh guide",0,0,720,1280);
        area.localScale=Vector3.one*(((RectTransform)transform).rect.width/720);
        banner=Pic(area,"Night",0,0,588,78);
        copy=Label(banner.transform,"",0,2,27,550,76);
        shine=Rect(area,"Hint stars",0,0,0,0);
        for(int i=0;i<6;i++)Pic(shine,"Star",0,0,27,27);
        banner.enabled=false;shine.gameObject.SetActive(false);
        lens=Camera.main;
        level=ResourceManager.Instance.CurrentLevel+1;
        first=level==1 && NorthPole.Data!=null && !NorthPole.Data.isTutorialShown;
        var spawn=Object.FindFirstObjectByType<LevelSpawner>();
        if(spawn && spawn.levelToSpawn){
            var l=spawn.levelToSpawn;
            if(l.conveyorPassengers?.Count>0 && !PlayerPrefs.HasKey("Rush.Belt")){tipKey="Rush.Belt";tip="Tap a moving sleigh at an open lane";}
            else if(l.underpasses?.Count>0 && !PlayerPrefs.HasKey("Rush.Tunnel")){tipKey="Rush.Tunnel";tip="Clear the tunnel exit for the next sleigh";}
        }
        InputManager.OnPassengerGroupTapped+=Tapped;
    }
    void OnDestroy(){ InputManager.OnPassengerGroupTapped-=Tapped;if(current==this)current=null; }
    void Tapped(PassengerGroup g){idle=0;scan=0;hint=null;taps++;}
    Vector2 Point(Vector3 p){
        var v=Shader.GetGlobalVector("_WinterLayout");
        if(p.z>1.6f){float t=Mathf.SmoothStep(0,1,(p.z-1.6f)/.74f);p.x*=1-t*v.z;p.z-=Mathf.Max(0,p.z-v.w)*v.y;}
        Vector3 pos=lens.WorldToViewportPoint(p)-new Vector3(.5f,.5f,0);
        var parent=(RectTransform)transform;
        return new Vector2(pos.x*720,pos.y*720*parent.rect.height/parent.rect.width);
    }
    bool Open(PassengerGroup g){
        if(!g || g.Moving || g.GroupSize<=0 || g.onConveyorBelt || g.moveDirection==Vector2Int.zero || StopManager.Instance.GetOccupiedStops().ContainsValue(g))return false;
        var grid=PassengerGrid.Instance;
        if(grid.GetOccupant(g.gridPos)!=g)return false;
        for(var p=g.gridPos+g.moveDirection;;p+=g.moveDirection){
            var cell=grid.GetCell(p.x,p.y);
            if(cell==null || cell.cellType==GridCellType.Blocked || cell.cellType==GridCellType.Empty)return false;
            var other=grid.GetOccupant(p);
            if(other && other!=g)return false;
            if(cell.cellType==GridCellType.Walkable||cell.cellType==GridCellType.Stop)return true;
        }
    }
    PassengerGroup Choose(){
        PassengerGroup best=null;
        int max=int.MinValue;
        foreach(var g in Object.FindObjectsByType<PassengerGroup>(FindObjectsSortMode.None)){
            if(!Open(g)||WinterCover.Hidden(g))continue;
            foreach(var w in WagonManager.Instance.GetActiveWagons()){
                if(!w || w.IsFull || w.wagonColor!=g.groupColor)continue;
                int score=w.GetCurrentCheckpointIndex();
                if(first && taps==0 && g.gridPos==new Vector2Int(3,6))score=int.MaxValue;
                if(score>max){best=g;max=score;}
            }
        }
        return best;
    }
    void LateUpdate(){
        if(!area || !lens || !GameManager.Instance || !StopManager.Instance || !PassengerGrid.Instance || !WagonManager.Instance)return;
        bool playing=GameManager.Instance.CurrentState==GameManager.GameState.Playing && Time.timeScale>0;
        idle+=playing?Time.deltaTime:0;
        intro+=playing?Time.deltaTime:0;
        if(level==15 && playing && intro>.3f && !snowOffered && !PlayerPrefs.HasKey("Rush.SnowLesson")){
            snowOffered=true;
            WinterLesson.ShowSnow(GetComponentInParent<Canvas>().rootCanvas);
            return;
        }
        var stops=StopManager.Instance;
        bool room=false;
        for(int i=0;i<stops.AllStops.Count;i++)
            if(stops.AllStops[i] && stops.AllStops[i].gameObject.activeInHierarchy && !stops.IsStopReserved(i) && !stops.IsStopOccupied(i)){room=true;break;}
        if(!room)idle=0;
        int now=StopManager.Instance.GetOccupiedStops().Count;
        if(occupied!=now){scan=0;occupied=now;}
        bool lasso=AbilityManager.Instance && AbilityManager.Instance.LassoSelecting;
        bool show=playing && room && (first||idle>=Mathf.Lerp(12f,23f,Mathf.Clamp01((level-1)/99f))) && !lasso && intro>.6f;
        if(!show){hint=null;scan=0;}
        else if((scan-=Time.deltaTime)<=0){scan=.65f;hint=Choose();}
        bool visible=show && hint && Open(hint) && !WinterCover.Hidden(hint);
        shine.gameObject.SetActive(visible);
        if(visible){
            var pos=hint.transform.position;
            shine.anchoredPosition=Point(pos+Vector3.up*.33f);
            for(int i=0;i<6;i++){
                float t=i*1.0472f+Time.time*.86f;
                var star=(RectTransform)shine.GetChild(i);
                star.anchoredPosition=new Vector2(Mathf.Cos(t)*58,Mathf.Sin(t)*52);
                star.localScale=Vector3.one*(.68f+.34f*Mathf.Sin(Time.time*5+i*2));
            }
        }
        string msg="";
        if(playing && intro>.6f){
            if(lasso)msg="Tap a parked sleigh to pull it back";
            else if(first)msg=!room?"Watch matching gifts fill the sleigh!":taps==0?"Tap the sparkling sleigh": "Match the next gift color";
            else if(taps==0 && intro<6){
                if(level==2)msg="Clear the path in front of the arrow";
                if(level==3)msg="Choose the color of the next gift";
                if(tip!=null)msg=tip;
            }
            else if(!room && idle>6 && idle<10)msg="Wait for a bay to open";
        }
        if(first && GameManager.Instance.CurrentState==GameManager.GameState.Won){
            first=false;NorthPole.Data.isTutorialShown=true;NorthPole.Save();
        }
        if(tip!=null && intro>3 && playing){PlayerPrefs.SetInt(tipKey,1);tip=null;}
        banner.gameObject.SetActive(msg!="");banner.enabled=true;
        banner.rectTransform.anchoredPosition=new Vector2(0,Point(new Vector3(0,0,1.9f)).y);
        copy.text=msg;
    }
    public static GameObject Cast(PassengerGroup g){
        if(!current || !current.area)return null;
        var t=Rect(current.area,"Lasso cast",0,0,0,0);
        var loop=t.gameObject.AddComponent<RushRope>();loop.Bind(current,g);
        return t.gameObject;
    }
    public class RushRope:MonoBehaviour {
        SleighGuide ui;
        PassengerGroup target;
        RectTransform[] parts=new RectTransform[54];
        float age;
        Vector2 anchor;
        public void Bind(SleighGuide owner, PassengerGroup g){
            ui=owner;target=g;
            anchor=ui.Point(g.originalPosition);
            if(g.OriginUnderpass)anchor=ui.Point(g.OriginUnderpass.transform.position);
            else if(g.fromConveyor)anchor=ui.Point(new Vector3(g.transform.position.x,0,-9.1f));
            for(int i=0;i<parts.Length;i++){
                var link=Pic(transform,null,0,0,10,10);
                link.color=i%3==0?new Color32(204,100,23,255):new Color32(255,208,94,255);
                parts[i]=link.rectTransform;
            }
        }
        void LateUpdate(){
            age+=Time.deltaTime;
            if(!target||!target.isActiveAndEnabled||age>1.3f){Destroy(gameObject);return;}
            var body=target.modelTransform.Find("Gift sleigh");
            var end=ui.Point(body?body.TransformPoint(new Vector3(0,.31f,.32f)):target.transform.position);
            if(age>.34f && Vector2.Distance(end,anchor)<55){Destroy(gameObject);return;}
            float t=Mathf.Clamp01(age/.32f),fade=Mathf.Clamp01((1.3f-age)/.23f);
            var center=Vector2.Lerp(anchor,end,t)+Vector2.up*(125*Mathf.Sin(Mathf.PI*t));
            float r=(22+55*Mathf.Sin(Mathf.PI*t))*fade;
            Vector2 last=anchor;
            for(int i=0;i<parts.Length;i++){
                float f=(i+1)/24f, angle=(i-23)*Mathf.PI/15-1.57f;
                var p=i<24?Vector2.Lerp(anchor,center-Vector2.up*r*.69f,f)+Vector2.right*(43*Mathf.Sin(f*Mathf.PI)*(1-t)):
                    center+new Vector2(Mathf.Cos(angle),.69f*Mathf.Sin(angle))*r;
                var delta=p-last;var piece=parts[i];
                piece.anchoredPosition=(p+last)*.5f;
                piece.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                piece.sizeDelta=new Vector2(delta.magnitude+2,7*fade);last=p;
            }
        }
    }
}