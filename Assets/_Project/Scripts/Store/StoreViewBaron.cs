using System;
using System.Collections.Generic;
using RetailBaron.Feel;
using RetailBaron.Simulation;
using RetailBaron.Store.LowPoly;
using UnityEngine;

namespace RetailBaron.Store
{
    /// <summary>
    /// The Baron on the floor (WO-04). There is no separate mode: a tap on the
    /// store is always an order to him, and he stays where he was sent.
    ///  • floor = walk there and stay; a spot nobody can stand on shows a red X
    ///  • shelf = walk to its front, then the shelf card opens (or the crate he
    ///    is carrying goes straight onto it)
    ///  • register or a waiting shopper = walk behind the till and ring
    ///  • warehouse closet = walk in and lift a crate
    /// Drag pans and pinch zooms (StoreViewCamera.HandleInput).
    ///
    /// Movement follows the sim's own BFS routes, prepared and collision-checked
    /// in StoreViewMovement281.cs. A carried crate is a CLAIM on ready warehouse
    /// goods (BaronCarry), so a save or quit mid-carry can't duplicate or lose
    /// stock. Pure view state: no save fields.
    /// </summary>
    public partial class StoreView
    {
        // ------------------------------------------------------------------ state
        enum BaronOrder { None, Shelf, Register, Warehouse }

        /// <summary>The Baron's carry box (a claim on warehouse goods — BaronCarry).</summary>
        public BaronCarry BaronBox { get; } = new BaronCarry();
        public event Action<Shelf, int> BaronStocked;    // shelf, units — HUD toast (juice rides OnRestock)
        public event Action BaronArrivedWarehouse;       // HUD opens the box picker
        public event Action<Shelf> BaronArrivedShelf;    // HUD opens the shelf card
        public event Action BaronOrdered;                // any new order: HUD closes the last shelf's card

        PersonAnimator _baronBound;                      // the figure instance this state belongs to
        readonly List<Vec2> _baronRoute = new List<Vec2>();
        BaronOrder _baronOrder;
        Shelf _baronTargetShelf;
        Vec2 _baronOrderPoint;                           // where the X goes if he can't get there
        float _baronHeading;
        bool _baronFaceTill;
        bool _cameraFollows;                             // from an order until the player pans
        GameObject _baronCrate;

        public const float BaronWalkSpeed = 3.0f;        // RB-2.8.1: up from 2.6 — crossing the store felt like wading
        // RB-2.8.2 latency: heading turns at a capped rate instead of an
        // exponential slerp (tau ~83 ms, ~190 ms to 90% — he visibly slid
        // sideways/backwards while turning). 720°/s = a 90° turn in 125 ms.
        public const float BaronTurnDegPerSec = 720f;
        const float BaronNearDist = 1.7f;                // "standing at it" distance (stand points sit ~1.15 m out)
        const float BlockedTapForgiveness = 0.55f;       // a tap this close to open floor still counts

        public bool BaronWalking => _baronRoute.Count > 0;

        // ------------------------------------------------------------------ places
        /// <summary>Where the Baron starts: behind his till, or the middle of the
        /// floor while there is no till. Never the door.</summary>
        public Vector3 BaronHomePos()
        {
            if (_sim == null) return Vector3.zero;
            var solids = BuildSolids281();
            var bounds = Collision2D.FloorBounds(_sim.Footprint);
            if (_sim.RegisterPlaced)
                foreach (var stand in TillStands())
                    if (Collision2D.IsFree(stand, Collision2D.BaronRadius, solids, bounds)) return new Vector3(stand.x, 0, stand.z);
            var centre = new Vec2(_sim.Footprint.CentreX, _sim.Footprint.CentreZ);
            var p = Collision2D.NearestFreePoint(centre, Collision2D.BaronRadius, solids, bounds);
            return new Vector3(p.x, 0, p.z);
        }

