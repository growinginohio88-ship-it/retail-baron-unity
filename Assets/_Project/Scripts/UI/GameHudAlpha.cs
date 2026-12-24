using System;
using System.Collections.Generic;
using RetailBaron.Feel;
using RetailBaron.Simulation;
using RetailBaron.Store;
using UnityEngine;
using UnityEngine.UI;

namespace RetailBaron.UI
{
    /// <summary>
    /// The cards behind the alpha's taps: the shelf card the Baron opens when he
    /// reaches a shelf (WO-04), the price card (WO-09), the shopper card (WO-08)
    /// and the crate pill / warehouse picker. One bottom lane, one card at a time;
    /// any new order to the Baron closes the last card.
    /// </summary>
    public partial class GameHud
    {
        const float LaneY = 236f; // just above the dock

        RectTransform _shelfCard, _priceCard, _shopperCard, _cratePill, _cratePicker;
        Text _shelfTitle, _shelfSub, _shopperTitle, _shopperBody, _crateText, _cratePickerTitle;
        Text _priceTitle, _priceBig, _priceMath, _priceHintText;
        UiButton _shelfRestock, _priceMinus, _pricePlus, _priceLock;
        Slider _priceSlider;
        readonly List<UiButton> _priceScopes = new List<UiButton>(), _crateButtons = new List<UiButton>();
        readonly UiButton[] _pricePresets = new UiButton[3];
        Shelf _cardShelf;
        ProductDef _priceProduct;
        Customer _cardShopper;
        float _shopperCardT;
        int _priceScope; // 0 this product, 1 its department, 2 the whole store
        string _crateKey = "";
        bool _alphaHooked, _wasUnstaffed;

        static readonly Color Refusal = new Color(1f, 0.62f, 0.55f);

