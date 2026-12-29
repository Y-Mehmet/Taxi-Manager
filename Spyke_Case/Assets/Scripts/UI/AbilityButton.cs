using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class AbilityButton : MonoBehaviour
{
    [SerializeField] AbilityType abilityType;
    [SerializeField] TextMeshProUGUI costText, abilityNameText;
    [SerializeField] Image abilityIconImage;
    Button button;
    Image symbol;
    Transform badge, plate;
    TMP_Text count;
    bool dirty=true, locked, available, video, selected;
    int stock=-1, cost, level;
    bool canPay;
    public AbilityType Kind => abilityType;
    public bool NeedsVideo => video && !canPay;
    public bool CanTeach => button && button.isActiveAndEnabled && button.interactable && !locked && (canPay || video) &&
        NorthPole.Data!=null && (NorthPole.Data.rushBoostHints & (1<<(int)abilityType))==0;

    public static void Learned(AbilityType type){
        var d=NorthPole.Data;
        if(d==null)return;
        int mask=1<<(int)type;
        if((d.rushBoostHints&mask)!=0)return;
        d.rushBoostHints|=mask;
        NorthPole.Save();
    }
    void Awake(){
        button=GetComponent<Button>();
        RushTouch.Attach(button);
        button.onClick.AddListener(HandleButtonClick);
    }
    void Start()=>ResetState();
    void OnEnable()=>dirty=true;
    public void ResetState(){
        if(!button)return;
        badge=transform.Find("countImage");
        count=badge?badge.GetComponentInChildren<TMP_Text>(true):null;
        plate=transform.Find("Cost plate");
        var icon=transform.Find("Tool symbol");
        symbol=icon?icon.GetComponent<Image>():abilityIconImage;
        if(!abilityNameText)abilityNameText=transform.Find("abilityNameText")?.GetComponent<TextMeshProUGUI>();
        dirty=true;
        LateUpdate();
    }
    void LateUpdate(){
        var am=AbilityManager.Instance;
        var unlock=AbilityUnlockManager.Instance;
        if(!am || !unlock || NorthPole.Data==null){button.interactable=false;dirty=true;return;}
        bool isLocked=!unlock.IsAbilityUnlocked(abilityType);
        int at=unlock.GetAbilityUnlockLevel(abilityType)+1;
        bool ready=!isLocked && am.IsAbilityAvailable(abilityType);
        int qty=NorthPole.Stock(abilityType), price=NorthPole.Cost(abilityType);
        bool pay=qty>0 || NorthPole.Gold>=price;
        bool ad=ready && !pay && GameManager.Instance && GameManager.Instance.CurrentInvoice!=null &&
            !GameManager.Instance.CurrentInvoice.usedVideo && SnowShop.Available("boost");
        bool active=(abilityType==AbilityType.RemoveWagons && am.LassoSelecting) ||
            (abilityType==AbilityType.UniversalPathfinding && am.FlightSelecting);
        if(!dirty && locked==isLocked && level==at && ready==available && qty==stock && cost==price && pay==canPay && ad==video && active==selected)return;
        dirty=false;locked=isLocked;level=at;available=ready;stock=qty;cost=price;canPay=pay;video=ad;selected=active;
        button.interactable=!locked && (selected || (available && (pay || ad)));
        if(badge)badge.gameObject.SetActive(!locked && qty>0);
        if(count)count.text=qty.ToString();
        if(abilityNameText)abilityNameText.gameObject.SetActive(!locked);
        if(symbol){
            symbol.enabled=true;
            symbol.sprite=locked?YuleUI.SpriteFor("Lock"):WinterIcons.Get(abilityType switch{
                AbilityType.AddNewStop=>"AddPark",AbilityType.UniversalPathfinding=>"Flasher",
                AbilityType.RemoveWagons=>"Tow",_=>"Shuffle"});
            symbol.preserveAspect=true;
            symbol.rectTransform.anchoredPosition=new Vector2(0,locked?0:21);
            symbol.rectTransform.sizeDelta=Vector2.one*(locked?116:150);
            symbol.color=locked||available?Color.white:new Color(.6f,.64f,.75f,.7f);
        }
        if(button.targetGraphic)button.targetGraphic.color=selected?new Color(.4f,1,.78f):Color.white;
        string label=locked?"Level "+level:selected?"Cancel":
            !available && abilityType==AbilityType.AddNewStop?"MAX":qty>0?"":price.ToString();
        if(costText){costText.text=label;costText.color=locked||pay||ad?Color.white:new Color(1,.48f,.4f);}
        if(plate)plate.gameObject.SetActive(label!="");
    }
    private void HandleButtonClick(){
        var am=AbilityManager.Instance;
        if(!am || !AbilityUnlockManager.Instance || !AbilityUnlockManager.Instance.IsAbilityUnlocked(abilityType))return;
        if((abilityType==AbilityType.RemoveWagons && am.LassoSelecting) ||
           (abilityType==AbilityType.UniversalPathfinding && am.FlightSelecting)){
            am.CancelAbilityMode();return;
        }
        if(!am.IsAbilityAvailable(abilityType))return;
        int price=NorthPole.Stock(abilityType)>0?0:NorthPole.Cost(abilityType);
        if(price>NorthPole.Gold){
            if(GameManager.Instance)SnowShop.FreeBoost(this,abilityType,()=>dirty=true);
            return;
        }
        if(abilityType==AbilityType.RemoveWagons){am.ExecuteAbilityDirect(abilityType);return;}
        if(abilityType==AbilityType.UniversalPathfinding){am.SelectPaidFlight();return;}
        am.CancelAbilityMode();
        if(!NorthPole.Use(abilityType))return;
        if(price>0){
            GameManager.Instance?.CurrentInvoice?.OnBoosterUsed(price);
            if(CoinAnimationManager.Instance)CoinAnimationManager.Instance.ShowCoinSpendWithShake(price,transform.position);
        }
        if(AbilityUsageTracker.Instance)AbilityUsageTracker.Instance.OnAbilityUsed(abilityType);
        am.ExecuteAbilityDirect(abilityType);
        Learned(abilityType);
    }
}