        /// <summary>Where someone can work the till from, best first: behind the
        /// counter, then its ends. A till pushed against a wall can still be
        /// staffed, so its line can never be stranded.</summary>
        IEnumerable<Vec2> TillStands()
        {
            var f = LayoutGrid.FrontDir(_sim.CheckoutRot); var p = LayoutGrid.PerpDir(_sim.CheckoutRot);
            var till = _sim.CheckoutPos;
            Vec2 At(float side, float front) => till + p * side + f * front;
            // Hired cashiers fill the counter from its left end; he takes the next gap.
            int places = Mathf.Max(1, _sim.E.Upgrade(UpgradeId.Cashier).max);
            int hired = Mathf.Min(_sim.Upg[UpgradeId.Cashier], places);
            float gap = hired == 0 ? 0f : Mathf.Min(1.1f, hired * 0.78f - 0.39f * (places - 1));
            yield return At(gap, -0.9f);
            yield return At(0.8f, -0.9f);
            yield return At(-0.8f, -0.9f);
            foreach (float front in new[] { -0.3f, 0.3f })
                foreach (float side in new[] { 1.4f, -1.4f })
                    yield return At(side, front);
        }

        bool BaronIsAtTill()
        {
            if (_sim == null || !_sim.RegisterPlaced || LayoutMode || _baronAnim == null || BaronWalking) return false;
            foreach (var stand in TillStands())
                if (Vec2.Distance(BaronPos2, stand) < 0.4f) return true;
            return false;
        }

        /// <summary>Where the Baron stands to work the warehouse: the stockroom
        /// stand point on the back wall (the manager's waypoint 2 — the physical
        /// stockroom dressing BuildStockroom builds along that wall).</summary>
        public Vector3 BaronWarehousePos() => ManagerWaypointPos(2);

        public Vector3 BaronPosition => _baronAnim != null ? _baronAnim.transform.localPosition : BaronHomePos();
        Vec2 BaronPos2 => new Vec2(BaronPosition.x, BaronPosition.z);
        /// <summary>RB-2.8.1: "at the warehouse" means INSIDE the closet, not
        /// merely within 1.7 m of the pickup stand — that radius reached
        /// through the partition, so the picker/auto-pickup fired from the
        /// shop floor outside the room. The whole closet interior is the
        /// trigger (generous once he has walked in through the doorway);
        /// the HUD picker, its info line and the auto-pickup all read this.</summary>
        public bool BaronNearWarehouse => _sim != null
            && WarehouseState.ClosetContains(_sim.Warehouse.Level, _sim.BaseFloorSize, BaronPos2);
        public ProductDef BaronCarryProduct => _sim != null && BaronBox.ProductId != null ? _sim.E.products.Find(p => p.id == BaronBox.ProductId) : null;

        LowPolyFigure BaronFigure() => _baronAnim != null ? _baronAnim.GetComponent<LowPolyFigure>() : null;

        // ------------------------------------------------------------------ orders (taps, HUD and tests drive these)
        bool BaronReady => _sim != null && _baronAnim != null && !LayoutMode;

        void NewBaronOrder(BaronOrder order, Shelf shelf, Vec2 at)
        {
            _baronOrder = order; _baronTargetShelf = shelf; _baronOrderPoint = at;
            _baronCleanTarget = null; _baronFaceTill = false;
            _cameraFollows = true;
            BaronOrdered?.Invoke();
        }

        /// <summary>The Baron can't get there: he stays put and an X marks why.</summary>
        void BaronOrderFailed()
        {
            _baronOrder = BaronOrder.None; _baronTargetShelf = null; _baronCleanTarget = null;
            ShowBlockedMark(_baronOrderPoint);
        }

        public bool BaronWalkTo(Vec2 target)
        {
            if (!BaronReady) return false;
            NewBaronOrder(BaronOrder.None, null, target);
            var solids = BuildSolids281();
            var bounds = Collision2D.FloorBounds(_sim.Footprint);
            var free = Collision2D.NearestFreePoint(target, Collision2D.BaronRadius, solids, bounds);
            if (Vec2.Distance(free, target) > BlockedTapForgiveness) { _baronRoute.Clear(); BaronOrderFailed(); return false; }
            return RouteBaronTo(free);
        }

        public void BaronGoToWarehouse()
        {
            if (!BaronReady) return;
            var w = BaronWarehousePos();
            var at = new Vec2(w.x, w.z);
            NewBaronOrder(BaronOrder.Warehouse, null, at);
            RouteBaronTo(at);
        }

        public void BaronGoToShelf(Shelf shelf)
        {
            if (!BaronReady || shelf == null || !shelf.Placed) return;
            var at = _sim.StandPos(shelf);
            NewBaronOrder(BaronOrder.Shelf, shelf, at);
            // Already at its face: no shuffle, straight to business.
            if (Vec2.Distance(BaronPos2, at) < 0.6f) { _baronRoute.Clear(); return; }
            RouteBaronTo(at);
        }

