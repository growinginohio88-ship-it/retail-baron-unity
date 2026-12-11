using System;
using NUnit.Framework;
using RetailBaron.Simulation;

namespace RetailBaron.Tests
{
    public class SimulationTests
    {
        static Economy E => EconomyDefaults.Create();

        [Test]
        public void DefaultsMatchPrototype()
        {
            var e = E;
            Assert.AreEqual(5, e.tiers.Count);
            Assert.AreEqual(4, e.departments.Count);
            Assert.AreEqual(12, e.products.Count);
            Assert.AreEqual(12, e.shelfSlots.Count);
            Assert.AreEqual(5, e.upgrades.Count);
            Assert.AreEqual(26, e.goals.Count);
            Assert.AreEqual(3, e.rivals.Count);
            Assert.AreEqual(28000, e.tiers[4].expandCost);
        }

        [Test]
        public void NewGameStartsWithTwoFullShelves()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(1));
            Assert.AreEqual(2, s.Shelves.Count);
            Assert.AreEqual(75, s.Cash);
            Assert.IsTrue(s.Shelves.TrueForAll(x => x.Stock == x.MaxStock));
        }

        [Test]
        public void CustomersArriveQueueAndPayWhenScanned()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(2));
            for (int i = 0; i < 300 && s.Queue.Count == 0; i++) s.Tick(0.1f);
            Assert.Greater(s.Queue.Count, 0, "a shopper should reach the line within 30 s");
            for (int i = 0; i < 50; i++) s.Tick(0.1f); // let them settle into the queue
            double before = s.Cash;
            Assert.IsTrue(s.ManualScan());
            Assert.Greater(s.Cash, before);
            Assert.AreEqual(1, s.Served);
            Assert.Greater(s.Combo, 1f);
        }

        [Test]
        public void UnservedShoppersWalkOutAndCostReputation()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(3));
            for (int i = 0; i < 1200; i++) s.Tick(0.1f); // 2 minutes, nobody at the till
            Assert.Greater(s.Stats.Walkouts, 0);
            Assert.Less(s.Rep, E.startingRep);
        }

        [Test]
        public void CashierScansTheLineAutomatically()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(4));
            s.Cash = 1000;
            Assert.IsTrue(s.TryBuyUpgrade(UpgradeId.Cashier));
            for (int i = 0; i < 1200; i++) s.Tick(0.1f);
            Assert.Greater(s.Served, 5);
        }

        [Test]
        public void StockerRefillsLowShelves()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(5));
            s.Cash = 5000;
            Assert.IsTrue(s.TryBuyUpgrade(UpgradeId.Stocker));
            s.Shelves[0].Stock = 0;
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.Greater(s.Shelves[0].Stock, 0);
        }

        [Test]
        public void CostsFollowTheirCurves()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(6));
            Assert.AreEqual(55, s.AddShelfCost);
            Assert.AreEqual(220, s.UpgradeCost(UpgradeId.Cashier));
            Assert.AreEqual(750, s.ExpandCost);
            s.Cash = 100000;
            s.TryBuyUpgrade(UpgradeId.Cashier);
            Assert.AreEqual((int)Math.Round(220 * 3.2), s.UpgradeCost(UpgradeId.Cashier));
        }

        [Test]
        public void ExpandingIsCappedAtTheLastTier()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(7));
            s.Cash = 1e9;
            for (int i = 0; i < 10; i++) s.TryExpand();
            Assert.AreEqual(5, s.Tier);
            Assert.IsFalse(s.TryExpand());
        }

        [Test]
        public void SaveRoundTripKeepsProgress()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(8));
            s.Cash = 50000;
            s.TryExpand(); s.TryAddShelf(); s.TryBuyUpgrade(UpgradeId.Stocker); s.TryBuyUpgrade(UpgradeId.Premium);
            s.TryBuyout(E.rivals[0]);
            var data = SaveData.From(s, DateTime.UtcNow);
            var r = data.Restore(E);
            Assert.AreEqual(s.Cash, r.Cash);
            Assert.AreEqual(s.Tier, r.Tier);
            Assert.AreEqual(s.Shelves.Count, r.Shelves.Count);
            Assert.AreEqual(1, r.Stockers.Count);
            Assert.AreEqual(1, r.Upg[UpgradeId.Premium]);
            Assert.IsTrue(r.Owns(E.rivals[0]));
        }

        [Test]
        public void OfflineEarningsNeedACashierAndAreCapped()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(9));
            Assert.AreEqual(0, s.ComputeOffline(3600).Total);
            s.Cash = 10000;
            s.TryBuyUpgrade(UpgradeId.Cashier);
            s.TryBuyUpgrade(UpgradeId.Stocker);
            var twoHours = s.ComputeOffline(4 * 3600).Total; // beyond the 180-min offline cap
            var tenHours = s.ComputeOffline(10 * 3600).Total;
            Assert.Greater(twoHours, 0);
            Assert.AreEqual(twoHours, tenHours, "offline time is capped at maxOfflineMins");
        }

        [Test]
        public void OwnedRivalsPayPassiveIncome()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(10));
            s.Cash = 5000;
            Assert.IsTrue(s.TryBuyout(E.rivals[0]));
            double before = s.Earned;
            for (int i = 0; i < 600; i++) s.Tick(0.1f);
            Assert.GreaterOrEqual(s.Earned - before, 250, "Voltage pays $260/min at level 1");
        }

        [Test]
        public void FranchiseResetsStoreButKeepsPrestige()
        {
            var s = StoreSimulation.NewGame(E, new SystemRandom(11));
            s.Tier = 5; s.GoalIdx = E.goals.Count; s.OwnedRivals["voltage"] = 2;
            var f = s.OpenFranchise();
            Assert.NotNull(f);
            Assert.AreEqual(1, f.Franchises);
            Assert.AreEqual(1, f.Tier);
            Assert.AreEqual(75 + 150, f.Cash);
            Assert.AreEqual(2, f.OwnedRivals["voltage"]);
            Assert.AreEqual((int)Math.Round(9 * 1.25), f.PriceOf(E.products[0]));
        }

        [Test]
        public void RoutesNeverCutThroughShelfRows()
        {
            var route = StoreLayout.BuildRoute(new Vec2(-3.6f, 5f), new Vec2(2.4f, -4.7f));
            foreach (var p in route)
            {
                bool onLane = Array.IndexOf(StoreLayout.Lanes, p.x) >= 0;
                bool inCorridorOrFront = p.z >= StoreLayout.FrontZ - 0.01f || Math.Abs(p.z - (-4.7f)) < 0.01f;
                Assert.IsTrue(onLane || inCorridorOrFront, $"waypoint {p} is inside a shelf row");
            }
        }
    }
}
