using System.IO;
using UnityEditor;
using UnityEngine;

namespace RetailBaron.EditorTools
{
    /// <summary>
    /// Baron hero pass material tuning (2.8.2 polish iteration 3; Mark:
    /// "Baron is the only one who can slightly pass the hero budget.
    /// Make him look good. Polish, textures, shaders, light.").
    /// Every Brian/Baron material gets RB/BaronHero with per-surface
    /// parameters: velvet sheen coat/trousers, brocade waistcoat,
    /// metallic gold, felt hat, leather shoes, silk tie, strand hair,
    /// wrap-SSS skin on the 2048 atlas + authored normal/mask maps.
    /// RB-2.8.2 beta phase 1 verification (full-res polish-3 frames):
    /// detail strengths halved across velvet/brocade/gold/cotton — at
    /// phone distance the triplanar detail read as speckle/grain and
    /// the waistcoat as quilted padding rather than fabric. Sheen/rim
    /// carry the richness; detail is now a whisper.
    /// Called from CharacterImportPostprocessor (props, on FBX import)
    /// and Cast282Builder (body/hair variant materials) so reimports
    /// and rebuilds keep the hero look instead of resetting to URP Lit.
    /// </summary>
    public static class BaronHeroMaterials
    {
        public const string ShaderName = "RB/BaronHero";
        const string DetailDir = "Assets/_Project/Art/Hero/Textures/";
        const string CastTexDir =
            "Assets/_Project/Characters/Cast282/Textures/";

        static Texture2D Detail(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(DetailDir + name + ".png");

        static void Set(Material m, Color baseColor, string detail,
            float detailScale, float detailStrength, float bump,
            float smoothness, float metallic, float wrap,
            Color sheen, float sheenStrength, float rim, float envBoost)
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("[BaronHero] shader missing: " + ShaderName);
                return;
            }
            m.shader = shader;
            m.SetColor("_BaseColor", baseColor);
            m.color = baseColor;
            m.SetTexture("_BaseMap", null);
            m.SetFloat("_NormalScale", 0f);
            m.SetFloat("_UseMaskMap", 0f);
            var tex = detail == null ? null : Detail(detail);
            if (tex != null) m.SetTexture("_DetailMap", tex);
            m.SetFloat("_DetailScale", detailScale);
            m.SetFloat("_DetailStrength", detailStrength);
            m.SetFloat("_BumpStrength", bump);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Wrap", wrap);
            m.SetColor("_SheenColor", sheen);
            m.SetFloat("_SheenStrength", sheenStrength);
            m.SetFloat("_SheenPower", 3f);
            m.SetColor("_RimColor", new Color(1f, 0.78f, 0.42f));
            m.SetFloat("_RimStrength", rim);
            m.SetFloat("_EnvBoost", envBoost);
            m.SetFloat("_SSSStrength", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_SrcBlend", 1f);
            m.SetFloat("_DstBlend", 0f);
            m.SetFloat("_ZWrite", 1f);
            m.renderQueue = -1;
        }