        /// <summary>Behind the till. Already there: ring the next shopper by hand.</summary>
        public void BaronGoToRegister()
        {
            if (!BaronReady || !_sim.RegisterPlaced) return;
            if (BaronIsAtTill()) { RegisterTapped?.Invoke(_sim.ManualScan()); return; }
            NewBaronOrder(BaronOrder.Register, null, _sim.CheckoutPos);
            var solids = BuildSolids281();
            var bounds = Collision2D.FloorBounds(_sim.Footprint);
            foreach (var stand in TillStands())
            {
                if (!Collision2D.IsFree(stand, Collision2D.BaronRadius, solids, bounds)) continue;
                if (RouteBaronTo(stand, quiet: true)) return;
            }
            BaronOrderFailed();
        }

        /// <summary>Claim a box of this product at the warehouse. Returns units claimed.
        /// RB-2.8.1: gated on actually standing inside the closet
        /// (BaronNearWarehouse) — no picking up through the partition.</summary>
        public int BaronPickUp(ProductDef product)
        {
            if (_sim == null || product == null || !BaronNearWarehouse) return 0;
            int n = _sim.BaronClaimBox(BaronBox, product);
            if (n > 0) { RefreshCarryVisual(); AudioDirector.Instance?.Play(Sfx.Purchase, 0, 0.5f); }
            return n;
        }

        /// <summary>Claim the default box: the emptiest assigned shelf's product.</summary>
        public int BaronPickUpDefault() => _sim != null ? BaronPickUp(_sim.BaronDefaultCarryProduct()) : 0;

