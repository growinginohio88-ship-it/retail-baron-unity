using System;
using System.IO;
using UnityEngine;

namespace RetailBaron.Core
{
    /// <summary>
    /// Captures managed startup failures even when Android does not display a crash dialog.
    /// The file is written under Application.persistentDataPath and survives app restarts.
    /// Native crashes that happen before the Unity runtime starts still require logcat.
    /// </summary>
    internal static class StartupDiagnostics
    {
        static readonly object Gate = new object();
        static bool _installed;
        static string _logPath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (_installed) return;
            _installed = true;
            try
            {
                _logPath = Path.Combine(Application.persistentDataPath, "RetailBaron-startup.log");
                if (File.Exists(_logPath) && new FileInfo(_logPath).Length > 256 * 1024)
                    File.Delete(_logPath);
            }
            catch { }
            Application.logMessageReceivedThreaded += OnLog;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            Write("BOOT",
                "version=" + Application.version +
                " unity=" + Application.unityVersion +
                " platform=" + Application.platform +
                " device=" + SystemInfo.deviceModel +
                " os=" + SystemInfo.operatingSystem +
                " graphics=" + SystemInfo.graphicsDeviceType + "/" + SystemInfo.graphicsDeviceName +
                " memoryMB=" + SystemInfo.systemMemorySize +
                " gpuMemoryMB=" + SystemInfo.graphicsMemorySize);
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            Write(type.ToString(), condition + (string.IsNullOrEmpty(stackTrace) ? "" : "\n" + stackTrace));
        }

        static void OnUnhandledException(object sender, UnhandledExceptionEventArgs args)
        {
            Write("UNHANDLED", args.ExceptionObject != null ? args.ExceptionObject.ToString() : "Unknown unhandled exception");
        }

        static void Write(string category, string message)
        {
            try
            {
                lock (Gate)
                {
                    if (string.IsNullOrEmpty(_logPath)) return;
                    File.AppendAllText(_logPath, DateTime.UtcNow.ToString("O") + " [" + category + "] " + message + Environment.NewLine);
                }
            }
            catch
            {
                // Diagnostics must never prevent the game from starting.
            }
        }
    }
}