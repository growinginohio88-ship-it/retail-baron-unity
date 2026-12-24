using System;
using System.Linq;
using NUnit.Framework;
using RetailBaron.Simulation;

namespace RetailBaron.Tests
{
    /// <summary>WO-05: the small corner store, its parcels, and older saves staying put.</summary>
    public class StarterStoreTests
    {
        static StoreSimulation Fresh(double cash = 1e7)
        {
            var s = StoreSimulation.NewGame(EconomyDefaults.Create(), new SystemRandom(5));
            s.Cash = cash;
            return s;
        }

        static void Shelves(StoreSimulation s, int n)
        {
            Assert.IsTrue(s.TryBuyRegister(out var why), why);
            for (int i = 0; i < n; i++) Assert.IsTrue(s.TryBuyFixture(FixtureKind.ProduceTable, out why), why);
            Assert.IsTrue(s.QuickLayout(), s.ValidateLayout());
        }

        [Test]
        public void NewGameOpensOnASmallEmptyCornerPlot()
        {
            var s = Fresh();
            Assert.AreEqual(9f, s.Footprint.Width, 0.001f); Assert.AreEqual(9f, s.Footprint.Depth, 0.001f);
            Assert.IsEmpty(s.Shelves); Assert.IsFalse(s.HasRegister); Assert.IsEmpty(s.PlacedDecor);
            // The stockroom moved in with the walls: its pickup spot is on the floor and reachable.
            var stand = WarehouseState.ClosetStandPoint(s.BaseFloorSize);
            Assert.IsTrue(s.Footprint.Contains(stand.x, stand.z));
            Assert.IsNotEmpty(s.Layout.Route(s.BlockedGrid(), s.Layout.DoorPos(s.TierDef), stand));
        }

        [TestCase(8)]
        [TestCase(10)]
        public void ShelvesAndTillFitWithEveryShelfReachable(int n)
        {
            var s = Fresh(); Shelves(s, n);
            Assert.AreEqual(n, s.Shelves.Count(x => x.Placed));
            Assert.IsTrue(s.RegisterPlaced);
            Assert.IsNull(s.ValidateLayout());
            var door = s.Layout.DoorPos(s.TierDef);
            foreach (var sh in s.Shelves)
                Assert.IsNotEmpty(s.Layout.Route(s.BlockedGrid(), door, s.StandPos(sh)), "an aisle leads to every shelf");
            Assert.IsNotEmpty(s.Layout.Route(s.BlockedGrid(), door, WarehouseState.ClosetStandPoint(s.BaseFloorSize)), "and to the stockroom");
        }

        [Test]
        public void TheBaronFitsDownEveryAisleOfTheCrammedStore()
        {
            var s = Fresh(); Shelves(s, 10);
            var solids = Collision2D.BuildStoreSolids(s);
            foreach (var w in WarehouseState.ClosetWalls(s.Warehouse.Level, s.BaseFloorSize)) solids.Add(new Aabb(w.min.x, w.min.z, w.max.x, w.max.z));
            var bounds = Collision2D.FloorBounds(s.Footprint); var blocked = s.BlockedGrid();
            foreach (var from in s.Shelves)
                foreach (var to in s.Shelves.Where(x => x != from))
                {
                    Vec2 a = s.StandPos(from), b = s.StandPos(to), at = a;
                    Assert.IsTrue(Collision2D.IsFree(a, Collision2D.BaronRadius, solids, bounds), "room to stand at every shelf");
                    var route = Collision2D.PrepareRoute(a, s.Layout.Route(blocked, a, b), Collision2D.BaronRadius, solids, bounds, (p, q) => s.Layout.Grid.Route(blocked, p, q));
                    if (Vec2.Distance(a, b) < 0.1f) continue; // back to back over one cell
                    Assert.IsNotEmpty(route);
                    foreach (var p in route) { Assert.IsTrue(Collision2D.SegmentClear(at, p, Collision2D.BaronRadius * 0.95f, solids, bounds)); at = p; }
                    Assert.Less(Vec2.Distance(at, b), 0.2f);
                }
        }

