using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class SantaCommerceWindow : EditorWindow
{
    const string Path = "Assets/Resources/SantaCommerce.json";
    SantaSettings data;

    [MenuItem("Santa Rush/AdMob")]
    static void Open() => GetWindow<SantaCommerceWindow>("AdMob");
    void OnEnable() { data = JsonUtility.FromJson<SantaSettings>(File.ReadAllText(Path)); }
    void OnGUI()
    {
        data.enabled = EditorGUILayout.Toggle("Enabled", data.enabled);
        data.testAds = EditorGUILayout.Toggle("Test Ads", data.testAds);
        data.iosBundleId = EditorGUILayout.TextField("iOS Bundle ID", data.iosBundleId);
        data.iosRewarded = EditorGUILayout.TextField("iOS Rewarded", data.iosRewarded);
        data.iosInterstitial = EditorGUILayout.TextField("iOS Interstitial", data.iosInterstitial);
        data.androidRewarded = EditorGUILayout.TextField("Android Rewarded", data.androidRewarded);
        data.androidInterstitial = EditorGUILayout.TextField("Android Interstitial", data.androidInterstitial);
        if (GUILayout.Button("Save settings"))
        {
            if (data.enabled && !data.testAds && !EditorUtility.DisplayDialog("Enable live ads?", "This changes the next build.", "Enable", "Cancel")) return;
            File.WriteAllText(Path, JsonUtility.ToJson(data, true));
            AssetDatabase.ImportAsset(Path);
        }
    }
}