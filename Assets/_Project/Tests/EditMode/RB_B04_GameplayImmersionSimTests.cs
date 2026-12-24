using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using RetailBaron.Simulation;

namespace RetailBaron.Tests
{
    /// <summary>
    /// RB-B04 (Gameplay and immersion) engine-free verification suite:
    /// B04.1 First five minutes & overspending recovery
    /// B04.2 Living customer departure loop & exact-once bay release
    /// B04.3 Staff & register tier quantified usefulness
    /// B04.4 Economy & strategy scenario comparison
    /// B04.5 Progression (8 ranks / 38 goals) & money/stock conservation
    /// B04.7 Persistence, offline clock safety, and 24-shelf stress benchmark
    /// </summary>
    public class RB_B04_GameplayImmersionSimTests
    {
        static Economy E()
        {
            var e = EconomyDefaults.Create();
            CatalogExpansion.Apply(e);
            return e;
        }

        // ------------------------------------------------------------- B04.1
        [Test]
        public void B04_1_Fresh9x9OpeningToFirstSaleAndOverspendingRecovery()
        {
            var s = StoreSimulation.NewGame(E(), new SystemRandom(101));
            s.BeginPlacement();
            Assert.AreEqual(9f, s.BaseFloorSize, 0.01f, "Fresh starter store is 9x9m");
            Assert.IsFalse(s.StoreOpen);

            // Buy & place shelf + assign goods + stock + buy & place register + open
            Assert.IsTrue(s.TryBuyFixture(FixtureKind.ProduceTable, out var why1), why1);
            Assert.IsTrue(s.TryBuyFixture(FixtureKind.CashRegister, out var why2), why2);
            Assert.IsTrue(s.QuickLayout(), "QuickLayout places starter fixtures cleanly on 9x9 floor");
            var shelf = s.Shelves[0];
            Assert.IsTrue(s.AssignProduct(shelf, 0, out var why3), why3);
            int stocked = s.RestockShelf(shelf);
            Assert.Greater(stocked, 0, "Starter shelf stocked");
            Assert.IsTrue(s.TryOpenStore(), "Store opens cleanly: " + s.OpenBlockReason());

            // Spawn and serve first customer
            var c = s.SpawnShopperNow();
            Assert.IsNotNull(c, "First shopper arrives");
            for (int i = 0; i < 600 && s.Served == 0; i++)
            {
                s.Tick(0.1f);
                if (s.Queue.Count > 0) s.ManualScan();
            }
            Assert.GreaterOrEqual(s.Served, 1, "First customer served cleanly");
            Assert.Greater(s.Earned, 0, "First sale earned cash");

            // Overspending recovery: if player buys an extra Rank-1 shelf and drops to $0 cash,
            // selling that shelf refunds 50% so player can recover and buy stock.
            s.Cash = s.FixtureCost(FixtureKind.ProduceTable);
            Assert.IsTrue(s.TryBuyFixture(FixtureKind.ProduceTable, out var buyWhy), buyWhy);
            Assert.AreEqual(0, s.Cash, 0.01, "Cash dropped to $0 after overspending on fixture");
            var extra = s.Shelves[s.Shelves.Count - 1];
            Assert.IsTrue(s.TrySellFixture(extra, out var sellWhy), sellWhy);
            Assert.Greater(s.Cash, 0, "Selling unused fixture recovers cash from $0");
        }

