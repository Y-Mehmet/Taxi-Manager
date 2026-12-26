#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ScreenshotCapture
{
    [MenuItem("Tools/Capture App Store Screenshot %#s")]
    public static void Capture()
    {
        string folder = Path.Combine(Application.dataPath, "../Screenshots");
        Directory.CreateDirectory(folder);

        string filePath = Path.Combine(folder, $"ss_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        ScreenCapture.CaptureScreenshot(filePath, 2); // 2x çözünürlük çarpanı
        Debug.Log("SS kaydedildi: " + filePath);
    }
}
#endif
