using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public sealed class SantaCommerceWindow : EditorWindow
{
    enum Mode { Off, TestSuite, Live }
    const string Path = "Assets/Resources/SantaCommerce.json";
    SantaSettings data;
    Mode mode;

    [MenuItem("Santa Rush/iOS Commerce")]
    static void Open() => GetWindow<SantaCommerceWindow>("iOS Commerce").minSize = new Vector2(460,490);

    void OnEnable()
    {
        data = JsonUtility.FromJson<SantaSettings>(File.ReadAllText(Path));
        System.Enum.TryParse(data.adMode, out mode);
    }
    void OnGUI()
    {
        EditorGUILayout.LabelField("Santa Rush   /   App Store", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Public IDs only. Never paste passwords, private keys or API secrets.",MessageType.Info);
        var bundle = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);
        EditorGUILayout.LabelField("Player Settings",bundle);
        data.iosBundleId = EditorGUILayout.TextField("Registered Bundle ID",data.iosBundleId).Trim();
        data.enablePurchases = EditorGUILayout.Toggle("Enable Apple IAP",data.enablePurchases);
        data.productPrefix = EditorGUILayout.TextField("Product ID prefix",data.productPrefix).Trim();
        foreach(string key in SnowShop.Products)
            EditorGUILayout.LabelField(data.productPrefix+key,key=="remove_ads"?"Non-consumable":"Consumable");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Unity LevelPlay   /   iOS",EditorStyles.boldLabel);
        data.levelPlayAppKey = EditorGUILayout.TextField("App Key",data.levelPlayAppKey).Trim();
        data.rewardedAdUnitId = EditorGUILayout.TextField("Rewarded Ad Unit ID",data.rewardedAdUnitId).Trim();
        data.interstitialAdUnitId = EditorGUILayout.TextField("Interstitial Ad Unit ID",data.interstitialAdUnitId).Trim();
        mode = (Mode)EditorGUILayout.EnumPopup("Ads",mode);
        data.adMode = mode.ToString();
        if(!data.Matches(bundle))
            EditorGUILayout.HelpBox("Commerce is inactive until both bundle IDs match a non-template ID.",MessageType.Warning);
        if(mode == Mode.TestSuite)
            EditorGUILayout.HelpBox("LevelPlay test suite runs on a Development Build only. No gameplay ads.",MessageType.Info);
        if(mode == Mode.Live)
            EditorGUILayout.HelpBox("Live ads require completed privacy, audience and network configuration. Empty unit IDs disable that format.",MessageType.Warning);
        bool missingKey = mode != Mode.Off && string.IsNullOrEmpty(data.levelPlayAppKey);
        using(new EditorGUI.DisabledScope(missingKey))
        if(GUILayout.Button("Save settings",GUILayout.Height(32)))
        {
            if(mode==Mode.Live && !EditorUtility.DisplayDialog("Enable live ads?", "This changes the next iOS build. Check network, audience and privacy settings first.", "Enable", "Cancel"))return;
            File.WriteAllText(Path,JsonUtility.ToJson(data,true));
            AssetDatabase.ImportAsset(Path);
            ShowNotification(new GUIContent("Settings saved"));
        }
    }
}