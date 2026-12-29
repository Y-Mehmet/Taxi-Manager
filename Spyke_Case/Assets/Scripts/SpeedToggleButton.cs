using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class SpeedToggleButton : MonoBehaviour
{
    Button button;
    TMP_Text label;
    Image plate;
    Sprite steel, gold;
    RectTransform[] sparks;
    float phase, pop;

    void Awake()
    {
        button=GetComponent<Button>();
        label=GetComponentInChildren<TMP_Text>(true);
        plate=GetComponent<Image>();
    }

    void OnEnable()
    {
        MetroManager.OnSpeedMultiplierChanged+=ShowSpeed;
        button.onClick.AddListener(Toggle);
        if(MetroManager.Instance)ShowSpeed(MetroManager.Instance.PlaySpeed+"x");
    }

    void OnDisable()
    {
        MetroManager.OnSpeedMultiplierChanged-=ShowSpeed;
        button.onClick.RemoveListener(Toggle);
    }

    public void Style(Sprite normal,Sprite fast)
    {
        steel=normal; gold=fast;
        if(sparks==null){
            sparks=new RectTransform[2];
            for(int i=0;i<2;i++){
                var star=YuleUI.Pic(transform,"Star",i==0?-83:83,i==0?-26:30,35,35);
                star.raycastTarget=false;
                sparks[i]=star.rectTransform;
            }
        }
        ShowSpeed(MetroManager.Instance && MetroManager.Instance.PlaySpeed>1?"2x":"1x");
    }

    void Toggle()
    {
        if(MetroManager.Instance)MetroManager.Instance.ToggleSpeed();
    }

    void ShowSpeed(string value)
    {
        if(!label)return;
        if(label.text!=value)pop=.55f;
        label.text=value;
        if(!steel || !plate)return;
        bool fast=value=="2x";
        plate.sprite=fast?gold:steel;
        label.color=fast?new Color32(43,30,65,255):Color.white;
        label.raycastTarget=false;
    }

    void LateUpdate()
    {
        if(!label || sparks==null)return;
        var metro=MetroManager.Instance;
        bool opening=metro && metro.OpeningBoost;
        float dt=Time.timeScale>0 ? Time.unscaledDeltaTime : 0;
        phase+=dt;
        pop=Mathf.Max(0,pop-dt);
        float wave=opening?Mathf.Pow(.5f-.5f*Mathf.Cos(phase*6f),3):0;
        float bounce=Mathf.Sin(Mathf.PI*pop/.55f);
        label.rectTransform.localScale=Vector3.one*(1+.16f*wave+.21f*bounce);
        for(int i=0;i<sparks.Length;i++){
            float pulse=opening ? .83f+.32f*Mathf.Sin(phase*6f+i*Mathf.PI):bounce;
            sparks[i].localScale=Vector3.one*pulse;
            sparks[i].localRotation=Quaternion.Euler(0,0,phase*75f*(i==0?1:-1));
        }
    }
}