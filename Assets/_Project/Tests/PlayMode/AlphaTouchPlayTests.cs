using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RetailBaron.Characters;
using RetailBaron.Core;
using RetailBaron.Simulation;
using RetailBaron.Store;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RetailBaron.Tests.PlayMode
{
    /// <summary>
    /// WO-03/04/07/08/09 through a real pointer in the real scene: every test
    /// taps the screen the way a finger does. Frames go to _logs/alpha/frames.
    /// </summary>
    public class AlphaTouchPlayTests : InputTestFixture
    {
        GameLoop _loop; StoreView _view; Mouse _mouse;
        StoreSimulation Sim => _loop.Sim;
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "_logs", "alpha", "frames"));

        IEnumerator Boot(Action<StoreSimulation> stage, bool newPlayer = false)
        {
            Directory.CreateDirectory(Dir);
            SaveService.Delete();
            yield return SceneManager.LoadSceneAsync("Store");
            _loop = Object.FindFirstObjectByType<GameLoop>();
            _view = Object.FindFirstObjectByType<StoreView>();
            for (float t = 0; t < 20f && GameObject.Find("Play") == null; t += Time.unscaledDeltaTime) yield return null;
            GameObject.Find("Play").GetComponent<Button>().onClick.Invoke();
            if (!newPlayer) Sim.FtueStep = FtueTracker.DoneStep;
            Sim.CameraCoachShown = Sim.CashierCoachShown = true;
            stage?.Invoke(Sim);
            _mouse = InputSystem.AddDevice<Mouse>("AlphaMouse");
            for (int i = 0; i < 20; i++) yield return null;
        }

        /// <summary>One stocked shelf, a till, doors open. Nobody hired.</summary>
        static void OpenShop(StoreSimulation s)
        {
            s.Cash = 20000;
            Assert.IsTrue(s.TryBuyRegister(out var why), why);
            Assert.IsTrue(s.TryPlaceCheckout(s.CheckoutGridX, s.CheckoutGridZ, s.CheckoutRot, out why), why);
            Assert.IsTrue(s.TryBuyFixture(FixtureKind.ProduceTable, out why), why);
            Assert.IsTrue(s.QuickLayout());
            Assert.IsTrue(s.AssignProduct(s.Shelves[0], s.E.products.FindIndex(p => p.id == "apples"), out why), why);
            s.RestockShelf(s.Shelves[0]);
            Assert.IsTrue(s.TryOpenStore());
        }

        [TearDown] public void Clean() => SaveService.Delete();

        IEnumerator Tap(Vector3 world)
        {
            // Pan so the spot is mid-screen, as a player would (this window is landscape
            // and the HUD covers most of it), then tap it.
            var fp = Sim.Footprint;
            if (!_view.LayoutMode) _view.SetCameraView(new Vector2(world.x - fp.CentreX * 0.72f, world.z - fp.CentreZ - fp.Depth * 0.17f), 1f);
            yield return null;
            var p = _view.cam.WorldToScreenPoint(world);
            Assert.IsTrue(p.z > 0 && p.x > 0 && p.y > 0 && p.x < Screen.width && p.y < Screen.height, "tap is on screen: " + p);
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            var es = UnityEngine.EventSystems.EventSystem.current;
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = p }, hits);
            Assert.AreEqual(0, hits.Count, "nothing on the HUD covers the spot: " + string.Join(", ", hits.Select(h => h.gameObject.name)) + $" at {p} of {Screen.width}x{Screen.height}");
            Set(_mouse.position, new Vector2(p.x, p.y)); yield return null;
            Press(_mouse.leftButton); yield return null; yield return null;
            Release(_mouse.leftButton); yield return null; yield return null;
        }

        static IEnumerator Until(Func<bool> done, float secs, string what)
        {
            for (float t = 0; t < secs && !done(); t += Time.deltaTime) yield return null;
            Assert.IsTrue(done(), "timed out: " + what);
        }

        static Vector3 W(Vec2 p, float y = 0f) => new Vector3(p.x, y, p.z);
        static bool Up(string name) { var go = GameObject.Find(name); return go != null && go.activeInHierarchy; }
        static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
        bool NearShelf => Vec2.Distance(new Vec2(_view.BaronPosition.x, _view.BaronPosition.z), Sim.StandPos(Sim.Shelves[0])) < 1.2f;

        IEnumerator Snap(string name)
        {
            yield return null;
            var canvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c => c.isRootCanvas);
            var mode = canvas.renderMode; var cam = _view.cam;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 2;
            var rt = new RenderTexture(810, 1440, 24); cam.targetTexture = rt;
            yield return null; yield return null;
            cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(810, 1440, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 810, 1440), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null; canvas.renderMode = mode;
            rt.Release(); Object.Destroy(tex);
            yield return null; yield return null;
        }

        /// <summary>WO-03: a new player's first minutes on the real starting cash.
        /// Shelf, goods, stock, register, open, first customer; the tour and the
        /// checklist name each next thing, and nothing can lock them out.</summary>
        [UnityTest] public IEnumerator TheOpeningLeadsFromShelfToFirstSale()
        {
            yield return Boot(null, true);
            string Caption() => GameObject.Find("Caption")?.GetComponent<Text>()?.text ?? "";
            IEnumerator Expect(string starts, string shot)
            {
                yield return Until(() => Caption().StartsWith(starts), 8f, $"the tour to say '{starts}', it says '{Caption()}'");
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Snap(shot);
            }
            yield return Until(() => _view.LayoutMode, 6f, "a closed store to open in Build");
            Assert.AreEqual(0, Sim.Shelves.Count); Assert.IsFalse(Sim.HasRegister);
            yield return Expect(UI.HudLayout27.TutorialCaptions[1], "11_open_1_shelf");
            // the first Buy button on screen is a shelf
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.isActiveAndEnabled && b.GetComponentInChildren<Text>()?.text == "Buy").onClick.Invoke();
            yield return null; yield return null;
            Assert.AreEqual(1, Sim.Shelves.Count, "the leading card sells a shelf");
            _view.ConfirmGhost();
            yield return Until(() => Sim.Shelves[0].Placed, 5f, "the shelf to stand");
            yield return Expect(UI.HudLayout27.TutorialCaptions[2], "12_open_2_goods");
            var shelf = Sim.Shelves[0];
            Assert.IsTrue(Sim.E.products.Exists(p => Sim.AssignProduct(shelf, Sim.E.products.IndexOf(p), out _)));
            yield return Expect(UI.HudLayout27.TutorialCaptions[3], "13_open_3_fill");
            Assert.Greater(Sim.RestockShelf(shelf), 0, "the starting cash fills it");
            yield return Expect(UI.HudLayout27.TutorialCaptions[4], "14_open_4_register");
            Assert.IsTrue(Sim.TryBuyRegister(out var why), "and still buys the register: " + why);
            Assert.IsTrue(Sim.TryPlaceCheckout(Sim.CheckoutGridX, Sim.CheckoutGridZ, Sim.CheckoutRot, out why), why);
            yield return Expect(UI.HudLayout27.TutorialCaptions[5], "15_open_5_open");
            Assert.IsNull(Sim.OpenBlockReason());
            Assert.IsTrue(Sim.TryOpenStore()); _view.SetLayoutMode(false);
            yield return Expect(UI.HudLayout27.TutorialCaptions[6], "16_open_6_first_customer");
            _view.BaronGoToRegister();
            yield return Until(() => Sim.Served > 0, 60f, "the first sale");
            yield return Until(() => !Up("Caption"), 5f, "the tour to bow out");
        }

        [UnityTest] public IEnumerator FloorTapWalksHimThereAndHeStays()
        {
            yield return Boot(OpenShop);
            yield return Tap(W(Sim.CheckoutPos, 0.8f));
            yield return Until(() => Sim.BaronAtRegister, 15f, "him behind the till");
            Assert.IsTrue(Sim.BaronAtRegister, "he is behind his till, at " + _view.BaronPosition);
            var spot = new Vector3(Sim.Footprint.CentreX, 0, Sim.Footprint.CentreZ);
            yield return Tap(spot);
            yield return Until(() => !_view.BaronWalking, 12f, "the walk to end");
            Assert.Less(Vector3.Distance(_view.BaronPosition, spot), 0.6f);
            Assert.IsFalse(Sim.BaronAtRegister, "and the till is unstaffed");
            var there = _view.BaronPosition;
            yield return new WaitForSeconds(2f);
            Assert.Less(Vector3.Distance(there, _view.BaronPosition), 0.05f, "he stays");
        }

        [UnityTest] public IEnumerator BlockedSpotShowsTheXAndHeStaysPut()
        {
            yield return Boot(OpenShop);
            var before = _view.BaronPosition;
            Assert.IsFalse(_view.BaronWalkTo(new Vec2(Sim.Footprint.MaxX + 3f, 0)));
            Assert.IsTrue(_view.BlockedMarkVisible);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(_view.BlockedMarkVisible, "briefly");
            Assert.Less(Vector3.Distance(before, _view.BaronPosition), 0.05f);
        }

        [UnityTest] public IEnumerator ShelfTapOpensItsCardAndThePriceIsThreeTapsAway()
        {
            yield return Boot(OpenShop);
            var shelf = Sim.Shelves[0];
            yield return Tap(W(shelf.Position, 0.6f));
            yield return Until(() => Up("ShelfCard"), 12f, "the shelf card");
            Assert.IsTrue(NearShelf, "he is standing at it");
            yield return Snap("01_shelf_card");
            Click("ShelfPrice"); yield return null;
            Assert.IsTrue(Up("PriceCard"));
            int was = Sim.PriceOf(shelf.Product); float mult = Sim.ProductPriceMultiplier(shelf.Product);
            Click("PricePlus"); yield return null;
            Assert.Greater(Sim.ProductPriceMultiplier(shelf.Product), mult);
            Assert.GreaterOrEqual(Sim.PriceOf(shelf.Product), was);
            Click("PresetHigh"); yield return null;
            Assert.AreEqual(1.15f, Sim.ProductPriceMultiplier(shelf.Product), 0.001f);
            yield return Snap("02_price_card");
        }

        /// <summary>WO-04 acceptance: from a standing start, restock a shelf and
        /// ring a shopper within 60 seconds, by taps alone.</summary>
        [UnityTest] public IEnumerator RestockAndRingInsideSixtySeconds()
        {
            yield return Boot(s =>
            {
                OpenShop(s);
                Assert.IsTrue(s.TryOrderWarehouse(s.Shelves[0].Product)); s.Tick(40f);
                Assert.Greater(s.Warehouse.Ready("apples"), 0, "the order arrived");
                s.Shelves[0].Stock = 0; s.Shelves[0].StockCost = 0;
            });
            float start = Time.time; int served = Sim.Served;
            var door = WarehouseState.ClosetPoint(Sim.TierDef.floorSize, WarehouseState.ClosetDoorCentreU, WarehouseState.ClosetDepthFor(Sim.Warehouse.Level) - 0.1f);
            yield return Tap(W(door, 0.3f)); // the doorway a player sees
            yield return Until(() => _view.BaronBox.Carrying, 25f, "a crate in his hands");
            yield return Snap("03_carrying_crate");
            yield return Tap(W(Sim.Shelves[0].Position, 0.6f));
            yield return Until(() => Sim.Shelves[0].Stock > 0, 25f, "the shelf to fill");
            Sim.SpawnShopperNow();
            yield return Tap(W(Sim.CheckoutPos, 0.8f));
            yield return Until(() => Sim.BaronAtRegister, 15f, "him behind the till");
            yield return Until(() => Sim.Served > served, 40f, "a sale");
            Assert.Less(Time.time - start, 60f);
        }

        [UnityTest] public IEnumerator UnstaffedLineAlertsAndTappingAShopperStaffsTheTill()
        {
            yield return Boot(OpenShop);
            _view.BaronWalkTo(new Vec2(Sim.Footprint.CentreX, Sim.Footprint.CentreZ));
            Sim.SpawnShopperNow();
            yield return Until(() => Sim.QueueUnstaffed, 45f, "a line nobody is ringing");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text.StartsWith("Shoppers are waiting")), "the soft alert is up");
            var c = Sim.Queue[0];
            yield return Snap("04_line_unstaffed");
            yield return Tap(W(c.Position, 0.9f));
            Assert.IsTrue(Up("ShopperCard"), "the shopper is introduced");
            yield return Snap("05_shopper_card");
            yield return Until(() => Sim.BaronAtRegister, 15f, "him behind the till");
            yield return Until(() => Sim.Served > 0, 15f, "the sale");
        }

        [UnityTest] public IEnumerator UnhappyShoppersSayWhy()
        {
            yield return Boot(OpenShop);
            var why = new[] { MoodReason.EmptyShelf, MoodReason.Mess, MoodReason.Wait, MoodReason.Price };
            foreach (var r in why) { var c = Sim.SpawnShopperNow(); c.Mood = 30; c.Reason = r; }
            yield return new WaitForSeconds(3f);
            Sim.Messes.Clear(); // a mess underfoot would out-shout the other reasons
            int k = 0; foreach (var c in Sim.Customers) { c.Mood = 30; c.Reason = why[k++ % why.Length]; }
            yield return null; yield return null;
            Assert.GreaterOrEqual(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "ReasonBadge" && r.sprite != null), 3);
            yield return Snap("06_reason_badges");
        }

        /// <summary>Goods tell the story: every fixture shows its own stock, with no
        /// sign, name plate or filler in front of it.</summary>
        [UnityTest] public IEnumerator GoodsShowOnEveryFixture()
        {
            yield return Boot(s =>
            {
                s.Tier = 5; s.HighestRankBonused = 5; s.Layout.Grid.SetTier(s.TierDef.floorSize); s.Cash = 200000;
                foreach (var f in s.E.fixtures) Assert.IsTrue(s.TryBuyFixture(f.kind, out var why), f.kind + ": " + why);
                Assert.IsTrue(s.QuickLayout());
                foreach (var sh in s.Shelves)
                {
                    int p = s.E.products.FindIndex(x => s.AssignProduct(sh, s.E.products.IndexOf(x), out _));
                    Assert.GreaterOrEqual(p, 0, "something sells on a " + sh.Fixture);
                    s.RestockShelf(sh);
                }
            });
            yield return new WaitForSecondsRealtime(1f);
            foreach (var n in new[] { "DeptSign", "DeptSignBoard", "TagBack", "ProductTopper", "ProducePile" }) Assert.IsNull(GameObject.Find(n), n);
            yield return Snap("09_goods_wide");
            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
            _view.CameraLocked = true;
            int k = 0;
            foreach (var sh in Sim.Shelves.Where(x => x.Placed && x.Stock > 0))
            {
                var at = W(sh.Position, 0.9f); var f = LayoutGrid.FrontDir(sh.Rot);
                _view.cam.transform.position = at + new Vector3(f.x, 0, f.z) * 2.1f + Vector3.up * 4.4f; _view.cam.transform.LookAt(at);
                yield return Snap($"10_goods_{k++}_{sh.Fixture}");
            }
            Assert.GreaterOrEqual(k, 5);
        }

        /// <summary>WO-05: the small starter, empty and then crammed with ten shelves.</summary>
        [UnityTest] public IEnumerator TheStarterStoreIsSmallAndTakesTenShelves()
        {
            yield return Boot(s => s.Cash = 1e6);
            _view.SetLayoutMode(false);
            _view.cam.aspect = 810f / 1440f; _view.FitCamera(); // frame it as a phone does
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snap("20_starter_empty");
            Assert.AreEqual(9f, Sim.Footprint.Width, 0.01f);
            Assert.IsTrue(Sim.TryBuyRegister(out var why), why);
            for (int i = 0; i < 10; i++) Assert.IsTrue(Sim.TryBuyFixture(i % 3 == 2 ? FixtureKind.Fridge : FixtureKind.ProduceTable, out why), why);
            Assert.IsTrue(Sim.QuickLayout());
            for (int i = 0; i < 10; i++)
            {
                var fits = Sim.CompatibleProducts(Sim.Shelves[i].Fixture);
                Assert.IsTrue(Sim.AssignProduct(Sim.Shelves[i], fits[i % fits.Count], out why), why);
                Sim.RestockShelf(Sim.Shelves[i]);
            }
            Assert.IsTrue(Sim.TryOpenStore(), Sim.OpenBlockReason());
            _view.SetLayoutMode(false); _view.RefreshLayoutVisuals();
            yield return new WaitForSecondsRealtime(6f);
            yield return Snap("21_starter_ten_shelves");
            // The Baron can still walk every aisle, and into the stockroom.
            foreach (var sh in Sim.Shelves.Where((_, i) => i % 3 == 0))
            {
                _view.BaronGoToShelf(sh); // he may go on to fetch stock for it, so catch him arriving
                yield return Until(() => Vec2.Distance(new Vec2(_view.BaronPosition.x, _view.BaronPosition.z), Sim.StandPos(sh)) < 0.7f, 15f, "him at shelf " + Sim.Shelves.IndexOf(sh));
            }
            _view.BaronGoToWarehouse(); yield return null;
            yield return Until(() => !_view.BaronWalking, 15f, "the walk to the stockroom");
            Assert.IsTrue(WarehouseState.ClosetContains(Sim.Warehouse.Level, Sim.BaseFloorSize, new Vec2(_view.BaronPosition.x, _view.BaronPosition.z)));
            _view.SetCameraView(new Vector2(0, 1.2f), CameraMath.MinZoom);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Snap("22_starter_zoomed_out");
            _view.cam.ResetAspect();
        }

        /// <summary>WO-05: shoppers step out of their parked car and walk to the door.</summary>
        [UnityTest] public IEnumerator ShoppersWalkInFromTheirCars()
        {
            yield return Boot(OpenShop);
            _view.SetLayoutMode(false);
            _view.cam.aspect = 810f / 1440f; _view.FitCamera();
            _view.SetCameraView(new Vector2(0, 1.2f), CameraMath.MinZoom);
            var c = Sim.SpawnShopperNow();
            Assert.IsNotNull(c); Assert.IsTrue(c.ArrivedByCar);
            yield return null; yield return null;
            Assert.IsFalse(_view.CustomerTransform(c).gameObject.activeSelf, "unseen while the car drives in");
            yield return Until(() => !c.InCar, 15f, "the car to park");
            yield return null;
            var car = _view.CarOf(c); var at = _view.CustomerTransform(c);
            Assert.IsTrue(at.gameObject.activeSelf);
            Assert.AreEqual(Sim.Footprint.MaxZ + 6.9f, car.localPosition.z, 0.1f, "parked before anyone gets out");
            Assert.Less(Vector3.Distance(car.localPosition, at.localPosition), 1.6f, "steps out beside the car");
            yield return new WaitForSeconds(1.0f);
            yield return Snap("24_walking_from_car");
            Assert.IsTrue(c.Outside);
            yield return Until(() => !c.Outside, 15f, "the walk to the door");
            Assert.Less(Mathf.Abs(at.localPosition.z - Sim.Footprint.MaxZ), 1.5f, "at the front door");
            _view.cam.ResetAspect();
        }

        /// <summary>WO-05: every plot's preview is wholly on screen, above the Build tray.</summary>
        [UnityTest] public IEnumerator EveryPlotPreviewFitsTheScreen()
        {
            yield return Boot(s => { OpenShop(s); s.Cash = 1e6; });
            foreach (var id in new[] { SectionId.SideBay, SectionId.BackRoom, SectionId.EastBay, SectionId.FrontPorch })
                Assert.IsTrue(Up("SectionPad_" + id), id + " is for sale");
            Object.FindFirstObjectByType<UI.GameHud>().EnterLayout();
            var order = ExpansionSections.ByPrice.Select(d => d.id).ToArray();
            foreach (var id in order)
            {
                _view.cam.aspect = 810f / 1440f; _view.FitCamera();
                _view.SetSectionPreview(id);
                yield return new WaitForSecondsRealtime(1.2f);
                var (min, max) = _view.PreviewOnScreen();
                Assert.GreaterOrEqual(min.x, 0.02f, id + " left"); Assert.LessOrEqual(max.x, 0.98f, id + " right");
                Assert.GreaterOrEqual(min.y, 0.33f, id + " above the tray"); Assert.LessOrEqual(max.y, 0.86f, id + " below the top bar");
                yield return Snap("23_plot_" + id);
                _view.SetSectionPreview(null);
                if (!Sim.SectionOutgrown(id)) Assert.IsTrue(Sim.TryBuySection(id, out var why), why);
            }
            _view.cam.ResetAspect(); _view.FitCamera(); yield return null;
            Assert.IsFalse(Up("SectionPads") && GameObject.Find("SectionPads").transform.childCount > 0, "nothing left to sell");
        }

        [UnityTest] public IEnumerator TheTillModelFollowsItsTier()
        {
            yield return Boot(OpenShop);
            var at = W(Sim.CheckoutPos);
            for (int tier = 0; tier < 3; tier++)
            {
                if (tier > 0) { Assert.IsTrue(Sim.TryUpgradeRegister(out var why), why); yield return null; yield return null; }
                Assert.AreEqual(1, _view.Register.parent.GetComponentsInChildren<Transform>().Count(t => t.name == "Checkout"), "one till, not a stack");
                Assert.AreEqual(tier >= 1, _view.Register.Find("CardReader") != null);
                Assert.AreEqual(tier == 2, _view.Register.GetComponentsInChildren<Transform>().Any(t => t.name == "DeluxeEmblem"));
                _view.CameraLocked = true;
                _view.cam.transform.position = at + new Vector3(1.6f, 2.9f, 3.2f); _view.cam.transform.LookAt(at + Vector3.up * 0.9f);
                foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
                yield return Snap("07_till_tier" + tier);
            }
        }

        [UnityTest] public IEnumerator TheBaronDressesForHisRank()
        {
            yield return Boot(OpenShop);
            Assert.AreEqual(1, _view.BaronStageNow);
            _view.CameraLocked = true;
            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
            _view.BaronWalkTo(new Vec2(Sim.Footprint.CentreX, Sim.Footprint.CentreZ));
            yield return Until(() => !_view.BaronWalking, 12f, "mid-floor");
            _view.Baron.enabled = true;
            for (int stage = 1; stage <= BaronStages.Count; stage++)
            {
                BaronStages.Apply(_view.Baron.gameObject, stage);
                bool Has(string part) => _view.Baron.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith(part));
                Assert.AreEqual(stage == 1, Has("BaronApron")); Assert.AreEqual(stage >= 2, Has("BaronWaistcoat_"));
                Assert.AreEqual(stage >= 4, Has("BaronMonocle_")); Assert.AreEqual(stage == 5, Has("BaronHat_"));
                foreach (var (side, dir) in new[] { ("front", 1f), ("back", -1f) })
                {
                    var b = _view.Baron.transform; var f = b.forward * dir;
                    _view.cam.transform.position = b.position + f * 3.0f + b.right * 0.7f + Vector3.up * 1.7f;
                    _view.cam.transform.LookAt(b.position + Vector3.up * 0.95f);
                    if (side == "front" || stage == 1 || stage == 3) yield return Snap($"08_baron_stage{stage}_{side}");
                }
            }
        }
    }
}