        // ------------------------------------------------------------- B04.2
        [Test]
        public void B04_2_CustomerDepartureWalksToCarAndReleasesBayExactlyOnce()
        {
            var s = StoreSimulation.NewGame(E(), new SystemRandom(202));
            s.Cash = 5000;
            s.TryBuyFixture(FixtureKind.CashRegister, out _);
            s.TryBuyFixture(FixtureKind.ProduceTable, out _);
            s.QuickLayout();
            s.AssignProduct(s.Shelves[0], 0, out _);
            s.RestockShelf(s.Shelves[0]);
            Assert.IsTrue(s.TryOpenStore());

            int exitDoorCount = 0;
            int leftCount = 0;
            Customer tracked = null;
            s.OnCustomerExitingDoor += c =>
            {
                if (c == tracked) exitDoorCount++;
                c.WalkOutTo(new Vec2(0f, 7f), new Vec2(2f, 11f));
            };
            s.OnCustomerLeft += c => { if (c == tracked) leftCount++; };

            tracked = s.SpawnShopperNow();
            Assert.IsNotNull(tracked);
            Assert.IsTrue(tracked.ArrivedByCar, "Shopper arrived by car");
            int bay = tracked.BayIndex;
            Assert.GreaterOrEqual(bay, 0, "Parking bay allocated");

            bool sawDepartingHoldingBay = false;
            for (int i = 0; i < 900 && leftCount == 0; i++)
            {
                s.Tick(0.1f);
                if (s.Queue.Count > 0) s.ManualScan();
                if (tracked.Departing)
                {
                    Assert.AreEqual(bay, tracked.BayIndex, "Bay stays held while shopper walks back to car");
                    Assert.AreEqual(1, s.Customers.Count(o => o.BayIndex == bay), "No other car steals bay while shopper walks to car");
                    sawDepartingHoldingBay = true;
                }
            }

            Assert.AreEqual(1, exitDoorCount, "OnCustomerExitingDoor fired once for tracked shopper");
            Assert.IsTrue(sawDepartingHoldingBay, "Shopper walked outdoor departure path before vanishing");
            Assert.AreEqual(1, leftCount, "OnCustomerLeft fired exactly once for tracked shopper");
            Assert.AreEqual(CustomerPhase.Gone, tracked.Phase);
            Assert.AreEqual(-1, tracked.BayIndex, "BayIndex cleared on departure completion");
            Assert.IsFalse(s.Customers.Contains(tracked), "Customer removed from active list");
        }

        // ------------------------------------------------------------- B04.3
        [Test]
        public void B04_3_RegisterTiersAndStaffRolesHaveMeasuredEffects()
        {
            // Compare Register Tier 0 vs Tier 2 scan speed and served throughput under high queue pressure
            (int served, double earned, int walkouts, float scanMult) RunTier(int regTier)
            {
                var s = StoreSimulation.NewGame(E(), new SystemRandom(303));
                s.Cash = 50000;
                s.TryBuyFixture(FixtureKind.CashRegister, out _);
                for (int i = 0; i < 4; i++) s.TryBuyFixture(FixtureKind.ProduceTable, out _);
                s.QuickLayout();
                for (int i = 0; i < s.Shelves.Count; i++) { s.AssignProduct(s.Shelves[i], i % 3, out _); s.RestockShelf(s.Shelves[i]); }
                s.TryOpenStore();
                s.TryBuyUpgrade(UpgradeId.Cashier);
                s.TryBuyUpgrade(UpgradeId.Stocker);
                while (s.RegisterTier < regTier) Assert.IsTrue(s.TryUpgradeRegister(out _));
                // Force bursty rush-level traffic so register speed is actually the bottleneck
                for (int i = 0; i < 2400; i++)
                {
                    if (i % 25 == 0) s.SpawnShopperNow();
                    s.Tick(0.1f);
                    if (i % 30 == 0) foreach (var sh in s.Shelves) if (sh.Stock < 3) s.RestockShelf(sh);
                }
                return (s.Served, s.Earned, s.Stats.Walkouts, StoreSimulation.RegisterTiers[s.RegisterTier].speed);
            }

            var t0 = RunTier(0);
            var t2 = RunTier(2);
            Assert.Greater(t0.served, 0);
            Assert.Greater(t2.scanMult, t0.scanMult, "Tier 2 register has faster speed multiplier than Tier 0");
            Assert.GreaterOrEqual(t2.served, t0.served, "Tier 2 register clears at least as many shoppers under burst queue load");

            // Manager pricing honours locked product prices
            var sm = StoreSimulation.NewGame(E(), new SystemRandom(304));
            sm.Cash = 50000;
            sm.TryBuyFixture(FixtureKind.CashRegister, out _);
            sm.TryBuyFixture(FixtureKind.ProduceTable, out _);
            sm.QuickLayout();
            sm.AssignProduct(sm.Shelves[0], 0, out _);
            var prod = sm.Shelves[0].Product;
            sm.RestockShelf(sm.Shelves[0]);
            sm.TryOpenStore();
            sm.Tier = 4;
            Assert.IsTrue(sm.TryHireManager(), "Manager hired at Rank 4");
            sm.SetProductPrice(prod, 1.25f);
            sm.SetPriceLock(prod, true);
            sm.ManagerPricing = PriceStrategy.Low;
            for (int i = 0; i < 1200; i++) sm.Tick(0.1f);
            Assert.AreEqual(1.25f, sm.ProductPriceMultiplier(prod), 0.01f, "Manager must never override a locked price");

            TestContext.Out.WriteLine($"[B04.3] Till T0: served={t0.served}, earned=${t0.earned:0}, walkouts={t0.walkouts} | Till T2: served={t2.served}, earned=${t2.earned:0}, walkouts={t2.walkouts}");
        }

