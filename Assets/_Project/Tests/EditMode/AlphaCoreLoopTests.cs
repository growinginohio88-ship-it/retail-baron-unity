using System;
using System.Linq;
using NUnit.Framework;
using RetailBaron.Simulation;

namespace RetailBaron.Tests
{
    /// <summary>Alpha work orders WO-03/07/08/09: the rules the player feels.</summary>
    public class AlphaCoreLoopTests
    {
        static StoreSimulation Shop(int seed = 7, int tier = 1)
        {
            var e = EconomyDefaults.Create();
            CatalogExpansion.Apply(e);
            var s = StoreSimulation.NewGameClassic(e, new SystemRandom(seed));
            if (tier > 1) { s.Tier = tier; s.HighestRankBonused = tier; s.RefreshGridFloor(); }
            s.Cash = 5000;
            return s;
        }

        static Customer QueueOne(StoreSimulation s)
        {
            for (int tries = 0; tries < 40; tries++)
            {
                if (s.Customers.Count == 0) s.SpawnShopperNow();
                for (int i = 0; i < 1200; i++)
                {
                    s.Tick(0.05f);
                    var q = s.Queue.FirstOrDefault(c => c.Phase == CustomerPhase.Queued);
                    if (q != null) return q;
                }
            }
            Assert.Fail("nobody queued"); return null;
        }

        [Test]
        public void EmptyTillWalkoutTakesGoodsPaysNothingAndHurtsRep()
        {
            var s = Shop(); s.StoreOpen = false;
            foreach (var sh in s.Shelves) sh.Stock = sh.MaxStock;
            int stock = s.Shelves.Sum(x => x.Stock);
            var c = QueueOne(s);
            Assert.IsTrue(s.QueueUnstaffed, "the HUD is told nobody is at the till");
            double cash = s.Cash; float rep = s.Rep; int items = c.Items;
            for (int i = 0; i < 1200 && s.Stats.Walkouts == 0; i++) s.Tick(0.05f);
            Assert.GreaterOrEqual(s.Stats.Walkouts, 1);
            Assert.AreEqual(cash, s.Cash, 0.001, "no money");
            Assert.LessOrEqual(s.Shelves.Sum(x => x.Stock), stock - items, "goods are gone");
            Assert.Less(s.Rep, rep);
            Assert.IsTrue(s.RepMovers().Any(m => m.Contains("walked out")), string.Join("|", s.RepMovers()));
        }

        [Test]
        public void BaronBehindTillRingsImmediatelyAndSteppingAwayReturnsTheShopper()
        {
            var s = Shop(); s.StoreOpen = false;
            var c = QueueOne(s);
            s.SetBaronAtRegister(true);
            s.Tick(0.05f);
            Assert.IsTrue(s.BaronRinging, "ringing starts on the next tick");
            Assert.AreEqual(CustomerPhase.Scanning, c.Phase);
            s.SetBaronAtRegister(false);
            Assert.AreEqual(CustomerPhase.Queued, c.Phase, "back in line, not lost");
            s.SetBaronAtRegister(true);
            double cash = s.Cash; int served = s.Served;
            for (float t = 0; t < s.BaronScanTime + 0.2f; t += 0.05f) s.Tick(0.05f);
            Assert.AreEqual(served + 1, s.Served);
            Assert.Greater(s.Cash, cash);
        }

        [Test]
        public void RegisterTiersCostMoneyRingFasterAndSurviveSaving()
        {
            var s = Shop();
            float t0 = s.ScanTime;
            Assert.IsTrue(s.TryUpgradeRegister(out var why), why);
            Assert.AreEqual(4600, s.Cash, 0.001);
            Assert.AreEqual(t0 / 1.25f, s.ScanTime, 0.001f);
            Assert.IsTrue(s.TryUpgradeRegister(out why), why);
            Assert.IsFalse(s.TryUpgradeRegister(out why)); Assert.IsNotEmpty(why);
            s.SetPriceLock(s.E.products[0], true); s.ManagerPricing = PriceStrategy.High;
            var back = SaveData.From(s, DateTime.UtcNow).Restore(s.E);
            Assert.AreEqual(2, back.RegisterTier);
            Assert.IsTrue(back.PriceLocked(s.E.products[0]));
            Assert.AreEqual(PriceStrategy.High, back.ManagerPricing);
            back.SetPriceLock(s.E.products[0], false);
            Assert.IsTrue(s.PriceLocked(s.E.products[0]), "stores never share a lock list");
        }