        /// <summary>Tune a Brian prop material by its Prop* name.</summary>
        public static void ApplyProp(Material m, string propName)
        {
            // Candy-apple palette: #C1272D / bright #E03A31, gold, cream,
            // walnut; burgundy is shadow/trim only.
            if (propName.Contains("Gold"))
                Set(m, new Color(0.96f, 0.71f, 0.31f), "RB_HeroDetail_Gold",
                    8f, 0.05f, 0.004f, 0.84f, 1.0f, 0.1f,
                    new Color(1f, 0.8f, 0.45f), 0.15f, 0.35f, 1.2f);
            else if (propName.Contains("PantsRed"))
                Set(m, new Color(0.76f, 0.14f, 0.16f), "RB_HeroDetail_Velvet",
                    7f, 0.18f, 0.012f, 0.30f, 0f, 0.35f,
                    new Color(1f, 0.42f, 0.34f), 0.42f, 0.30f, 0.7f);
            else if (propName.Contains("CandyDeep")) // tailcoat velvet
                Set(m, new Color(0.72f, 0.115f, 0.14f), "RB_HeroDetail_Velvet",
                    6f, 0.18f, 0.012f, 0.28f, 0f, 0.35f,
                    new Color(1f, 0.44f, 0.35f), 0.58f, 0.34f, 0.7f);
            else if (propName.Contains("Lapels"))
                Set(m, new Color(0.44f, 0.075f, 0.115f), "RB_HeroDetail_Velvet",
                    7f, 0.18f, 0.012f, 0.30f, 0f, 0.35f,
                    new Color(0.95f, 0.38f, 0.42f), 0.5f, 0.3f, 0.7f);
            else if (propName.Contains("HatFelt"))
                Set(m, new Color(0.38f, 0.065f, 0.105f), "RB_HeroDetail_Felt",
                    9f, 0.14f, 0.008f, 0.22f, 0f, 0.4f,
                    new Color(0.9f, 0.4f, 0.42f), 0.34f, 0.38f, 0.6f);
            else if (propName.Contains("Brocade")) // waistcoat
                Set(m, new Color(0.985f, 0.935f, 0.825f), "RB_HeroDetail_Brocade",
                    5f, 0.13f, 0.008f, 0.42f, 0f, 0.4f,
                    new Color(1f, 0.85f, 0.6f), 0.22f, 0.22f, 0.8f);
            else if (propName.Contains("Tie"))
                Set(m, new Color(0.90f, 0.17f, 0.135f), "RB_HeroDetail_Silk",
                    8f, 0.28f, 0.02f, 0.58f, 0f, 0.3f,
                    new Color(1f, 0.5f, 0.42f), 0.38f, 0.3f, 0.9f);
            else if (propName.Contains("ShoeLeather"))
                Set(m, new Color(0.105f, 0.075f, 0.065f), "RB_HeroDetail_Leather",
                    9f, 0.22f, 0.03f, 0.55f, 0f, 0.15f,
                    new Color(0.9f, 0.7f, 0.55f), 0.12f, 0.3f, 0.30f);
            else if (propName.Contains("Hair"))
                Set(m, new Color(0.235f, 0.135f, 0.075f), "RB_HeroDetail_Hair",
                    11f, 0.30f, 0.03f, 0.52f, 0f, 0.3f,
                    new Color(0.85f, 0.55f, 0.35f), 0.34f, 0.36f, 0.8f);
            else if (propName.Contains("Glass"))
            {
                Set(m, new Color(0.78f, 0.89f, 0.95f, 0.26f), null,
                    1f, 0f, 0f, 0.96f, 0f, 0.1f,
                    Color.white, 0.2f, 0.65f, 1.7f);
                m.SetFloat("_SrcBlend", 5f);  // SrcAlpha
                m.SetFloat("_DstBlend", 10f); // OneMinusSrcAlpha
                m.SetFloat("_ZWrite", 0f);
                m.renderQueue = 3000;
            }
            else if (propName.Contains("White")) // gloves
                Set(m, new Color(0.99f, 0.97f, 0.93f), "RB_HeroDetail_Cotton",
                    12f, 0.22f, 0.025f, 0.34f, 0f, 0.45f,
                    new Color(1f, 0.92f, 0.85f), 0.18f, 0.2f, 0.7f);
            else if (propName.Contains("Cream")) // shirt/collar/square/socks
                Set(m, new Color(0.98f, 0.945f, 0.86f), "RB_HeroDetail_Cotton",
                    11f, 0.22f, 0.025f, 0.38f, 0f, 0.45f,
                    new Color(1f, 0.9f, 0.78f), 0.2f, 0.22f, 0.7f);
            else if (propName.Contains("Burgundy")) // trouser crease line
                Set(m, new Color(0.40f, 0.07f, 0.11f), "RB_HeroDetail_Velvet",
                    8f, 0.5f, 0.08f, 0.36f, 0f, 0.35f,
                    new Color(0.95f, 0.4f, 0.4f), 0.4f, 0.25f, 0.6f);
            else
                Set(m, new Color(0.757f, 0.153f, 0.176f), "RB_HeroDetail_Velvet",
                    7f, 0.55f, 0.10f, 0.4f, 0f, 0.35f,
                    new Color(1f, 0.45f, 0.38f), 0.45f, 0.3f, 0.7f);
            EditorUtility.SetDirty(m);
        }

