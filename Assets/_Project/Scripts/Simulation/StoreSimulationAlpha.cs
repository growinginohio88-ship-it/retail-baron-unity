using System;
using System.Collections.Generic;
using System.Linq;

namespace RetailBaron.Simulation
{
    /// <summary>How a shopper feels, in the order it goes wrong.</summary>
    public enum MoodBand { Happy, Content, Annoyed, Leaving }

    /// <summary>What soured (or pleased) a shopper most recently: the icon over their head.</summary>
    public enum MoodReason { None, EmptyShelf, Mess, Wait, Price }

    /// <summary>Store-wide / department / product price presets. Off = the player sets prices.</summary>
    public enum PriceStrategy { Off = 0, Low = 1, Balanced = 2, High = 3 }

    public sealed class RegisterTierDef
    {
        public string name; public string blurb; public int cost; public float speed;
    }

    /// <summary>
    /// Alpha core loop (WO-04/07/08/09): the staffed till, register tiers, live
    /// shopper moods with a reason, the reputation explainer and price automation.
    /// Everything runs on the existing queue, ledger and pricing paths.
    /// </summary>
    public sealed partial class StoreSimulation
    {
        // ---------------------------------------------------------------- register tiers (WO-07)
        public static readonly RegisterTierDef[] RegisterTiers =
        {
            new RegisterTierDef { name = "Mechanical Till", cost = 0, speed = 1f, blurb = "Cream enamel and black keys. Honest work." },
            new RegisterTierDef { name = "Brass Register", cost = 400, speed = 1.25f, blurb = "Brass, candy-apple red and a receipt printer. Rings 25% faster." },
            new RegisterTierDef { name = "Baron Deluxe", cost = 1800, speed = 1.6f, blurb = "The gold emblem till. Rings 60% faster." },
        };
        public int RegisterTier => Math.Max(0, Math.Min(RegisterTiers.Length - 1, Sandbox.RegisterTier));
        public float RegisterSpeed => RegisterTiers[RegisterTier].speed;

        public bool TryUpgradeRegister(out string reason)
        {
            reason = null;
            if (!HasRegister) { reason = "Buy a cash register first."; return false; }
            if (RegisterTier >= RegisterTiers.Length - 1) { reason = "You already own the finest till in town."; return false; }
            int cost = RegisterTiers[RegisterTier + 1].cost;
            if (Cash < cost) { reason = "Not enough cash for the " + RegisterTiers[RegisterTier + 1].name + " ($" + cost + ")."; return false; }
            double before = Cash;
            Cash = RoundMoney(Cash - cost);
            WarnIfBreach(before, cost);
            Sandbox.RegisterTier = RegisterTier + 1;
            OnRegisterChanged?.Invoke();
            return true;
        }

        // ---------------------------------------------------------------- the Baron behind the till (WO-07)
        /// <summary>The owner rings faster than a new hire.</summary>
        public const float BaronScanFactor = 0.6f;
        readonly CashierJob _baronJob = new CashierJob();
        public bool BaronAtRegister { get; private set; }
        public bool BaronRinging => _baronJob.Busy;
        public float BaronScanTime => ScanTime * BaronScanFactor;

        /// <summary>The view reports where the Baron really is. Stepping away puts
        /// a half-rung shopper back at the front of the line, patience intact.</summary>
        public void SetBaronAtRegister(bool at)
        {
            at = at && RegisterPlaced;
            if (BaronAtRegister == at) return;
            BaronAtRegister = at;
            if (!at) ReleaseBaronJob();
        }

        void ReleaseBaronJob()
        {
            if (_baronJob.Customer != null && _baronJob.Customer.Phase == CustomerPhase.Scanning)
                _baronJob.Customer.Phase = CustomerPhase.Queued;
            _baronJob.Customer = null; _baronJob.T = 0;
        }

        /// <summary>Shoppers are waiting and nobody is working the till.</summary>
        public bool QueueUnstaffed => !BaronAtRegister && OnDutyCount(StaffRole.Cashier) == 0
            && Queue.Any(q => q.Phase == CustomerPhase.Queued);

