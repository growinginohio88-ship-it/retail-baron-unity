using System.IO;
using RetailBaron.Core;
using RetailBaron.Data;
using RetailBaron.Simulation;
using RetailBaron.Store;
using RetailBaron.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RetailBaron.EditorTools
{
    /// <summary>One-click setup so the greybox slice runs right after cloning.</summary>
    public static class RetailBaronMenu
    {
        const string DataDir = "Assets/_Project/Data";
        const string SceneDir = "Assets/_Project/Scenes";

        [MenuItem("Retail Baron/1. Create Economy and Art Catalog assets")]
        public static void CreateAssets()
        {
            Directory.CreateDirectory(DataDir);
            CreateIfMissing<EconomyAsset>(DataDir + "/Economy.asset");
            CreateIfMissing<ArtCatalog>(DataDir + "/ArtCatalog.asset");
            EnsureUrpAsset();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Creates and assigns a URP pipeline asset if the project has none (the Universal 3D template normally does this).</summary>
        static void EnsureUrpAsset()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            const string dir = "Assets/_Project/Settings";
            Directory.CreateDirectory(dir);
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(dir + "/URP_Renderer.asset");
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, dir + "/URP_Renderer.asset");
            }
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(dir + "/URP_Mobile.asset");
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urp, dir + "/URP_Mobile.asset");
            }
            GraphicsSettings.defaultRenderPipeline = urp;
            int previousLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(previousLevel, false);
            Debug.Log("Retail Baron: created and assigned URP pipeline asset at " + dir);
        }

        static T CreateIfMissing<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        [MenuItem("Retail Baron/2. Build greybox Store scene")]
        public static void BuildStoreScene()
        {
            CreateAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x0B, 0x11, 0x20, 0xFF); // ink navy from the master palette
            cam.fieldOfView = 38;
            camGo.transform.position = new Vector3(0, 14, 14);
            camGo.transform.LookAt(Vector3.zero);

            var sun = new GameObject("Key Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color32(0xFF, 0xF6, 0xE5, 0xFF); // warm key, per the handoff brief
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(0xE0, 0xF2, 0xFE, 0xFF);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.62f, 0.68f);
            RenderSettings.ambientGroundColor = new Color32(0x47, 0x55, 0x69, 0xFF);

            var gameGo = new GameObject("Game");
            var loop = gameGo.AddComponent<GameLoop>();
            loop.economyAsset = AssetDatabase.LoadAssetAtPath<EconomyAsset>(DataDir + "/Economy.asset");
            var view = gameGo.AddComponent<StoreView>();
            view.game = loop;
            view.cam = cam;
            view.art = AssetDatabase.LoadAssetAtPath<ArtCatalog>(DataDir + "/ArtCatalog.asset");
            gameGo.AddComponent<DebugHud>().game = loop;

            Directory.CreateDirectory(SceneDir);
            string path = SceneDir + "/Store.unity";
            EditorSceneManager.SaveScene(scene, path);
            var scenes = EditorBuildSettings.scenes;
            bool listed = false;
            foreach (var s in scenes) if (s.path == path) listed = true;
            if (!listed)
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes) { new EditorBuildSettingsScene(path, true) };
                EditorBuildSettings.scenes = list.ToArray();
            }
            Debug.Log("Retail Baron: Store scene built at " + path + ". Press Play.");
        }

        static int _found;

        static GameObject Find(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:GameObject", new[] { "Assets/_Project/Art" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        static GameObject Take(string name)
        {
            var g = Find(name);
            if (g != null) _found++; else Debug.Log("Art not found yet: " + name);
            return g;
        }

        static readonly string[] KitPartTags = { "_Body", "_Bottom", "_Hair", "_Acc", "_Face", "_Top", "_Shoe", "_Prop" };

        static bool IsKitPart(string name)
        {
            foreach (var t in KitPartTags) if (name.Contains(t)) return true;
            return false;
        }

        [MenuItem("Retail Baron/3. Auto-fill Art Catalog from imported art")]
        public static void AutoFillArtCatalog()
        {
            CreateAssets();
            var cat = AssetDatabase.LoadAssetAtPath<ArtCatalog>(DataDir + "/ArtCatalog.asset");
            var econ = AssetDatabase.LoadAssetAtPath<EconomyAsset>(DataDir + "/Economy.asset");
            var e = econ != null ? econ.economy : EconomyDefaults.Create();

            _found = 0;

            var products = new System.Collections.Generic.List<ArtCatalog.ProductArt>();
            foreach (var p in e.products)
                products.Add(new ArtCatalog.ProductArt { productId = p.id, prefab = Take("RB_PRD_" + ArtCatalog.PascalKey(p.name)) });
            cat.products = products.ToArray();

            cat.gondolaPerDepartment = new GameObject[e.departments.Count];
            foreach (var d in e.departments)
                if (d.row >= 0 && d.row < cat.gondolaPerDepartment.Length)
                    cat.gondolaPerDepartment[d.row] = Take("RB_ENV_Gondola_" + ArtCatalog.PascalKey(d.name));

            cat.floorTilePerTier = new GameObject[e.tiers.Count];
            for (int t = 1; t <= e.tiers.Count; t++) cat.floorTilePerTier[t - 1] = Take("RB_ENV_FloorTier" + t);

            cat.register = Take("RB_ENV_CheckoutLane");
            cat.lowStockMarker = Take("RB_ENV_MarkerLowStock");
            cat.patienceGreen = Take("RB_ENV_PatienceBubbleGreen");
            cat.patienceYellow = Take("RB_ENV_PatienceBubbleYellow");
            cat.patienceRed = Take("RB_ENV_PatienceBubbleRed");
            cat.baron = Take("RB_CHR_Baron");
            cat.cashier = Take("RB_CHR_Cashier_Variant1");
            cat.stocker = Take("RB_CHR_Stocker_Variant1");
            cat.basketProp = Find("RB_CHR_PropBasketFull");

            var shoppers = new System.Collections.Generic.List<GameObject>();
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("RB_CHR_Shopper t:GameObject", new[] { "Assets/_Project/Art" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var n = Path.GetFileNameWithoutExtension(path);
                // Whole shoppers only; the modular kit parts (Body/Bottom/Hair/Acc/Face) need assembling first.
                if (IsKitPart(n)) continue;
                // Shoppers use the plain mesh; the ink-outlined LOD0 versions are kept for close-ups and the Baron.
                if (n.Contains("Outlined")) continue;
                if (seen.Contains(n)) continue; // the same file can exist in Art/ and Art/Drive/
                seen.Add(n);
                shoppers.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            }
            cat.shoppers = shoppers.ToArray();

            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            Debug.Log($"Retail Baron: Art Catalog filled ({_found} pieces found, {shoppers.Count} whole shoppers). Empty slots stay greybox.");
        }

        [MenuItem("Retail Baron/Run pacing bot (console)")]
        public static void RunPacingBot()
        {
            var e = EconomyDefaults.Create();
            var econ = AssetDatabase.LoadAssetAtPath<EconomyAsset>(DataDir + "/Economy.asset");
            if (econ != null) e = econ.economy;
            foreach (var p in new[] { PlaytestBot.Active, PlaytestBot.Casual })
            {
                var r = PlaytestBot.Run(e, p, 45, 1);
                Debug.Log($"[{p.Name}] chain: {(r.ChainMinutes.HasValue ? r.ChainMinutes.Value.ToString("0.0") + " min" : "did not finish")}, walkouts {r.Walkouts}, sold out {r.Soldouts}, rushes {r.Rushes}");
            }
        }

        [MenuItem("Retail Baron/Delete local save")]
        public static void DeleteSave() { SaveService.Delete(); Debug.Log("Retail Baron: save deleted."); }
    }
}