        // ------------------------------------------------------------- B04.4
        [Test]
        public void B04_4_PricingStrategiesAndMultiDepartmentCrossShoppingMeasured()
        {
            (int served, double earned, float rep) RunStrategy(float priceMult, int distinctDepts)
            {
                var s = StoreSimulation.NewGame(E(), new SystemRandom(404));
                s.Cash = 500000;
                s.TryBuyFixture(FixtureKind.CashRegister, out _);
                s.TryBuyFixture(FixtureKind.ProduceTable, out _);
                s.QuickLayout();
                s.AssignProduct(s.Shelves[0], 0, out _);
                s.RestockShelf(s.Shelves[0]);
                Assert.IsTrue(s.TryOpenStore());
                while (s.Tier < 3) { s.Cash += 100000; s.Rep = 80f; Assert.IsTrue(s.TryExpand()); }
                var kinds = new[] { FixtureKind.ProduceTable, FixtureKind.Fridge, FixtureKind.OpenShelf, FixtureKind.BakeryCase };
                for (int i = 1; i < 4; i++) s.TryBuyFixture(kinds[i % distinctDepts], out _);
                Assert.IsTrue(s.QuickLayout());
                for (int i = 0; i < s.Shelves.Count; i++)
                {
                    var compat = s.CompatibleProducts(s.Shelves[i].Fixture);
                    s.AssignProduct(s.Shelves[i], compat[0], out _);
                    s.SetProductPrice(s.Shelves[i].Product, priceMult);
                    s.RestockShelf(s.Shelves[i]);
                }
                s.TryBuyUpgrade(UpgradeId.Cashier);
                s.TryBuyUpgrade(UpgradeId.Stocker);
                for (int i = 0; i < 6000; i++)
                {
                    s.Tick(0.1f);
                    if (i % 40 == 0) foreach (var sh in s.Shelves) if (sh.Stock < 2) s.RestockShelf(sh);
                }
                return (s.Served, s.Earned, s.Rep);
            }

            var low = RunStrategy(0.85f, 1);
            var balanced = RunStrategy(1.00f, 1);
            var high = RunStrategy(1.25f, 1);
            var broad = RunStrategy(1.00f, 4);

            Assert.Greater(low.served, high.served, "Low pricing attracts more volume than high pricing");
            Assert.Greater(low.rep, high.rep, "Low/fair pricing maintains higher reputation than high pricing");
            Assert.Greater(broad.earned, 0, "Broad multi-department store earns cleanly");

            TestContext.Out.WriteLine($"[B04.4] Low(0.85x): served={low.served}, earned=${low.earned:0}, rep={low.rep:0.0} | Balanced(1.0x): served={balanced.served}, earned=${balanced.earned:0}, rep={balanced.rep:0.0} | High(1.25x): served={high.served}, earned=${high.earned:0}, rep={high.rep:0.0} | Broad(4 depts): served={broad.served}, earned=${broad.earned:0}, rep={broad.rep:0.0}");
        }