        /// <summary>Baron body: 2048 atlas + authored normal + mask map,
        /// wrap diffuse and fake SSS for skin.</summary>
        public static void ApplyBody(Material m)
        {
            Set(m, Color.white, "RB_HeroDetail_Cotton",
                40f, 0.10f, 0.03f, 0.45f, 0f, 0.55f,
                new Color(1f, 0.6f, 0.5f), 0.10f, 0.18f, 0.55f);
            var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(
                CastTexDir + "Baron_body.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(
                CastTexDir + "Baron_body_normal.png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(
                CastTexDir + "Baron_body_mask.png");
            if (baseMap != null) { m.SetTexture("_BaseMap", baseMap); m.mainTexture = baseMap; }
            if (normal != null)
            {
                m.SetTexture("_NormalMap", normal);
                m.SetFloat("_NormalScale", 0.85f);
            }
            if (mask != null)
            {
                m.SetTexture("_MaskMap", mask);
                m.SetFloat("_UseMaskMap", 1f);
            }
            m.SetColor("_SSSColor", new Color(0.60f, 0.18f, 0.11f));
            m.SetFloat("_SSSStrength", 0.38f);
            EditorUtility.SetDirty(m);
        }

        /// <summary>Eyelashes: alpha-clipped hero material on the hair atlas.</summary>
        public static void ApplyLashes(Material m, Texture hairTex)
        {
            Set(m, new Color(0.30f, 0.20f, 0.14f), null,
                1f, 0f, 0f, 0.42f, 0f, 0.3f,
                new Color(0.85f, 0.55f, 0.35f), 0.2f, 0.25f, 0.7f);
            if (hairTex != null) { m.SetTexture("_BaseMap", hairTex); m.mainTexture = hairTex; }
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            EditorUtility.SetDirty(m);
        }

        /// <summary>Force-reimport Brian (hero prop materials are set
        /// in the import postprocessor; on a cold import the shader may
        /// not be findable yet) then rebuild all cast prefabs.</summary>
        public static void ReimportBrianAndBuild()
        {
            AssetDatabase.ImportAsset(
                "Assets/_Project/Characters/Cast282/Brian.fbx",
                ImportAssetOptions.ForceUpdate);
            Cast282Builder.BuildAll();
            Debug.Log("[BaronHero] REIMPORT+BUILD DONE");
        }

        /// <summary>Pin RB/BaronHero: Always Included + keeper material
        /// in Resources/ShaderKeepers (same system as HotfixShaderKeepers,
        /// without its version bump). Batchmode entry point.</summary>
        public static void PinShader()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("[BaronHero] shader not found for pinning");
                return;
            }
            var gs = AssetDatabase.LoadAssetAtPath<
                UnityEngine.Rendering.GraphicsSettings>(
                "ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(gs);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            bool present = false;
            for (int i = 0; i < prop.arraySize; i++)
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    present = true;
            if (!present)
            {
                prop.arraySize++;
                prop.GetArrayElementAtIndex(prop.arraySize - 1)
                    .objectReferenceValue = shader;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[BaronHero] always-included ADDED: " + ShaderName);
            }
            const string keeperDir = "Assets/_Project/Resources/ShaderKeepers";
            Directory.CreateDirectory(keeperDir);
            string path = keeperDir + "/Keeper_RB_BaronHero.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
            {
                var mat = new Material(shader) { name = "Keeper_RB_BaronHero" };
                AssetDatabase.CreateAsset(mat, path);
                Debug.Log("[BaronHero] keeper material created: " + path);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BaronHero] PIN DONE");
        }
    }

    /// <summary>Import settings for hero textures: detail maps repeat
    /// (triplanar), Baron normal is a normal map, mask is linear data.
    /// 2048 cap for the hero atlas set; 512 detail maps stay 512.</summary>
    public class BaronHeroTexturePostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            string p = assetPath;
            if (p.Contains("/Art/Hero/Textures/RB_HeroDetail_"))
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }
            else if (p.EndsWith("Baron_body_normal.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }
            else if (p.EndsWith("Baron_body_mask.png"))
            {
                importer.sRGBTexture = false;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else if (p.EndsWith("Cast282/Textures/Baron_body.png"))
            {
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }
        }
    }
}
