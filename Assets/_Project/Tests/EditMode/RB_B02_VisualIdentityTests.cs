using System;
using System.Reflection;
using NUnit.Framework;
using RetailBaron.Characters;
using RetailBaron.Store;
using RetailBaron.UI;
using UnityEditor;
using UnityEngine;

namespace RetailBaron.Tests
{
    /// <summary>
    /// RB-B02 (Baron visual identity) EditMode acceptance tests:
    /// WCAG 4.5:1 contrast on Baron Deco UI surfaces, Baron stage 1..5 hair consistency,
    /// shader keeper & Cast282 material validity, no FaceCameraYaw billboarding, and dock order.
    /// </summary>
    public class RB_B02_VisualIdentityTests
    {
        static float RelativeLuminance(Color c)
        {
            float Lin(float ch) => ch <= 0.03928f ? ch / 12.92f : Mathf.Pow((ch + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Lin(c.r) + 0.7152f * Lin(c.g) + 0.0722f * Lin(c.b);
        }

        static float ContrastRatio(Color a, Color b)
        {
            float l1 = RelativeLuminance(a), l2 = RelativeLuminance(b);
            if (l1 < l2) (l1, l2) = (l2, l1);
            return (l1 + 0.05f) / (l2 + 0.05f);
        }

        [Test]
        public void BaronDecoUiTextPairsMeetWcag45To1()
        {
            Assert.GreaterOrEqual(ContrastRatio(Palette.InkNavy, Palette.Cream), 4.5f, "InkNavy on Cream");
            Assert.GreaterOrEqual(ContrastRatio(Palette.InkNavy, Palette.Gold), 4.5f, "InkNavy on Gold");
            Assert.GreaterOrEqual(ContrastRatio(Palette.InkNavy, Palette.GoldDeep), 4.5f, "InkNavy on GoldDeep");
            Assert.GreaterOrEqual(ContrastRatio(Palette.Walnut, Palette.Cream), 4.5f, "Walnut on Cream (setup todo steps)");
            Assert.GreaterOrEqual(ContrastRatio(Palette.Candy, Palette.Cream), 4.5f, "Candy on Cream");
            Assert.GreaterOrEqual(ContrastRatio(Palette.Go, Palette.Cream), 4.5f, "Baron Teal on Cream");
            Assert.GreaterOrEqual(ContrastRatio(Palette.Cream, Palette.Candy), 4.5f, "Cream on Candy");
            Assert.GreaterOrEqual(ContrastRatio(Palette.Cream, Palette.Go), 4.5f, "Cream on Baron Teal");
            Assert.GreaterOrEqual(ContrastRatio(Palette.Cream, Palette.BurgundyDeep), 4.5f, "Cream on BurgundyDeep");

            // UiButton.TitleFor must yield >=4.5:1 for all standard Baron Deco button faces
            foreach (var face in new[] { Palette.Cream, Palette.Gold, Palette.GoldDeep, Palette.Candy, Palette.Go, Palette.BurgundyDeep, Palette.Walnut })
            {
                var title = UiButton.TitleFor(face);
                Assert.GreaterOrEqual(ContrastRatio(title, face), 4.5f,
                    $"UiButton.TitleFor({ColorUtility.ToHtmlStringRGB(face)}) must meet 4.5:1");
            }
        }

        [Test]
        public void BaronHairIsConsistentAcrossAllFiveStages()
        {
            for (int stage = 1; stage <= BaronStages.Count; stage++)
            {
                Assert.IsNull(BaronStages.Dye("BaronHair", stage),
                    $"Stage {stage} must not dye BaronHair grey/mismatched vs Stage 5 icon model");
            }
        }

        [Test]
        public void FaceCameraYawHasNoUpdateOrLateUpdateBillboardBehavior()
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Assert.IsNull(typeof(FaceCameraYaw).GetMethod("Update", flags), "FaceCameraYaw must never reintroduce Update billboarding");
            Assert.IsNull(typeof(FaceCameraYaw).GetMethod("LateUpdate", flags), "FaceCameraYaw must never reintroduce LateUpdate billboarding");
        }

        [Test]
        public void FiveDockDoorsKeepApprovedOrder()
        {
            Assert.AreEqual(new[] { "BUILD", "STOCK", "STAFF", "SHOP", "MORE" }, HudLayout27.DockLabels);
        }

        [Test]
        public void AllShaderKeepersAndCast282MaterialsHaveValidShaders()
        {
            var keeperGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Resources/ShaderKeepers" });
            Assert.GreaterOrEqual(keeperGuids.Length, 5, "expected shader keeper materials");
            foreach (var g in keeperGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(mat, path);
                Assert.IsNotNull(mat.shader, path + " has null shader");
                Assert.IsFalse(mat.shader.name.Contains("Error"), path + " has error shader: " + mat.shader.name);
            }

            var castGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Resources/Cast282" });
            Assert.GreaterOrEqual(castGuids.Length, 34, "expected all 34 Cast282 prefabs");
            foreach (var g in castGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                    foreach (var mat in r.sharedMaterials)
                    {
                        Assert.IsNotNull(mat, $"{path}/{r.name} has null material");
                        Assert.IsNotNull(mat.shader, $"{path}/{r.name} has null shader");
                        Assert.IsFalse(mat.shader.name.Contains("Error"), $"{path}/{r.name} has error shader");
                    }
            }
        }
    }
}