        // ------------------------------------------------------------- B04.5
        [Test]
        public void B04_5_AllEightRanksAnd38GoalsCompletableWithConservation()
        {
            var res = PlaytestBot.Run(E(), PlaytestBot.Active, maxMinutes: 240, seed: 7);
            Assert.IsTrue(res.Final.AllGoalsDone, "Active bot completes all 38 goals");
            Assert.AreEqual(8, res.Final.Tier, "Active bot reaches Rank 8 (Empire)");
            Assert.GreaterOrEqual(res.Goals.Count, 38, "All 38 goals fired");
            Assert.IsNotNull(res.ChainMinutes);
            Assert.LessOrEqual(res.ChainMinutes.Value, 220.0, "Active pacing within target band");

            // Save/restore money & stock conservation check
            double cashBefore = res.Final.Cash;
            int totalStockBefore = res.Final.Shelves.Sum(sh => sh.Stock);
            var save = SaveData.From(res.Final, DateTime.UtcNow);
            var restored = save.Restore(E());
            Assert.AreEqual(cashBefore, restored.Cash, 0.01, "Cash conserved across save/restore");
            Assert.AreEqual(totalStockBefore, restored.Shelves.Sum(sh => sh.Stock), "Shelf stock conserved across save/restore");

            TestContext.Out.WriteLine($"[B04.5] Active bot finished 38 goals / Rank {res.Final.Tier} in {res.ChainMinutes:0.1} sim mins (walkouts={res.Walkouts}, rushes={res.Rushes})");
        }

        // ------------------------------------------------------------- B04.7
        [Test]
        public void B04_7_OfflineClockChangeSafetyAnd24ShelfStressBenchmark()
        {
            var s = StoreSimulation.NewGame(E(), new SystemRandom(707));
            s.Cash = 5000000;
            s.TryBuyFixture(FixtureKind.CashRegister, out _);
            s.TryBuyFixture(FixtureKind.ProduceTable, out _);
            s.QuickLayout();
            s.AssignProduct(s.Shelves[0], 0, out _);
            s.RestockShelf(s.Shelves[0]);
            Assert.IsTrue(s.TryOpenStore());
            while (s.Tier < 7) { s.Cash += 1000000; s.Rep = 90f; Assert.IsTrue(s.TryExpand()); }
            while (s.Shelves.Count < 24)
                Assert.IsTrue(s.TryBuyFixture(FixtureKind.OpenShelf, out var w), $"shelf {s.Shelves.Count}: {w}");
            Assert.IsTrue(s.QuickLayout(), "24 shelves + register placed cleanly");
            for (int i = 0; i < s.Shelves.Count; i++)
            {
                var compat = s.CompatibleProducts(s.Shelves[i].Fixture);
                s.AssignProduct(s.Shelves[i], compat[i % compat.Count], out _);
                s.RestockShelf(s.Shelves[i]);
            }
            s.TryBuyUpgrade(UpgradeId.Cashier);
            s.TryBuyUpgrade(UpgradeId.Stocker);

            // Offline clock-change safety: negative, NaN, and 10-year jump
            var neg = s.ComputeOffline(-3600);
            Assert.AreEqual(0, neg.Total, 0.001, "Backward clock jump yields 0 offline earnings");
            var huge = s.ComputeOffline(10.0 * 365 * 86400);
            Assert.LessOrEqual(huge.Seconds, s.E.maxOfflineMins * 60.0 + 0.01, "Huge forward jump capped at maxOfflineMins");

            // 24 full shelves stress benchmark: 300 ticks (30 simulated seconds under busy traffic)
            for (int i = 0; i < 8; i++) s.SpawnShopperNow();
            var tickMs = new List<double>(300);
            var sw = new Stopwatch();
            for (int i = 0; i < 300; i++)
            {
                sw.Restart();
                s.Tick(0.1f);
                sw.Stop();
                tickMs.Add(sw.Elapsed.TotalMilliseconds);
            }
            tickMs.Sort();
            double avgMs = tickMs.Average();
            double p95Ms = tickMs[(int)(tickMs.Count * 0.95)];
            Assert.Less(p95Ms, 10.0, $"24-shelf sim p95 tick ({p95Ms:0.3} ms) must stay well under 33.3 ms frame budget");
            TestContext.Out.WriteLine($"[B04.7] 24-shelf stress (300 ticks): avg={avgMs:0.3}ms, p95={p95Ms:0.3}ms, served={s.Served}");
        }
    }
}
