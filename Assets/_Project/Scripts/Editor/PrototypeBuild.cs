using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace RetailBaron.EditorTools
{
    /// <summary>Batchmode Android prototype build (added in the build copy only, 2026-12-12).</summary>
    public static class PrototypeBuild
    {
        public static void BuildAndroidApk()
        {
            string output = Environment.GetEnvironmentVariable("RB_APK_OUTPUT");
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-rbApkOutput") { output = args[i + 1]; break; }
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            if (string.IsNullOrEmpty(output))
                output = Path.Combine(projectRoot, "..", "Retail_Baron_Prototype.apk");
            if (!Path.IsPathRooted(output)) output = Path.Combine(projectRoot, output);
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Debug;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            // Use the broadly supported GLES 3 path for the first stable Android release.
            // The previous automatic setting preferred Vulkan, which had not been device-tested.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Pin target SDK to API 36 when available; fall back to highest installed.
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;

            // Optional preserved debug keystore from environment (never hardcode secrets in repo).
            string ksPath = Environment.GetEnvironmentVariable("RB_KEYSTORE_PATH");
            if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("RB_KEYSTORE_PASS") ?? "";
                PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("RB_KEY_ALIAS") ?? "androiddebugkey";
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("RB_KEY_PASS") ?? "";
                Debug.Log("RB_BUILD customKeystore=enabled alias=" + PlayerSettings.Android.keyaliasName);
            }
            else Debug.LogWarning("RB_BUILD no RB_KEYSTORE_PATH: this APK gets the machine's own debug key and will NOT install over earlier builds.");
            Debug.Log("RB_BUILD output=" + output);
            Debug.Log("RB_BUILD package=" + PlayerSettings.applicationIdentifier);
            Debug.Log("RB_BUILD scriptingBackend=" + PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android));
            Debug.Log("RB_BUILD arch=" + PlayerSettings.Android.targetArchitectures);
            Debug.Log("RB_BUILD androidEntry=" + PlayerSettings.Android.applicationEntry);
            Debug.Log("RB_BUILD graphics=" + string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)));

            // 2026-12-17 revamp: no Development flag (smaller, faster), still the Debug
            // build type so the APK stays debug-signed and installable without a keystore.
            PlayerSettings.stripEngineCode = true;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Store.unity" },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                // The signing key belongs to the machine that builds, never to the
                // project: leave no path, alias or password behind in ProjectSettings.
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
                AssetDatabase.SaveAssets();
            }
            try
            {
                string csv = Environment.GetEnvironmentVariable("RB_PACKED_CSV");
                if (!string.IsNullOrEmpty(csv))
                {
                    var lines = new System.Collections.Generic.List<string> { "packedSize,assetPath" };
                    foreach (var pa in report.packedAssets)
                        foreach (var c in pa.contents)
                            lines.Add(c.packedSize + "," + c.sourceAssetPath);
                    File.WriteAllLines(csv, lines);
                    Debug.Log("RB_BUILD packedAssets written to " + csv);
                }
            }
            catch (Exception ex) { Debug.LogWarning("RB_BUILD packedAssets dump failed: " + ex.Message); }
            Debug.Log("RB_BUILD result=" + report.summary.result
                + " size=" + report.summary.totalSize
                + " time=" + report.summary.totalTime
                + " errors=" + report.summary.totalErrors
                + " warnings=" + report.summary.totalWarnings);
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
