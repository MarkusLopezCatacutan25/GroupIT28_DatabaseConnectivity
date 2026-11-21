#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Dev-only helper: captures the Game view at its full resolution for manuscript figures.
public static class ManuscriptScreenshot
{
    [MenuItem("SavorPinoy/Capture Manuscript Screenshot _F12")]
    public static void Capture()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Docs/Manuscript-Figures/Screens"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "screen_" + DateTime.Now.ToString("HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(path, 1);
        Debug.Log("Manuscript screenshot saved: " + path);
    }
}
#endif