        void TickBaronTill(float dt)
        {
            if (!RegisterPlaced) { if (BaronAtRegister) SetBaronAtRegister(false); return; }
            if (!BaronAtRegister) return;
            if (_baronJob.Customer == null)
            {
                var next = Queue.FirstOrDefault(q => q.Phase == CustomerPhase.Queued);
                if (next == null) return;
                _baronJob.Customer = next; _baronJob.T = 0;
                next.TillIndex = 0; next.Route.Clear(); next.Phase = CustomerPhase.Scanning;
            }
            _baronJob.T += dt;
            if (_baronJob.T < BaronScanTime) return;
            var c = _baronJob.Customer;
            _baronJob.Customer = null; _baronJob.T = 0;
            Checkout(c, false);
        }

        // ---------------------------------------------------------------- shopper profiles (WO-08)
        /// <summary>From Rank 2 part of the Regular crowd shows a sharper character.
        /// Uses the same roll, so the spawn sequence is unchanged.</summary>
        ShopperArchetype ProfileForRoll(double roll)
        {
            var a = ArchetypeForRoll(roll);
            if (Tier < 2 || a != ShopperArchetype.Regular) return a;
            if (roll < 0.10) return ShopperArchetype.BargainHunter;
            if (roll < 0.18) return ShopperArchetype.Picky;
            if (roll < 0.26) return ShopperArchetype.CleanFreak;
            return a;
        }

        public static string ProfileName(ShopperArchetype a)
        {
            switch (a)
            {
                case ShopperArchetype.Browser: return "Browser";
                case ShopperArchetype.Family: return "Family Shopper";
                case ShopperArchetype.Hurried: return "Rushed";
                case ShopperArchetype.BigSpender: return "Big Spender";
                case ShopperArchetype.Picky: return "Picky";
                case ShopperArchetype.CleanFreak: return "Clean Freak";
                case ShopperArchetype.BargainHunter: return "Bargain Hunter";
                default: return "Regular";
            }
        }

        static readonly string[] ShopperNames =
        {
            "Ada", "Ben", "Cleo", "Dev", "Elsie", "Femi", "Gus", "Hana", "Ivy", "Jonah", "Kit", "Lena",
            "Milo", "Nell", "Omar", "Pia", "Quinn", "Rosa", "Sam", "Tess", "Uma", "Vic", "Wren", "Yusuf",
        };
        public static string ShopperName(Customer c) => ShopperNames[Math.Abs(c.Look) % ShopperNames.Length];

        static float PriceSensitivity(ShopperArchetype a) =>
            a == ShopperArchetype.BigSpender ? 0f : a == ShopperArchetype.BargainHunter ? 2f : 1f;
        static float MessSensitivity(ShopperArchetype a) =>
            a == ShopperArchetype.CleanFreak ? 3f : a == ShopperArchetype.Regular ? 0.6f : 1f;
        static float EmptyShelfSting(ShopperArchetype a) =>
            a == ShopperArchetype.Picky ? 38f : a == ShopperArchetype.Regular ? 18f : 25f;

        /// <summary>Above this multiple of list price some shoppers put the item back.</summary>
        public const float BalkPriceMult = 1.10f;
        const float MessNoticeRadius = 1.4f;

        public static MoodBand BandFor(Customer c)
        {
            if (c.Angry) return MoodBand.Leaving;
            float m = c.MoodNow;
            return m >= 65f ? MoodBand.Happy : m >= 45f ? MoodBand.Content : m >= 20f ? MoodBand.Annoyed : MoodBand.Leaving;
        }

        static void Sour(Customer c, float amount, MoodReason why)
        {
            if (c.IsThief || amount <= 0) return;
            c.Mood = Math.Max(0f, c.Mood - amount);
            c.Reason = why;
        }

        static void Please(Customer c, float amount)
        {
            c.Mood = Math.Min(100f, c.Mood + amount);
            if (c.Mood >= 65f) c.Reason = MoodReason.None;
        }

        /// <summary>Standing next to a mess sours a shopper for as long as it lasts.</summary>
        void TickMoods(float dt)
        {
            if (Messes.Count == 0) return;
            foreach (var c in Customers)
            {
                if (c.IsThief || c.Phase == CustomerPhase.Gone) continue;
                foreach (var m in Messes)
                    if (Vec2.Distance(c.Position, m.Position) <= MessNoticeRadius)
                    { Sour(c, 5f * MessSensitivity(c.Archetype) * dt, MoodReason.Mess); break; }
            }
        }