        [Test]
        public void NothingMayStandInFrontOfTheStockroomDoor()
        {
            var s = Fresh();
            Assert.IsTrue(s.TryBuyFixture(FixtureKind.ProduceTable, out var why), why);
            var (x, z) = s.ClosetDoorstep();
            Assert.IsFalse(s.TryPlaceShelf(s.Shelves[0], x, z, 0, out why));
            StringAssert.Contains("stockroom door", why);
            // A save that already has a shelf there: it steps aside, stock and all.
            Assert.IsTrue(s.TryPlaceShelf(s.Shelves[0], x, z + 3, 0, out why), why);
            var data = SaveData.From(s, DateTime.UtcNow); data.shelfGridX[0] = x; data.shelfGridZ[0] = z;
            var r = data.Restore(s.E);
            Assert.IsTrue(r.Shelves[0].Placed);
            Assert.IsNotEmpty(r.Layout.Route(r.BlockedGrid(), r.Layout.DoorPos(r.TierDef), WarehouseState.ClosetStandPoint(r.BaseFloorSize)));
        }

        [Test]
        public void TenShelvesIsTheStarterLimitUntilLandIsBought()
        {
            var s = Fresh(); Shelves(s, 10);
            Assert.IsFalse(s.TryBuyFixture(FixtureKind.ProduceTable, out var why));
            StringAssert.Contains("expand", why);
            Assert.IsTrue(s.TryBuySection(SectionId.BackRoom, out why), why);
            Assert.IsTrue(s.TryBuyFixture(FixtureKind.ProduceTable, out why), why);
            Assert.IsTrue(s.QuickLayout());
            Assert.AreEqual(11, s.Shelves.Count(x => x.Placed));
        }

        [Test]
        public void ShoppersBuyAndPayInTheSmallStore()
        {
            var s = Fresh(5000); Shelves(s, 4);
            foreach (var sh in s.Shelves) { Assert.IsTrue(s.AssignProduct(sh, s.CompatibleProducts(sh.Fixture)[0], out var why), why); s.RestockShelf(sh); }
            Assert.IsTrue(s.TryOpenStore(), s.OpenBlockReason());
            for (int i = 0; i < 3000; i++) { s.Tick(0.1f); if (i % 5 == 0) s.ManualScan(); if (i % 100 == 0) foreach (var sh in s.Shelves) s.RestockShelf(sh); }
            Assert.Greater(s.Served, 20);
        }

        [Test]
        public void AShopperWalksInFromTheCarBeforeShopping()
        {
            var s = Fresh(); s.Cash = 50000; Shelves(s, 8);
            foreach (var sh in s.Shelves) { s.AssignProduct(sh, s.E.products.FindIndex(p => p.id == "apples"), out _); s.RestockShelf(sh); }
            Assert.IsTrue(s.TryOpenStore(), s.OpenBlockReason());
            var car = new Vec2(4f, s.Footprint.MaxZ + 6.9f);
            Vec2 door = default;
            s.OnCustomerSpawned += x => { door = x.Position; x.WalkInFrom(2f, car); };
            var c = s.SpawnShopperNow();
            Assert.IsTrue(c.InCar); Assert.AreEqual(car.z, c.Position.z, 1e-4f);
            for (int i = 0; i < 15; i++) s.Tick(0.1f);
            Assert.IsTrue(c.InCar, "stays put while the car parks");
            var last = c.Position; float worst = 0f; int t = 0;
            for (; c.Outside && t < 200; t++) { s.Tick(0.05f); worst = System.Math.Max(worst, Vec2.Distance(last, c.Position)); last = c.Position; }
            Assert.IsFalse(c.Outside); Assert.Less(Vec2.Distance(c.Position, door), 0.3f, "ends at the door");
            Assert.LessOrEqual(worst, s.E.walkSpeed * StoreSimulation.OutdoorPace * 0.05f + 1e-3f, "walks, never jumps");
            for (int i = 0; i < 1200 && c.Items == 0; i++) s.Tick(0.05f);
            Assert.Greater(c.Items, 0, "then shops as usual");
        }

