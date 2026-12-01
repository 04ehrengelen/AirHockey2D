using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Automatically launches the bundled hand tracker executable in standalone builds
/// and terminates it when the game exits.
/// </summary>
public static class PythonTrackerLauncher
{
    private static Process trackerProcess;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        if (Application.isEditor)
            return;

        Application.quitting += StopTracker;
        StartTracker();
    }

    private static void StartTracker()
    {
        if (trackerProcess != null && !trackerProcess.HasExited)
            return;

        string trackerPath = Path.Combine(
            Application.streamingAssetsPath,
            "HandTracker",
            "HandTracker.exe"
        );

        if (!File.Exists(trackerPath))
        {
            Debug.LogWarning("hand_tracker.exe tidak ditemukan di: " + trackerPath);
            return;
        }

        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = trackerPath,
                WorkingDirectory = Path.GetDirectoryName(trackerPath),
                UseShellExecute = false,
                CreateNoWindow = true
            };

            trackerProcess = Process.Start(startInfo);
            Debug.Log("Hand tracker dijalankan otomatis.");
        }
        catch (Exception e)
        {
            Debug.LogError("Gagal menjalankan hand_tracker.exe: " + e.Message);
        }
    }

    private static void StopTracker()
    {
        if (trackerProcess == null)
            return;

        try
        {
            if (!trackerProcess.HasExited)
            {
                trackerProcess.Kill();
                trackerProcess.WaitForExit(1000);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Gagal menghentikan hand_tracker.exe: " + e.Message);
        }
        finally
        {
            trackerProcess.Dispose();
            trackerProcess = null;
        }
    }
}