        /// <summary>The shopper looks at the price tag. True = puts it back.</summary>
        bool BalksAtPrice(Customer c, Shelf s)
        {
            if (c.IsThief) return false;
            float sens = PriceSensitivity(c.Archetype);
            // The player's own dial only: the Premium upgrade and franchise bonus
            // already cost footfall through DemandFactor, never twice.
            float mult = ProductPriceMultiplier(s.Product);
            if (sens <= 0f) return false;
            if (mult <= 0.95f) { Please(c, 4f * sens); return false; }
            if (mult <= BalkPriceMult) return false;
            Sour(c, (mult - 1f) * 70f * sens, MoodReason.Price);
            float chance = Math.Min(0.6f, (mult - BalkPriceMult) * 1.5f * sens);
            return ((c.Look / 7 + c.Items * 31) % 100) / 100f < chance; // stable per shopper, no extra roll
        }

        /// <summary>An unhappy shopper skips the rest of the list, one shelf at a time.</summary>
        static void ShortenListIfUnhappy(Customer c)
        {
            if (c.IsThief || c.Targets.Count == 0) return;
            var band = BandFor(c);
            if (band == MoodBand.Leaving) c.Targets.Clear();
            else if (band == MoodBand.Annoyed) c.Targets.RemoveAt(c.Targets.Count - 1);
        }

        // ---------------------------------------------------------------- reputation movers (WO-08)
        public enum RepCause { HappySale, Vip, Walkout, EmptyShelf, EmptyHanded, Thief }
        readonly float[] _repMoved = new float[Enum.GetValues(typeof(RepCause)).Length];
        const float RepMemorySecs = 180f;

        void MoveRep(float delta, RepCause cause)
        {
            float before = Rep;
            Rep = Math.Max(0, Math.Min(100, Rep + delta));
            _repMoved[(int)cause] += Rep - before;
        }

        void FadeRepMemory(float dt)
        {
            float k = (float)Math.Exp(-dt / RepMemorySecs);
            for (int i = 0; i < _repMoved.Length; i++) _repMoved[i] *= k;
        }

        /// <summary>Plain-English reasons Reputation is moving, biggest first.</summary>
        public List<string> RepMovers()
        {
            var lines = new List<(float weight, string text)>();
            void Event(RepCause cause, string up, string down)
            {
                float v = _repMoved[(int)cause];
                if (v > 0.2f && up != null) lines.Add((v, "+ " + up));
                else if (v < -0.2f && down != null) lines.Add((-v, "\u2212 " + down));
            }
            Event(RepCause.HappySale, "Happy shoppers are paying and leaving pleased", null);
            Event(RepCause.Vip, "A VIP told the town about you", null);
            Event(RepCause.Thief, "You caught a thief", null);
            Event(RepCause.Walkout, null, "Shoppers walked out: nobody rang them up in time");
            Event(RepCause.EmptyShelf, null, "Shoppers found empty shelves");
            Event(RepCause.EmptyHanded, null, "Unhappy shoppers left empty-handed");

            float clean = CleanlinessDriftPerSec * RepMemorySecs;
            if (clean < -0.2f) lines.Add((-clean, Messes.Count > 0
                ? "\u2212 Clean freaks unhappy: " + Messes.Count + (Messes.Count == 1 ? " mess" : " messes") + " on the floor"
                : "\u2212 The floor needs a tidy"));
            else if (clean > 0.2f) lines.Add((clean, "+ Shoppers love a spotless store"));

            var stocked = Shelves.Where(s => s.Placed && s.Assigned).ToList();
            if (stocked.Count > 0)
            {
                float avg = stocked.Average(s => ProductPriceMultiplier(s.Product)) * GlobalPriceMult;
                if (avg > 1.10f) lines.Add((3f, "\u2212 Prices feel high"));
                else if (avg <= 1.02f && stocked.Any(s => s.Stock > 0)) lines.Add((1f, "+ Fair prices"));
                if (stocked.All(s => s.Fill >= 0.6f)) lines.Add((0.8f, "+ Regulars love full shelves"));
            }
            if (DecorRating > 0) lines.Add((0.6f, "+ The store looks good"));
            return lines.OrderByDescending(l => l.weight).Select(l => l.text).ToList();
        }