        /// <summary>The shelf STOCK IT would fill right now: a placed shelf the
        /// Baron is standing at, assigned the carried product, with room left.
        /// Null when there is nothing to stock here.</summary>
        public Shelf BaronStockTarget()
        {
            if (_sim == null || !BaronBox.Carrying) return null;
            Shelf best = null; float bestD = BaronNearDist;
            foreach (var s in _sim.Shelves)
            {
                if (!s.Placed || s.Product == null || s.Product.id != BaronBox.ProductId) continue;
                if (s.Stock >= s.MaxStock) continue;
                float d = Vec2.Distance(BaronPos2, _sim.StandPos(s));
                if (d <= bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>Stock the carried box onto the shelf the Baron is standing at,
        /// through the sim's warehouse→shelf transfer (BaronStockBox). Returns
        /// units stocked; the shelf pop-in, sparkle and Restock SFX ride the
        /// sim's OnRestock event into JuiceDirector, like every other restock.</summary>
        public int BaronStockIt()
        {
            var shelf = BaronStockTarget();
            if (shelf == null || _sim == null) return 0;
            int n = _sim.BaronStockBox(BaronBox, shelf);
            if (n > 0)
            {
                RefreshCarryVisual();
                BaronStocked?.Invoke(shelf, n);
            }
            else RefreshCarryVisual(); // POLISH #1 (D2): a refused stock may have shrunk/cleared the claim — the box in his hands must agree
            return n;
        }

        /// <summary>POLISH #1 (D2): revalidate the carry claim against the
        /// warehouse's current ready goods (staff automation may have drained
        /// the claimed product since pick-up) and refresh the carry visual if
        /// the claim shrank or cleared. The HUD calls this every frame while
        /// the carry bar is up, so the bar's ×N is always real. Returns true
        /// when the claim changed.</summary>
        public bool RevalidateBaronClaim()
        {
            if (_sim == null || !BaronBox.Carrying) return false;
            int before = BaronBox.Units;
            _sim.BaronRevalidateClaim(BaronBox);
            if (BaronBox.Carrying && BaronBox.Units == before) return false;
            RefreshCarryVisual();
            return true;
        }

        /// <summary>Drop the box: release the claim (BaronDropBox). No goods move —
        /// they were only ever claimed, never lifted out of the warehouse.</summary>
        public void BaronDrop()
        {
            if (_sim != null) _sim.BaronDropBox(BaronBox);
            else BaronBox.Clear();
            RefreshCarryVisual();
        }

        /// <summary>Make the carry VISIBLE: a wooden crate in his hands with the
        /// goods' colour on top. The low-poly figure brings its own box; the
        /// Humanoid Baron has none, so his is built here.</summary>
        void RefreshCarryVisual()
        {
            bool carrying = BaronBox.Carrying;
            var fig = BaronFigure();
            if (fig != null) fig.SetPose(carrying ? FigurePose.Carry : FigurePose.Auto);
            var crate = fig != null && fig.carryBox != null ? fig.carryBox.gameObject : BaronCrate();
            if (crate == null) return;
            crate.SetActive(carrying);
            var p = BaronCarryProduct;
            if (!carrying || p == null || !ColorUtility.TryParseHtmlString(p.colorHex, out var col)) return;
            var mpb = new MaterialPropertyBlock();
            foreach (var r in crate.GetComponentsInChildren<Renderer>())
            {
                if (crate == _baronCrate && r.name != "Goods") continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", col);
                mpb.SetColor("_Color", col);
                r.SetPropertyBlock(mpb);
            }
        }

        GameObject BaronCrate()
        {
            if (_baronAnim == null) return null;
            if (_baronCrate != null && _baronCrate.transform.parent == _baronAnim.transform) return _baronCrate;
            _baronCrate = new GameObject("BaronCrate");
            _baronCrate.transform.SetParent(_baronAnim.transform, false);
            _baronCrate.transform.localPosition = new Vector3(0, 1.02f, 0.40f);
            var wood = new Color(0.71f, 0.53f, 0.31f);
            void Part(string name, Vector3 at, Vector3 size, Color c)
            {
                var part = Prim(PrimitiveType.Cube, _baronCrate.transform, at, size, c, name);
                Destroy(part.GetComponent<Collider>());
            }
            Part("Crate", Vector3.zero, new Vector3(0.46f, 0.26f, 0.32f), wood);
            foreach (float y in new[] { -0.08f, 0.08f }) Part("Slat", new Vector3(0, y, 0), new Vector3(0.48f, 0.05f, 0.34f), wood * 0.8f);
            Part("Goods", new Vector3(0, 0.15f, 0), new Vector3(0.40f, 0.08f, 0.26f), Color.white);
            return _baronCrate;
        }

        // ------------------------------------------------------------------ movement
        /// <summary>Order the walk. False = he can't get there (the X is shown
        /// unless quiet) and he stays put; no arrival ever fires for it.</summary>
        bool RouteBaronTo(Vec2 dest, bool quiet = false)
        {
            _baronRoute.Clear();
            if (_sim == null) return false;
            float dist = Vec2.Distance(BaronPos2, dest);
            if (dist <= 0.05f) return true; // already standing there
            _baronRoute.AddRange(_sim.Layout.Route(_sim.BlockedGrid(), BaronPos2, dest));
            // The straight-line fallback only fires when the destination is NEAR
            // (same open patch); the preparation below still sanitises it.
            if (_baronRoute.Count == 0 && dist <= BaronNearDist) _baronRoute.Add(dest);
            // RB-2.8.2 latency: sanitise NOW, so the first step is never along the
            // raw BFS route, whose first cell centre can sit behind him.
            PrepareBaronRouteNow281();
            if (_baronRoute.Count > 0) return true;
            if (!quiet) BaronOrderFailed();
            return false;
        }

        /// <summary>Advance the Baron along his route. Returns true while walking.</summary>
        bool StepBaronRoute(float dt)
        {
            if (_baronAnim == null || _baronRoute.Count == 0) return false;
            var t = _baronAnim.transform;
            var pos = BaronPos2;
            var goal = _baronRoute[0];
            var delta = goal - pos;
            float dist = delta.Length;
            float step = BaronWalkSpeed * dt;
            if (dist <= Mathf.Max(0.09f, step))
            {
                pos = goal;
                _baronRoute.RemoveAt(0);
            }
            else
            {
                pos += delta * (step / dist);
                _baronHeading = Mathf.Atan2(delta.x, delta.z);
            }
            var lp = t.localPosition;
            lp.x = pos.x; lp.z = pos.z; // y is the PersonAnimator hop's — leave it alone
            t.localPosition = lp;
            var target = Quaternion.Euler(0, _baronHeading * Mathf.Rad2Deg, 0);
            t.localRotation = Quaternion.RotateTowards(
                t.localRotation, target, BaronTurnDegPerSec * dt);
            return true;
        }

        // ------------------------------------------------------------------ per-frame (called from StoreView.Update)
        void BaronFrame(float dt)
        {
            if (_sim == null || _baronAnim == null) return;
            // A rebuild / new game replaced the figure: this state belonged to the
            // old one. Reset quietly — the claim never held goods.
            if (_baronBound != _baronAnim)
            {
                _baronBound = _baronAnim;
                BaronBox.Clear();
                _baronRoute.Clear(); _baronOrder = BaronOrder.None; _baronTargetShelf = null;
                _baronHeading = _baronAnim.transform.localEulerAngles.y * Mathf.Deg2Rad;
                _baronFaceTill = _sim.RegisterPlaced;
                RefreshCarryVisual();
            }
            bool walking = StepBaronRoute(dt);
            if (!walking && _baronOrder != BaronOrder.None) BaronArrived();
            bool atTill = BaronIsAtTill();
            _sim.SetBaronAtRegister(atTill);
            if (atTill && _baronFaceTill)
            {
                var f = LayoutGrid.FrontDir(_sim.CheckoutRot);
                _baronHeading = Mathf.Atan2(f.x, f.z);
                _baronAnim.transform.localRotation = Quaternion.RotateTowards(_baronAnim.transform.localRotation,
                    Quaternion.Euler(0, _baronHeading * Mathf.Rad2Deg, 0), BaronTurnDegPerSec * dt);
            }
            if (_baronAnim.HasClips)
                _baronAnim.Play(BaronBox.Carrying ? "CarryBox" : walking ? "Walk" : _sim.BaronRinging ? "Scan" : "BaronIdle");
            TickBlockedMark();
        }

        void BaronArrived()
        {
            var order = _baronOrder; var shelf = _baronTargetShelf;
            _baronOrder = BaronOrder.None; _baronTargetShelf = null;
            if (order == BaronOrder.Register) _baronFaceTill = true;
            else if (order == BaronOrder.Warehouse && BaronNearWarehouse)
            {
                // RB-2.8.1: only a Baron who actually got inside the closet lifts
                // anything. The emptiest shelf's goods go straight into his hands.
                if (!BaronBox.Carrying) BaronPickUpDefault();
                BaronArrivedWarehouse?.Invoke();
            }
            else if (order == BaronOrder.Shelf && shelf != null && shelf.Placed && _sim.Shelves.Contains(shelf)
                     && Vec2.Distance(BaronPos2, _sim.StandPos(shelf)) <= BaronNearDist)
            {
                var d = shelf.Position - BaronPos2;
                _baronHeading = Mathf.Atan2(d.x, d.z);
                _baronAnim.transform.localRotation = Quaternion.Euler(0, _baronHeading * Mathf.Rad2Deg, 0);
                if (BaronStockTarget() == shelf && BaronStockIt() > 0) return;
                BaronArrivedShelf?.Invoke(shelf);
            }
        }

        // ------------------------------------------------------------------ the red X
        GameObject _blockedMark;
        float _blockedMarkT;
        public bool BlockedMarkVisible => _blockedMark != null && _blockedMark.activeSelf;

        void ShowBlockedMark(Vec2 at)
        {
            if (_root == null) return;
            if (_blockedMark == null)
            {
                _blockedMark = new GameObject("BlockedMark");
                _blockedMark.transform.SetParent(_root, false);
                foreach (float yaw in new[] { 45f, -45f })
                {
                    var bar = Prim(PrimitiveType.Cube, _blockedMark.transform, Vector3.zero, new Vector3(0.62f, 0.03f, 0.13f), new Color(0.86f, 0.10f, 0.12f), "Bar");
                    bar.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                    Destroy(bar.GetComponent<Collider>());
                }
            }
            _blockedMark.transform.localPosition = new Vector3(at.x, 0.08f, at.z);
            _blockedMark.SetActive(true);
            _blockedMarkT = 0.8f;
            AudioDirector.Instance?.Play(Sfx.Tap, 0, 0.4f);
        }

        void TickBlockedMark()
        {
            if (!BlockedMarkVisible) return;
            _blockedMarkT -= Time.unscaledDeltaTime;
            if (_blockedMarkT <= 0) _blockedMark.SetActive(false);
            else _blockedMark.transform.localScale = Vector3.one * Mathf.Clamp01(_blockedMarkT * 5f);
        }
    }
}
