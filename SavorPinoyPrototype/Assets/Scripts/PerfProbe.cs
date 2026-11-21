using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// Activity 10: writes measurement evidence to perf-log.txt next to the Windows exe.
// Logs system info, startup time, average frame time per scene (every 5 s),
// memory (process working set, like Task Manager), save duration and errors.
// Runs only in the packaged Windows build; does nothing in the editor or on Android.
public sealed class PerfProbe : MonoBehaviour
{
    static PerfProbe instance;
    static string path;
    int frames; float window; float worst; int saves;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if (instance) return;
        try { path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "perf-log.txt"); } catch { path = null; return; }
        var go = new GameObject("PerfProbe"); DontDestroyOnLoad(go); instance = go.AddComponent<PerfProbe>();
        double startup = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds;
        Write("=== SavorPinoy " + Application.version + " session " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Write("OS: " + SystemInfo.operatingSystem);
        Write("CPU: " + SystemInfo.processorType + " (" + SystemInfo.processorCount + " logical processors)");
        Write("RAM: " + SystemInfo.systemMemorySize + " MB");
        Write("GPU: " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsMemorySize + " MB)");
        Write("Screen: " + Screen.width + "x" + Screen.height + " @" + Screen.currentResolution.refreshRateRatio.value.ToString("0") + " Hz");
        Write("STARTUP launch to first scene ready: " + startup.ToString("0.00") + " s (" + SceneManager.GetActiveScene().name + ")");
        Write("SETTINGS loaded volume=" + PlayerPrefs.GetFloat("SavorPinoy.Volume", 1).ToString("0.00") + " brightness=" + PlayerPrefs.GetFloat("SavorPinoy.Brightness", 1).ToString("0.00"));
        Write("MEMORY at start: " + Mem());
        SceneManager.sceneLoaded += (s, m) => { instance.Flush(); Write("SCENE " + s.name + " | " + Mem()); };
        Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Error || type == LogType.Exception) Write("ERROR " + type + ": " + (msg.Length > 200 ? msg.Substring(0, 200) : msg)); };
        Application.quitting += () => { instance.Flush(); Write("QUIT clean after " + instance.saves + " save(s) | " + Mem()); };
#endif
    }

    public static void Save(double seconds, string state)
    {
        if (path == null || !instance) return;
        instance.saves++;
        Write("SAVE #" + instance.saves + " " + state + " in " + seconds.ToString("0.00") + " s | " + Mem());
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        frames++; window += dt; if (dt > worst) worst = dt;
        if (window >= 5f) Flush();
    }

    void Flush()
    {
        if (frames == 0 || window <= 0) return;
        float ms = window * 1000f / frames;
        Write("FRAME " + SceneManager.GetActiveScene().name + " avg " + (frames / window).ToString("0.0") + " FPS / " + ms.ToString("0.00") + " ms, worst " + (worst * 1000f).ToString("0.0") + " ms over " + window.ToString("0.0") + " s");
        frames = 0; window = 0; worst = 0;
    }

    static string Mem()
    {
        long ws = 0;
        try { var p = Process.GetCurrentProcess(); p.Refresh(); ws = p.WorkingSet64; } catch { }
        return "working set " + (ws / 1048576) + " MB, Unity reserved " + (Profiler.GetTotalReservedMemoryLong() / 1048576) + " MB";
    }

    static void Write(string line)
    {
        if (path == null) return;
        try { File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + line + Environment.NewLine); } catch { }
    }
}
