using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class LevelUpPanel : MonoBehaviour
{

    RectTransform report;
    void OnDisable(){if(report)Destroy(report.gameObject);}
    public void Show(int stars,int earnings,int completedLevelIndex=-1){
        int level=completedLevelIndex>=0?completedLevelIndex:ResourceManager.Instance.CurrentLevel;
        if(report)Destroy(report.gameObject);
        report=WinterResult.Show(this,level,stars,earnings,GameManager.Instance.CurrentInvoice,
            ()=>SceneManager.Instance.LoadSpecificLevel(level),
            ()=>SnowShop.AfterWin(level+1,()=>SceneManager.Instance.LoadMainMenu()));
    }
}
