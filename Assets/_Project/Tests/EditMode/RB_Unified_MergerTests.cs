using NUnit.Framework;
using RetailBaron.Data;
using RetailBaron.Simulation;
using UnityEditor;
using UnityEngine;

namespace RetailBaron.Tests
{
    /// <summary>
    /// Unified merger acceptance tests (RB-B02 + RB-B03/B03.5 + RB-B04):
    /// Verifies all 170 products resolve to a non-null Sprite icon in ArtCatalog
    /// and all 11 B03.5 OGG audio clips load cleanly from Resources/B035Audio.
    /// </summary>
    public class RB_Unified_MergerTests
    {
        [Test]
        public void All170ProductsHaveBoundIconsInArtCatalog()
        {
            var e = EconomyDefaults.Create();
            CatalogExpansion.Apply(e);
            var cat = AssetDatabase.LoadAssetAtPath<ArtCatalog>("Assets/_Project/Data/ArtCatalog.asset");
            Assert.IsNotNull(cat, "ArtCatalog.asset must exist");

            int total = 0;
            var missing = new System.Collections.Generic.List<string>();
            foreach (var p in e.products)
            {
                total++;
                if (cat.ProductIcon(p.id) == null) missing.Add(p.id);
            }
            Assert.GreaterOrEqual(total, 160, "Expected full 160+ expanded catalog");
            Assert.IsEmpty(missing, $"Products missing bound icon ({missing.Count}): {string.Join(", ", missing)}");
        }

        [Test]
        public void All11B035AudioClipsLoadFromResources()
        {
            string[] clips =
            {
                "RB_SFX_AmbCrowdQuiet_Loop",
                "RB_SFX_AmbCrowdBusy_Loop",
                "RB_SFX_AmbFridgeHum_Loop",
                "RB_SFX_RestockThunk_A",
                "RB_SFX_RestockThunk_B",
                "RB_SFX_RestockThunk_C",
                "RB_SFX_TillBeep_Combo1",
                "RB_SFX_TillBeep_Combo2",
                "RB_SFX_TillBeep_Combo3",
                "RB_MUS_Sting_DeptUnlock",
                "RB_MUS_Sting_GoalComplete35",
            };
            foreach (var name in clips)
            {
                var c = Resources.Load<AudioClip>("B035Audio/" + name);
                Assert.IsNotNull(c, "Missing B03.5 audio clip: " + name);
                Assert.Greater(c.length, 0f, "Empty B03.5 audio clip: " + name);
            }
        }
    }
}