        RectTransform LaneCard(string name, float height)
        {
            // RB-B02.6 (WO-10): unified Baron Deco gold-rimmed cream card with candy accent top bar.
            var p = UiKit.RimmedPanel(name, _safe, Palette.Cream);
            UiKit.Shadow(p, 8, 0.45f);
            p.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, LaneY), new Vector2(-32, height));
            var stripe = UiKit.Panel("AccentStripe", p.transform, Palette.Candy);
            stripe.raycastTarget = false;
            stripe.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -3), new Vector2(-6, 10));
            p.gameObject.SetActive(false);
            return p.rectTransform;
        }

        static Text TopLine(RectTransform card, string name, int size, Color color, bool display, float top, float height, float right = 130f)
        {
            var t = UiKit.Label(name, card, "", size, color, display);
            t.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(28, -top), new Vector2(-28 - right, height));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = size;
            return t;
        }

        static RectTransform ButtonRow(RectTransform card, float bottom, float height)
        {
            var row = UiKit.Rect("Row", card);
            row.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, bottom), new Vector2(-40, height));
            UiKit.HStack(row, 10);
            return row;
        }

        void CloseButton(RectTransform card)
        {
            var close = UiKit.Button("Close", card, "\u2715", Palette.Candy, CloseCards, 34);
            ((RectTransform)close.transform).Anchor(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -12), new Vector2(88, 88));
        }

        void BuildAlphaCards()
        {
            // ---- shelf card
            _shelfCard = LaneCard("ShelfCard", 262);
            _shelfTitle = TopLine(_shelfCard, "Title", 42, Palette.InkNavy, true, 16, 56);
            _shelfSub = TopLine(_shelfCard, "Sub", 29, Palette.InkNavy, false, 72, 44);
            CloseButton(_shelfCard);
            var row = ButtonRow(_shelfCard, 18, 116);
            _shelfRestock = UiKit.Button("ShelfRestock", row, "Restock", Palette.Go, () => RestockShelfWithFeedback27(_cardShelf), 30);
            _shelfRestock.OnRefused = () => { Toast(HudLayout27.RestockReason(game.Sim, _cardShelf) ?? "That shelf can't be restocked", Refusal, true); Feedback(false, false); };
            UiKit.Button("ShelfPrice", row, "Price", Palette.GoldDeep, () => { if (_cardShelf != null) OpenPriceCard(_cardShelf.Product); }, 30);
            UiKit.Button("ShelfGoods", row, "Goods", Palette.MaroonBright, () => { var sh = _cardShelf; CloseCards(); OpenPicker21(sh, true); }, 30);
            UiKit.Button("ShelfMove", row, "Move", Palette.MaroonBright, () => { var sh = _cardShelf; CloseCards(); EnterLayout(); store.BeginPlaceShelf(sh); }, 30);
            UiKit.Button("ShelfSell", row, "Sell", Palette.Cream, () => SellShelfFromCard(_cardShelf), 30);

            // ---- price card
            _priceCard = LaneCard("PriceCard", 640);
            _priceTitle = TopLine(_priceCard, "Title", 40, Palette.InkNavy, true, 14, 54);
            _priceHintText = TopLine(_priceCard, "Hint", 29, Palette.Candy, true, 68, 42);
            CloseButton(_priceCard);
            _priceMinus = UiKit.Button("PriceMinus", _priceCard, "\u2212", Palette.MaroonBright, () => NudgePrice(-1), 80);
            ((RectTransform)_priceMinus.transform).Anchor(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -124), new Vector2(210, 150));
            _pricePlus = UiKit.Button("PricePlus", _priceCard, "+", Palette.Go, () => NudgePrice(1), 80);
            ((RectTransform)_pricePlus.transform).Anchor(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -124), new Vector2(210, 150));
            _priceMinus.OnRefused = () => { Toast("That's the lowest price allowed", Refusal, true); Feedback(false); };
            _pricePlus.OnRefused = () => { Toast("That's the highest price allowed", Refusal, true); Feedback(false); };
            _priceBig = UiKit.Label("PriceBig", _priceCard, "", 92, Palette.BaronRed, true, TextAnchor.MiddleCenter);
            _priceBig.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -116), new Vector2(-520, 106));
            _priceMath = UiKit.Label("PriceMath", _priceCard, "", 27, Palette.InkNavySoft, true, TextAnchor.MiddleCenter);
            _priceMath.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -222), new Vector2(-500, 56));
            _priceMath.resizeTextForBestFit = true; _priceMath.resizeTextMinSize = 20; _priceMath.resizeTextMaxSize = 27;
            BuildPriceSlider();
            var scopes = ButtonRow(_priceCard, 146, 84);
            string[] scopeNames = { "This item", "Department", "Whole store" };
            for (int i = 0; i < 3; i++) { int v = i; _priceScopes.Add(UiKit.Button("Scope" + i, scopes, scopeNames[i], Palette.Cream, () => { _priceScope = v; Feedback(true, false); RefreshPriceCard(); }, 27)); }
            var presets = ButtonRow(_priceCard, 20, 112);
            for (int i = 0; i < 3; i++)
            {
                var strategy = (PriceStrategy)(i + 1);
                _pricePresets[i] = UiKit.Button("Preset" + strategy, presets, strategy.ToString(), Palette.MaroonBright, () => ApplyPreset(strategy), 30);
            }
            _priceLock = UiKit.Button("PriceLock", presets, "Lock", Palette.Cream, () =>
            {
                var s = game.Sim; bool locked = !s.PriceLocked(_priceProduct);
                s.SetPriceLock(_priceProduct, locked);
                Toast(locked ? _priceProduct.name + " price is yours — the manager won't touch it" : _priceProduct.name + " price can be managed again", Palette.GoldDeep, true);
                Feedback(true, false); RefreshPriceCard();
            }, 27);

            // ---- shopper card
            _shopperCard = LaneCard("ShopperCard", 206);
            _shopperTitle = TopLine(_shopperCard, "Title", 40, Palette.InkNavy, true, 16, 54);
            _shopperBody = TopLine(_shopperCard, "Body", 30, Palette.InkNavy, false, 72, 118, 40);
            _shopperBody.fontStyle = FontStyle.Bold;
            CloseButton(_shopperCard);

            // ---- the crate in his hands
            _cratePill = LaneCard("CratePill", 104);
            _crateText = UiKit.Label("Text", _cratePill, "", 32, Palette.InkNavy, true);
            _crateText.rectTransform.Stretch(28, 230, 8, 8);
            _crateText.resizeTextForBestFit = true; _crateText.resizeTextMinSize = 20; _crateText.resizeTextMaxSize = 32;
            var drop = UiKit.Button("DropBox", _cratePill, "Put back", Palette.MaroonBright, () =>
            {
                store.BaronDrop();
                Toast("Crate put back. Nothing is lost.", Palette.InkNavySoft, true);
                Feedback(true, false);
            }, 27);
            ((RectTransform)drop.transform).Anchor(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(200, 80));

            // ---- warehouse picker
            _cratePicker = LaneCard("CratePicker", 190);
            _cratePickerTitle = TopLine(_cratePicker, "Title", 32, Palette.InkNavy, true, 8, 52, 28);
        }

        void BuildPriceSlider()
        {
            var bar = UiKit.Panel("PriceSlider", _priceCard, Palette.BurgundyDeep, UiKit.PillSprite);
            bar.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -318), new Vector2(-110, 30));
            var handle = UiKit.Panel("Handle", bar.transform, Palette.Gold, UiKit.CircleSprite);
            handle.type = Image.Type.Simple;
            handle.rectTransform.Anchor(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74, 44)); // the Slider stretches it to the bar: 30 + 44
            _priceSlider = bar.gameObject.AddComponent<Slider>();
            _priceSlider.targetGraphic = handle; _priceSlider.handleRect = handle.rectTransform;
            _priceSlider.onValueChanged.AddListener(v =>
            {
                if (_priceProduct == null) return;
                float step = game.Sim.E.priceStep, want = Mathf.Round(v / step) * step;
                if (Mathf.Abs(want - game.Sim.ProductPriceMultiplier(_priceProduct)) > step * 0.5f) SetPriceByHand(_priceProduct, want);
            });
        }

        void HookAlpha()
        {
            if (_alphaHooked || store == null) return;
            _alphaHooked = true;
            store.BaronOrdered += CloseCards;
            store.BaronArrivedShelf += OpenShelfCard;
            store.CustomerTapped += OpenShopperCard;
            store.BaronStocked += (shelf, units) => Toast($"+{units} {shelf.Product.name} on the shelf", Palette.Go);
            store.BaronArrivedWarehouse += () =>
            {
                if (store.BaronBox.Carrying) Toast($"Got the {store.BaronCarryProduct?.name}. Tap its shelf!", Palette.GoldDeep);
            };
        }

        void CloseCards()
        {
            foreach (var c in new[] { _shelfCard, _priceCard, _shopperCard }) if (c != null) c.gameObject.SetActive(false);
            _cardShelf = null; _priceProduct = null; _cardShopper = null;
            if (_pickerFromTap) { ClosePicker21(); _pickerFromTap = false; }
        }

        // ------------------------------------------------------------------ shelf card
        void OpenShelfCard(Shelf shelf)
        {
            if (shelf == null || (_modal != null && _modal.gameObject.activeSelf)) return;
            CloseCards();
            if (shelf.Product == null) { OpenPicker21(shelf, true); return; } // nothing to restock or price yet
            _cardShelf = shelf;
            RefreshShelfCard();
            _shelfCard.gameObject.SetActive(true);
            AudioDirector.Instance?.Play(Sfx.Tap);
        }

        void RefreshShelfCard()
        {
            var s = game.Sim; var sh = _cardShelf;
            _shelfTitle.text = sh.Product.name;
            _shelfSub.text = $"{sh.Stock} of {sh.MaxStock} on the shelf  ·  sells at {UiKit.Money(s.PriceOf(sh.Product))}  ·  {s.Warehouse.Ready(sh.Product.id)} in the warehouse";
            _shelfRestock.interactable = HudLayout27.CanRestock(s, sh);
            _shelfRestock.Highlight = _shelfRestock.interactable && sh.Stock <= sh.MaxStock / 4;
        }

        void SellShelfFromCard(Shelf shelf)
        {
            if (shelf == null) return;
            var def = game.Sim.FixtureDefOf(shelf.Fixture);
            string name = StoreSimulation.FixtureLabel(shelf.Fixture);
            ShowModal("Sell this shelf?", $"The {name} sells for {UiKit.Money(def != null ? def.cost / 2 : 0)}. Its goods go back to the warehouse.", "Sell it", () =>
            {
                CloseCards();
                if (game.Sim.TrySellFixture(shelf, out var why)) { store.RefreshLayoutVisuals(); _traySeenKey = ""; Toast($"Sold the {name}", Palette.Go); Feedback(true); }
                else { Toast(why ?? "Can't sell that", Refusal, true); Feedback(false); }
            }, "Keep it");
        }

        // ------------------------------------------------------------------ price card
        void OpenPriceCard(ProductDef product)
        {
            if (product == null) return;
            CloseCards();
            _priceProduct = product; _priceScope = 0;
            RefreshPriceCard();
            _priceCard.gameObject.SetActive(true);
            Feedback(true, false);
        }

        /// <summary>A price set by hand is the player's: with a manager pricing the
        /// store it locks, so the next review can't undo it.</summary>
        void SetPriceByHand(ProductDef product, float mult)
        {
            var s = game.Sim;
            s.SetProductPrice(product, mult);
            if (s.ManagerPricing != PriceStrategy.Off) s.SetPriceLock(product, true);
            RefreshPriceCard();
        }

        void NudgePrice(int steps)
        {
            if (_priceProduct == null) return;
            SetPriceByHand(_priceProduct, game.Sim.ProductPriceMultiplier(_priceProduct) + steps * game.Sim.E.priceStep);
            Feedback(true, false);
        }

        void ApplyPreset(PriceStrategy strategy)
        {
            var s = game.Sim; var p = _priceProduct;
            if (p == null) return;
            if (_priceScope == 0) SetPriceByHand(p, StoreSimulation.StrategyMult(strategy));
            else
            {
                int dept = s.DeptIndexOfProduct(p);
                s.ApplyPriceStrategy(strategy, null, _priceScope == 1 ? dept : (int?)null);
                Toast((_priceScope == 1 ? s.E.departments[dept].name : "The whole store") + " priced " + strategy.ToString().ToLowerInvariant() + ". Locked prices stayed put.", Palette.GoldDeep, true);
            }
            Feedback(true, false); RefreshPriceCard();
        }

        void RefreshPriceCard()
        {
            var s = game.Sim; var p = _priceProduct;
            if (s == null || p == null) return;
            float m = s.ProductPriceMultiplier(p);
            int price = s.PriceOf(p);
            bool locked = s.PriceLocked(p);
            _priceTitle.text = p.name + (locked ? "  (locked)" : s.ManagerPricing != PriceStrategy.Off && s.ManagerOnDuty ? "  (manager prices this)" : "");
            _priceBig.text = UiKit.Money(price);
            _priceMath.text = $"Costs {UiKit.Money(p.unitCost)}  ·  you keep {UiKit.Money(price - p.unitCost)}\n{m * 100:0}% of list price";
            _priceHintText.text = s.PriceHint(p);
            _priceHintText.color = m <= StoreSimulation.BalkPriceMult && price > p.unitCost ? Palette.Go : Palette.Candy;
            _priceMinus.interactable = m > s.E.priceMinMult + 0.001f;
            _pricePlus.interactable = m < s.E.priceMaxMult - 0.001f;
            _priceSlider.minValue = s.E.priceMinMult; _priceSlider.maxValue = s.E.priceMaxMult;
            _priceSlider.SetValueWithoutNotify(m);
            for (int i = 0; i < 3; i++)
            {
                _priceScopes[i].SetColor(i == _priceScope ? Palette.GoldDeep : Palette.Cream);
                _pricePresets[i].SetColor(_priceScope == 0 && Mathf.Approximately(m, StoreSimulation.StrategyMult((PriceStrategy)(i + 1))) ? Palette.GoldDeep : Palette.MaroonBright);
            }
            _priceLock.SetText(locked ? "Unlock" : "Lock");
        }

        /// <summary>Prices sheet: hand the whole store's pricing to the manager.</summary>
        void ManagerPricingCard()
        {
            ChoiceCard28("Manager pricing", "", new[] { "Off", "Low", "Balanced", "High" },
                () => (int)game.Sim.ManagerPricing, v => game.Sim.ManagerPricing = (PriceStrategy)v,
                () =>
                {
                    var s = game.Sim;
                    if (!s.HasManager) return "Hire a manager in Staff and they'll set prices for you.";
                    if (s.ManagerPricing == PriceStrategy.Off) return "Off. You set every price yourself.";
                    if (!s.ManagerOnDuty) return "Your manager is off duty. Prices hold until they're back.";
                    return $"{s.ManagerPriceChanges} price changes so far. Locked prices are never touched.";
                });
        }

        /// <summary>Upgrades sheet: the till's three tiers.</summary>
        void RegisterTierCard()
        {
            var card = Card(220);
            var name = TopLine(card, "Name", 40, Palette.InkNavy, true, 14, 54, 330);
            var blurb = TopLine(card, "Blurb", 29, Palette.InkNavySoft, false, 70, 130, 330);
            var buy = UiKit.Button("UpgradeTill", card, "", Palette.GoldDeep, () =>
            {
                if (game.Sim.TryUpgradeRegister(out var why)) { Toast(StoreSimulation.RegisterTiers[game.Sim.RegisterTier].name + " installed!", Palette.Go); Feedback(true); game.Save(); }
                else { Toast(why, Refusal, true); Feedback(false); }
                RefreshSheet28();
            }, 34);
            ((RectTransform)buy.transform).Anchor(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(270, 120));
            buy.OnRefused = () => { Toast("You already own the finest till in town.", Palette.InkNavySoft, true); Feedback(false); };
            _sheetRefresh.Add(() =>
            {
                var tiers = StoreSimulation.RegisterTiers; int tier = game.Sim.RegisterTier; bool top = tier >= tiers.Length - 1;
                name.text = "Your till: " + tiers[tier].name;
                blurb.text = top ? tiers[tier].blurb : "Next: " + tiers[tier + 1].name + ". " + tiers[tier + 1].blurb;
                buy.SetText(top ? "MAX" : UiKit.Money(tiers[tier + 1].cost));
                buy.interactable = !top;
                buy.Highlight = !top && game.Sim.HasRegister && game.Sim.Cash >= tiers[tier + 1].cost;
            });
        }

        // ------------------------------------------------------------------ shopper card
        void OpenShopperCard(Customer c)
        {
            CloseCards();
            _cardShopper = c; _shopperCardT = 6f;
            RefreshShopperCard();
            _shopperCard.gameObject.SetActive(true);
            AudioDirector.Instance?.Play(Sfx.Tap);
        }

        static string WhyText(MoodReason why) =>
            why == MoodReason.EmptyShelf ? "found an empty shelf" : why == MoodReason.Mess ? "walked past a mess"
            : why == MoodReason.Wait ? "tired of waiting to pay" : why == MoodReason.Price ? "thinks the prices are high" : null;

        void RefreshShopperCard()
        {
            var c = _cardShopper;
            _shopperTitle.text = StoreSimulation.ShopperName(c) + "  ·  " + StoreSimulation.ProfileName(c.Archetype);
            string mood = StoreSimulation.BandFor(c) == MoodBand.Leaving ? "About to leave" : StoreSimulation.BandFor(c).ToString();
            string why = StoreSimulation.BandFor(c) == MoodBand.Happy ? null : WhyText(c.ReasonNow);
            string doing = c.Phase == CustomerPhase.Queued ? "waiting to pay" : c.Phase == CustomerPhase.Scanning ? "being rung up" : "shopping";
            _shopperBody.text = $"{mood} ({c.MoodNow:0}%)" + (why != null ? ": " + why : "")
                + $"\nBasket: {(c.Items == 0 ? "empty" : c.Items == 1 ? "1 item" : c.Items + " items")}, {doing}";
        }

        // ------------------------------------------------------------------ the opening (WO-03)
        OpeningStep _steeredFor = OpeningStep.Done;

        /// <summary>The tray follows the opening: a shelf the player can afford first,
        /// the register once a shelf is filled. Their own tab choice stands in between.</summary>
        void SteerOpeningTab(bool force)
        {
            var s = game.Sim;
            var step = OpeningFlow.StepFor(s);
            if (!force && step == _steeredFor) return;
            _steeredFor = step;
            int tab = -1;
            if (step == OpeningStep.BuyRegister || step == OpeningStep.PlaceRegister || (s.SetupDone && !s.RegisterPlaced)) tab = 3;
            else if (step == OpeningStep.PlaceShelf && !s.SetupDone)
            {
                if (s.Shelves.Count > 0) tab = RailCategory28(s.Shelves[0].Fixture);
                else
                    foreach (var f in s.E.fixtures)
                        if (f.kind != FixtureKind.CashRegister && s.FixtureLockedReason(f.kind) == null && s.FixtureCost(f.kind) <= s.Cash) { tab = RailCategory28(f.kind); break; }
            }
            if (tab >= 0) { _trayTab = tab; _traySeenKey = ""; }
        }

        // ------------------------------------------------------------------ per frame
        void UpdateAlpha(StoreSimulation s, float dt)
        {
            if (store == null || _shelfCard == null) return;
            if (store.LayoutMode && !s.SetupDone) SteerOpeningTab(false);
            // Shoppers, parking and light mean nothing before the doors first open.
            if (_demandBg != null && _demandBg.gameObject.activeSelf != s.SetupDone) _demandBg.gameObject.SetActive(s.SetupDone);
            HookAlpha();
            bool tour = _tutStep27 >= 0 && _tutCard27 != null && _tutCard27.gameObject.activeSelf;
            float lane = tour ? LaneY + 204f : LaneY; // the tour card keeps the dock's shoulder
            bool blocked = _open != SheetKind.None || _visiting != null || store.LayoutMode || (_menu21 != null && _menu21.gameObject.activeSelf);

            if (_cardShelf != null && (blocked || !s.Shelves.Contains(_cardShelf) || !_cardShelf.Placed || _cardShelf.Product == null)) CloseCards();
            if (_priceProduct != null && blocked) CloseCards();
            if (_cardShopper != null)
            {
                _shopperCardT -= dt;
                if (blocked || _shopperCardT <= 0 || !s.Customers.Contains(_cardShopper)) CloseCards();
            }
            if (_cardShelf != null) RefreshShelfCard();
            if (_priceProduct != null) RefreshPriceCard();
            if (_cardShopper != null) RefreshShopperCard();

            // POLISH #1 (D2): staff may have used the claimed goods since pick-up.
            store.RevalidateBaronClaim();
            bool cardUp = _cardShelf != null || _priceProduct != null || _cardShopper != null || (_picker21 != null && _picker21.gameObject.activeSelf);
            bool carrying = store.BaronBox.Carrying;
            Show(_cratePill, carrying && !blocked && !cardUp);
            Show(_cratePicker, !carrying && store.BaronNearWarehouse && !store.BaronWalking && !blocked && !cardUp);
            if (carrying) _crateText.text = $"{store.BaronCarryProduct?.name} x{store.BaronBox.Units}. Tap its shelf.";
            if (_cratePicker.gameObject.activeSelf) RefreshCratePicker(s);
            foreach (var c in new[] { _shelfCard, _priceCard, _shopperCard, _cratePill, _cratePicker })
                if (!Mathf.Approximately(c.anchoredPosition.y, lane)) c.anchoredPosition = new Vector2(0, lane);

            // One soft chime when a line forms and nobody is ringing; the words
            // sit in the advice line (Bottleneck) until someone does.
            bool unstaffed = s.QueueUnstaffed;
            if (unstaffed && !_wasUnstaffed) AudioDirector.Instance?.Play(Sfx.Door, 0, 0.45f);
            _wasUnstaffed = unstaffed;
        }

        static void Show(RectTransform rt, bool on) { if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on); }

        void RefreshCratePicker(StoreSimulation s)
        {
            var products = s.BaronCarryProducts();
            string key = products.Count + ":";
            foreach (var p in products) key += p.id + s.Warehouse.Ready(p.id) + ";";
            if (key == _crateKey) return;
            _crateKey = key;
            foreach (var b in _crateButtons) Destroy(b.gameObject);
            _crateButtons.Clear();
            _cratePickerTitle.text = products.Count == 0 ? "No crates ready. Order more in Stock." : "Which crate?";
            float w = Mathf.Min(300f, (1080f - 48f - (products.Count + 1) * 12f) / Mathf.Max(1, products.Count));
            for (int i = 0; i < products.Count; i++)
            {
                var p = products[i];
                var btn = UiKit.Button("Pick_" + p.id, _cratePicker, $"{p.name} x{s.Warehouse.Ready(p.id)}", Palette.GoldDeep, () => Feedback(store.BaronPickUp(p) > 0, false), 28);
                ((RectTransform)btn.transform).Anchor(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(24 + i * (w + 12), 18), new Vector2(w, 104));
                _crateButtons.Add(btn);
            }
        }
    }
}