        // ---------------------------------------------------------------- price strategy + manager (WO-09)
        public static float StrategyMult(PriceStrategy p) =>
            p == PriceStrategy.Low ? 0.90f : p == PriceStrategy.High ? 1.15f : 1f;

        public bool PriceLocked(ProductDef p) => p != null && Sandbox.PriceLocks.Contains(p.id);
        public void SetPriceLock(ProductDef p, bool locked)
        {
            if (p == null) return;
            Sandbox.PriceLocks.Remove(p.id);
            if (locked) Sandbox.PriceLocks.Add(p.id);
        }

        /// <summary>Apply a preset to one product, one department, or (both null) the
        /// whole store. Locked prices are the player's and stay put store-wide.</summary>
        public void ApplyPriceStrategy(PriceStrategy strategy, ProductDef product = null, int? dept = null)
        {
            if (strategy == PriceStrategy.Off) return;
            float mult = StrategyMult(strategy);
            if (product != null) { SetProductPrice(product, mult); return; }
            foreach (var p in E.products)
                if ((dept == null || DeptIndexOfProduct(p) == dept) && !PriceLocked(p)) SetProductPrice(p, mult);
        }

        public PriceStrategy ManagerPricing
        {
            get => (PriceStrategy)Math.Max(0, Math.Min(3, Sandbox.ManagerPricing));
            set => Sandbox.ManagerPricing = (int)value;
        }
        public int ManagerPriceChanges { get; private set; }

        readonly Dictionary<string, int> _pickedSinceReview = new Dictionary<string, int>();
        float _priceReviewT;
        int _priceReviewCursor;

        /// <summary>Seconds between the manager's price reviews: 45 for a novice, 12 for an expert.</summary>
        public static float PriceReviewSecs(float quality) =>
            45f - 33f * Math.Max(0f, Math.Min(1f, (quality - StaffQualityFloor) / (StaffQualityCap - StaffQualityFloor)));

        void TickManagerPricing(float dt)
        {
            if (ManagerPricing == PriceStrategy.Off || !ManagerOnDuty) return;
            var manager = MemberOf(StaffRole.Manager, 0);
            float quality = manager != null ? manager.Quality : 50f;
            _priceReviewT += dt;
            if (_priceReviewT < PriceReviewSecs(quality)) return;
            _priceReviewT = 0;

            var goods = Shelves.Where(s => s.Placed && s.Assigned).Select(s => s.Product).Distinct()
                .Where(p => !PriceLocked(p)).ToList();
            if (goods.Count == 0) { _pickedSinceReview.Clear(); return; }
            float mean = (float)goods.Average(p => Picked(p));
            // A novice adjusts one product per review; an expert works the whole floor.
            int handled = quality >= 75f ? goods.Count : quality >= 50f ? Math.Max(1, goods.Count / 2) : 1;
            for (int i = 0; i < handled; i++)
            {
                var p = goods[_priceReviewCursor++ % goods.Count];
                float nudge = 0f;
                if (mean >= 1f)
                {
                    if (Picked(p) > mean * 1.4f) nudge = E.priceStep;
                    else if (Picked(p) < mean * 0.4f) nudge = -E.priceStep;
                }
                // Unskilled managers misread the floor now and then.
                if (quality < 50f && _priceReviewCursor % 4 == 0) nudge = -nudge;
                float want = StrategyMult(ManagerPricing) + nudge;
                if (Math.Abs(ProductPriceMultiplier(p) - want) < E.priceStep * 0.5f) continue;
                if (SetProductPrice(p, want)) ManagerPriceChanges++;
            }
            _pickedSinceReview.Clear();
        }

        int Picked(ProductDef p) => _pickedSinceReview.TryGetValue(p.id, out int n) ? n : 0;
        void NotePicked(ProductDef p) => _pickedSinceReview[p.id] = Picked(p) + 1;

        /// <summary>One plain line about a price, for the price card.</summary>
        public string PriceHint(ProductDef p)
        {
            float m = ProductPriceMultiplier(p);
            if (PriceOf(p) <= p.unitCost) return "Losing money on every sale";
            if (m <= 0.92f) return "Low \u2014 bargain hunters love it";
            if (m <= BalkPriceMult) return "Fair \u2014 shoppers are happy to pay";
            if (m <= 1.25f) return "High \u2014 picky customers balking";
            return "Very high \u2014 many will put it back";
        }
    }
}