        [Test]
        public void SmallParcelsEachAddARealStripAndASlot()
        {
            foreach (var d in ExpansionSections.Defs.Where(x => x.small))
            {
                var s = Fresh(); float area = s.Footprint.Area; int cap = s.MaxShelvesNow;
                var (gain, strip, unlocks) = s.SectionPreview(d.id);
                Assert.GreaterOrEqual(gain, 9f, d.name); Assert.AreEqual(gain, strip.Area, 0.01f, d.name);
                StringAssert.Contains("+1 fixture slot ", unlocks);
                Assert.IsTrue(s.TryBuySection(d.id, out var why), why);
                Assert.AreEqual(area + gain, s.Footprint.Area, 0.01f);
                Assert.AreEqual(cap + 1, s.MaxShelvesNow);
                Assert.AreEqual(s.Footprint.MaxZ, s.Layout.Grid.FloorRect.MaxZ, 0.001f, "the grid follows");
            }
        }

        [Test]
        public void AParcelTheStoreHasOutgrownIsNeverSold()
        {
            var s = Fresh();
            Assert.IsTrue(s.TryBuySection(SectionId.EastWing, out _));
            Assert.IsTrue(s.SectionOutgrown(SectionId.EastBay));
            double cash = s.Cash;
            Assert.IsFalse(s.TryBuySection(SectionId.EastBay, out var why));
            StringAssert.Contains("already covers", why);
            Assert.AreEqual(cash, s.Cash);
            Assert.IsFalse(s.SectionOutgrown(SectionId.BackRoom), "the other sides are still for sale");
        }

        [Test]
        public void RankingUpNeverStrandsWhatStandsInTheStarter()
        {
            var s = Fresh(); Shelves(s, 10);
            Assert.IsTrue(s.TryExpand());
            Assert.AreEqual(12.5f, s.Footprint.Width, 0.001f);
            var closet = s.ClosetCells();
            foreach (var sh in s.Shelves.Where(x => x.Placed))
                foreach (var c in LayoutGrid.Footprint(sh.GridX, sh.GridZ, sh.Rot))
                {
                    Assert.IsTrue(s.Layout.Grid.InFloor(c.Item1, c.Item2));
                    Assert.IsFalse(closet.Contains(c), "no shelf ends up inside the moved stockroom");
                }
            Assert.IsNull(s.ValidateLayout());
        }

        [Test]
        public void SaveRoundTripKeepsTheCornerPlotAndItsLayout()
        {
            var s = Fresh(); Shelves(s, 9);
            Assert.IsTrue(s.TryBuySection(SectionId.FrontPorch, out _));
            var r = SaveData.From(s, DateTime.UtcNow).Restore(s.E);
            Assert.IsTrue(r.Sandbox.CornerPlot);
            Assert.AreEqual(s.Footprint.ToString(), r.Footprint.ToString());
            for (int i = 0; i < s.Shelves.Count; i++)
            {
                Assert.AreEqual(s.Shelves[i].Placed, r.Shelves[i].Placed);
                Assert.AreEqual((s.Shelves[i].GridX, s.Shelves[i].GridZ), (r.Shelves[i].GridX, r.Shelves[i].GridZ));
            }
        }

        [Test]
        public void ARankOneSaveFromBeforeKeepsItsElevenMetreFloor()
        {
            // A 2.8.4 player with a shelf right against the old west and back walls.
            var s = StoreSimulation.NewGameClassic(EconomyDefaults.Create(), new SystemRandom(5));
            int edge = LayoutGrid.CellX(4.1f);
            Assert.IsTrue(s.TryPlaceShelf(s.Shelves[0], edge, LayoutGrid.CellZ(-5.75f), 0, out var why), why);
            var data = SaveData.From(s, DateTime.UtcNow);
            Assert.IsFalse(data.sandbox.CornerPlot, "an old save has no such field, and it reads as false");
            var r = data.Restore(s.E);
            Assert.AreEqual(11f, r.Footprint.Width, 0.001f);
            Assert.IsTrue(r.Shelves[0].Placed); Assert.AreEqual(edge, r.Shelves[0].GridX);
            Assert.IsNull(r.ValidateLayout());
        }

        [Test]
        public void TheFirstParcelIsWithinOneSitting()
        {
            var r = PlaytestBot.Run(EconomyDefaults.Create(), PlaytestBot.Casual, 10, 1);
            Assert.Greater(r.Final.Earned, ExpansionSections.ByPrice[0].cost * 3, "ten casual minutes pay for land several times over");
        }
    }
}