        [Test]
        public void MoodNamesItsReason()
        {
            var s = Shop();
            var c = s.SpawnShopperNow();
            c.Phase = CustomerPhase.Walk; c.Mood = 80; c.Archetype = ShopperArchetype.CleanFreak;
            Assert.AreEqual(MoodBand.Happy, StoreSimulation.BandFor(c));
            s.Messes.Add(new Mess { id = 1, x = c.Position.x, z = c.Position.z, grime = 3 });
            float before = c.Mood; s.Tick(0.05f);
            Assert.Less(c.Mood, before); Assert.AreEqual(MoodReason.Mess, c.ReasonNow);
            c.Phase = CustomerPhase.Queued; c.PatienceFrac = 0.1f;
            Assert.AreEqual(MoodReason.Wait, c.ReasonNow, "a long line outranks the mess");
            Assert.AreEqual(MoodBand.Leaving, StoreSimulation.BandFor(c));
        }

        [Test]
        public void EmptyShelfAnnoysAndShowsInTheExplainer()
        {
            var s = Shop(); s.StoreOpen = false;
            var c = s.SpawnShopperNow();
            foreach (var sh in s.Shelves) sh.Stock = 0;
            for (int i = 0; i < 1200 && s.Stats.Soldouts == 0; i++) s.Tick(0.05f);
            Assert.AreEqual(MoodReason.EmptyShelf, c.Reason);
            Assert.IsTrue(s.RepMovers().Any(m => m.Contains("empty shelves")));
        }

        [Test]
        public void SharperProfilesArriveOnlyFromRankTwo()
        {
            int Sharp(int tier)
            {
                var s = Shop(11, tier); int n = 0;
                for (int i = 0; i < 400; i++)
                { var c = s.SpawnShopperNow(); if (c != null && (int)c.Archetype >= 5) n++; s.Customers.Clear(); }
                return n;
            }
            Assert.AreEqual(0, Sharp(1)); Assert.Greater(Sharp(2), 40);
        }

        [Test]
        public void PricePresetsReachStoreDepartmentAndProductButRespectLocks()
        {
            var s = Shop(); var p = s.E.products[0]; var other = s.E.products[1];
            s.SetProductPrice(p, 1.2f); s.SetPriceLock(p, true);
            s.ApplyPriceStrategy(PriceStrategy.Low);
            Assert.AreEqual(1.2f, s.ProductPriceMultiplier(p), 0.001f, "locked");
            Assert.AreEqual(0.9f, s.ProductPriceMultiplier(other), 0.001f);
            s.ApplyPriceStrategy(PriceStrategy.High, p);
            Assert.AreEqual(1.15f, s.ProductPriceMultiplier(p), 0.001f, "the player's own tap always wins");
            StringAssert.Contains("balking", s.PriceHint(p));
        }

        [Test]
        public void ManagerOnBalancedIsWorthAtLeastTheDefaults()
        {
            double Run(PriceStrategy strategy)
            {
                double total = 0;
                for (int seed = 1; seed <= 6; seed++)
                {
                    var s = Shop(seed, 3);
                    while (s.Shelves.Count < 6) s.CreateShelf(s.Shelves.Count);
                    s.HasManager = true; s.SyncStaff();
                    var m = s.MemberOf(StaffRole.Manager, 0); m.speed = m.skill = 90;
                    s.ManagerPricing = strategy; s.SetBaronAtRegister(true); s.Rep = 80;
                    double start = s.Cash;
                    for (int i = 0; i < 6000; i++) s.Tick(0.1f);
                    total += s.Cash - start;
                    if (strategy != PriceStrategy.Off) Assert.Greater(s.ManagerPriceChanges, 0, "visibly adjusting");
                }
                return total;
            }
            double off = Run(PriceStrategy.Off), on = Run(PriceStrategy.Balanced);
            TestContext.WriteLine($"defaults {off:0} balanced {on:0}");
            Assert.GreaterOrEqual(on, off * 0.97, "a skilled manager must not cost the player money (3% noise)");
        }

        [Test]
        public void SpendingEverythingBeforeTheTillCannotLockTheOpening()
        {
            var e = EconomyDefaults.Create(); CatalogExpansion.Apply(e);
            var s = StoreSimulation.NewGame(e, new SystemRandom(3));
            s.Cash = 7;
            Assert.IsTrue(s.TryBuyRegister(out var why), why);
            Assert.AreEqual(0, s.Cash, 0.001);
        }
    }
}
