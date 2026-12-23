using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace RetailBaron.EditorTools
{
    /// <summary>
    /// Local-only size-reduction pass (2026-12-18, Mark's order): ASTC 6x6 for every
    /// _Project texture on Android, sane max-size caps, Vorbis quality/load-type pass,
    /// IL2CPP stripping High + OptimizeSize codegen, strip unused mesh components,
    /// and a splash-only downscaled hero copy. Every change is logged RB_SIZE.
    /// </summary>
    public static class SizePassSetup
    {
        static readonly HashSet<string> KeepBig = new HashSet<string>
        {
            "RB_VP_Hero", "RB_VP_TownBackdrop",
            "Baron_body", "Baron_body_normal", "Baron_body_mask"
        };

        public static void ApplySizePass()
        {
            int texChanged = 0, texCapped = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                var s = imp.GetPlatformTextureSettings("Android");
                bool dirty = false;
                if (!s.overridden || s.format != TextureImporterFormat.ASTC_6x6)
                {
                    s.overridden = true;
                    s.format = TextureImporterFormat.ASTC_6x6;
                    s.compressionQuality = 100;
                    dirty = true;
                }
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                int cap = (path.Contains("/Cast282/Textures/") && !KeepBig.Contains(file)) ? 512 : 1024;
                if (s.maxTextureSize > cap && !KeepBig.Contains(file))
                {
                    s.maxTextureSize = cap;
                    dirty = true;
                    texCapped++;
                }
                if (dirty)
                {
                    imp.SetPlatformTextureSettings(s);
                    imp.SaveAndReimport();
                    texChanged++;
                }
            }
            Debug.Log($"RB_SIZE textures changed={texChanged} capped={texCapped}");

            int audChanged = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                string n = System.IO.Path.GetFileName(path);
                bool isMusic = n.Contains("MUS") || n.Contains("Loop") || n.Contains("Amb");
                var st = imp.defaultSampleSettings;
                st.compressionFormat = AudioCompressionFormat.Vorbis;
                st.quality = isMusic ? 0.6f : 0.5f;
                st.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                imp.defaultSampleSettings = st;
                imp.SaveAndReimport();
                audChanged++;
            }
            Debug.Log($"RB_SIZE audio changed={audChanged}");

            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            Debug.Log("RB_SIZE stripping=" + PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android)
                + " stripUnusedMeshComponents=" + PlayerSettings.stripUnusedMeshComponents
                + " codegen=" + PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.Android));
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            Debug.Log("RB_SIZE graphicsAPIs=" + string.Join(",", apis) + " (kept: Vulkan primary, GLES3 fallback)");

            // Splash: point androidSplashScreen at the splash-only 1080x1440 hero copy.
            string splashPath = "Assets/_Project/Art/VisualPass/RB_VP_Splash.png";
            AssetDatabase.ImportAsset(splashPath, ImportAssetOptions.ForceUpdate);
            var splashTex = AssetDatabase.LoadAssetAtPath<Texture2D>(splashPath);
            if (splashTex == null) { Debug.LogError("RB_SIZE splash texture failed to import"); EditorApplication.Exit(1); }
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var prop = so.FindProperty("androidSplashScreen");
            if (prop != null) prop.objectReferenceValue = splashTex;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("RB_SIZE splash set to " + splashPath);
            AssetDatabase.SaveAssets();
        }
    }
}
