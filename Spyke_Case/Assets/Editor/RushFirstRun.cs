using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class RushFirstRun
{
    const string Menu = "Santa Rush/Reset Player - First Run";

    [MenuItem(Menu, true)]
    static bool CanReset() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    [MenuItem(Menu)]
    public static void ResetPlayer()
    {
        if (!CanReset()) return;
        string file = Path.Combine(Application.persistentDataPath, "savegame.json");
        string backup = Path.GetFullPath("Library/SantaRushBackups/" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff"));
        Directory.CreateDirectory(backup);
        foreach (string path in new[]{file,file+".tmp"})
        {
            if (!File.Exists(path)) continue;
            string dest = Path.Combine(backup,Path.GetFileName(path));
            File.Copy(path,dest,false);
            if (!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path),File.ReadAllBytes(dest)))
                throw new IOException("Save backup verification failed");
            File.Delete(path);
        }
        foreach(string key in new[]{"Rush.Belt","Rush.Tunnel","Rush.SnowLesson","TutorialCompleted"})
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        Debug.Log("Santa Rush reset: index 0, only Level 1 available. Start from SplashScene. Backup: "+backup);
        if (SceneView.lastActiveSceneView)
            SceneView.lastActiveSceneView.ShowNotification(new GUIContent("Fresh start • Level 1 only"));
    }
}
