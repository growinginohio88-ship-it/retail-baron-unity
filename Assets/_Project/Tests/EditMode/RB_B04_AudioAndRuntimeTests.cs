using System.Collections.Generic;
using NUnit.Framework;
using RetailBaron.Core;
using RetailBaron.Feel;
using UnityEditor;
using UnityEngine;

namespace RetailBaron.Tests
{
    /// <summary>
    /// RB-B04.6 (WO-02 Audio) & RB-B04.7 (GameLoop clock safety) Unity EditMode checks.
    /// </summary>
    public class RB_B04_AudioAndRuntimeTests
    {
        [Test]
        public void SoundBankAssetHasEverySlotWiredToRealAudioClip()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/_Project/Data/SoundBank.asset");
            Assert.IsNotNull(bank, "SoundBank.asset must exist");

            var singleSlots = new (string name, AudioClip clip)[]
            {
                ("registerDrawer", bank.registerDrawer),
                ("restockThud", bank.restockThud),
                ("uiError", bank.uiError),
                ("walkoutGrumble", bank.walkoutGrumble),
                ("stingGoal", bank.stingGoal),
                ("stingTierUp", bank.stingTierUp),
                ("stingBuyout", bank.stingBuyout),
                ("stingFranchise", bank.stingFranchise),
                ("doorChime", bank.doorChime),
                ("uiPurchase", bank.uiPurchase),
                ("uiTap", bank.uiTap),
                ("music", bank.music),
                ("musicAlt", bank.musicAlt),
                ("townMusic", bank.townMusic),
                ("rushHourLoop", bank.rushHourLoop),
                ("storeAmbience", bank.storeAmbience),
                ("voltageAmbience", bank.voltageAmbience),
                ("pageQuillAmbience", bank.pageQuillAmbience),
                ("bloomAmbience", bank.bloomAmbience),
                ("baronChuckle", bank.baronChuckle),
                ("basketRattle", bank.basketRattle),
                ("shopperHappy", bank.shopperHappy),
                ("sheetOpen", bank.sheetOpen),
                ("sheetClose", bank.sheetClose),
                ("thiefCaught", bank.thiefCaught),
            };
            foreach (var (name, clip) in singleSlots)
            {
                Assert.IsNotNull(clip, $"SoundBank.{name} must be bound to a real AudioClip");
                Assert.Greater(clip.length, 0f, $"SoundBank.{name} clip must be non-empty");
            }

            Assert.GreaterOrEqual(bank.coinDrop.Length, 3, "coinDrop needs 3 variants");
            foreach (var c in bank.coinDrop) { Assert.IsNotNull(c); Assert.Greater(c.length, 0f); }
            Assert.GreaterOrEqual(bank.scanBeep.Length, 6, "scanBeep needs 6 combo steps");
            foreach (var c in bank.scanBeep) { Assert.IsNotNull(c); Assert.Greater(c.length, 0f); }
            Assert.GreaterOrEqual(bank.footsteps.Length, 3, "footsteps needs 3 variants");
            foreach (var c in bank.footsteps) { Assert.IsNotNull(c); Assert.Greater(c.length, 0f); }
        }

        [Test]
        public void AudioDirectorAlertCooldownsPreventSpam()
        {
            Assert.GreaterOrEqual(AudioDirector.CooldownFor(Sfx.Walkout), 0.8f, "Walkout alerts throttled");
            Assert.GreaterOrEqual(AudioDirector.CooldownFor(Sfx.Door), 0.25f, "Door chimes throttled");
            Assert.GreaterOrEqual(AudioDirector.CooldownFor(Sfx.Error), 0.2f, "Error cues throttled");
            Assert.LessOrEqual(AudioDirector.CooldownFor(Sfx.Scan), 0.05f, "Scan cues stay snappy");
            Assert.LessOrEqual(AudioDirector.CooldownFor(Sfx.Coin), 0.05f, "Coin cues stay snappy");
        }

        [Test]
        public void GameLoopSanitizesBackwardNaNAndExtremeClockJumps()
        {
            Assert.AreEqual(0.0, GameLoop.SanitizeAwaySeconds(-7200, 480f), 0.001);
            Assert.AreEqual(0.0, GameLoop.SanitizeAwaySeconds(double.NaN, 480f), 0.001);
            Assert.AreEqual(0.0, GameLoop.SanitizeAwaySeconds(double.PositiveInfinity, 480f), 0.001);
            Assert.AreEqual(1200.0, GameLoop.SanitizeAwaySeconds(1200, 480f), 0.001);
            Assert.AreEqual(480.0 * 60.0, GameLoop.SanitizeAwaySeconds(999999999, 480f), 0.001);
        }
    }
}
