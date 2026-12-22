using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RetailBaron.EditorTools
{
    /// <summary>Batchmode Android prototype build (added in the build copy only, 2026-12-12).</summary>
    public static class PrototypeBuild
    {
        public static void BuildAndroidApk()
        {
            string output = Environment.GetEnvironmentVariable("RB_APK_OUTPUT");
            if (string.IsNullOrEmpty(output))
                output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "..", "Retail_Baron_Prototype.apk");
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Debug;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Pin target SDK (project has Auto=0): auto-resolve shells out to
            // sdkmanager --list, which fails behind this VM's proxy. API 36 is installed.
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            Debug.Log("RB_BUILD output=" + output);
            Debug.Log("RB_BUILD package=" + PlayerSettings.applicationIdentifier);
            Debug.Log("RB_BUILD scriptingBackend=" + PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android));
            Debug.Log("RB_BUILD arch=" + PlayerSettings.Android.targetArchitectures);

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
            BuildReport report = BuildPipeline.BuildPlayer(options);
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
