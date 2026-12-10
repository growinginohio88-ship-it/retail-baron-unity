using System.Collections.Generic;
using RetailBaron.Core;
using RetailBaron.Data;
using RetailBaron.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RetailBaron.Store
{
    /// <summary>
    /// Draws the store from the simulation every frame and turns taps into actions.
    /// Uses the art in <see cref="ArtCatalog"/> where it is set, and greybox shapes everywhere else.
    /// </summary>
    public class StoreView : MonoBehaviour
    {
        public GameLoop game;
        public ArtCatalog art;
        public Camera cam;

        [Header("Feel")]
        public float bobHeight = 0.07f;
        public float bobSpeed = 11f;
        public float turnSpeed = 12f;

        StoreSimulation _sim;
        Transform _root;
        GameObject _floor;
        Transform _register;
        readonly List<GameObject> _cashierFigures = new List<GameObject>();
        readonly Dictionary<Shelf, ShelfView> _shelves = new Dictionary<Shelf, ShelfView>();
        readonly Dictionary<Customer, PersonView> _customers = new Dictionary<Customer, PersonView>();
        readonly Dictionary<Stocker, PersonView> _stockers = new Dictionary<Stocker, PersonView>();
        readonly Stack<PersonView> _shopperPool = new Stack<PersonView>();
        int _builtTier;

        class ShelfView
        {
            public GameObject root;
            public readonly List<GameObject> units = new List<GameObject>();
            public GameObject lowStockMarker;
        }

        class PersonView
        {
            public GameObject root;
            public Transform body;
            public GameObject basket;
            public Renderer mood;                 // greybox bubble (tinted)
            public GameObject moodGreen, moodYellow, moodRed; // art bubbles (swapped)
            public PersonAnimator anim;
            public float bob;
        }

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameLoop>();
            if (cam == null) cam = Camera.main;
        }

        void OnEnable() { if (game != null) game.SimChanged += Bind; }
        void OnDisable() { if (game != null) game.SimChanged -= Bind; }
        void Start() { if (game != null && game.Sim != null) Bind(game.Sim); }

        void Bind(StoreSimulation sim)
        {
            if (_sim != null)
            {
                _sim.OnCustomerSpawned -= AddCustomer;
                _sim.OnCustomerLeft -= RemoveCustomer;
                _sim.OnShelfBuilt -= AddShelf;
                _sim.OnStockerHired -= AddStocker;
                _sim.OnTierUp -= OnTierUp;
            }
            _sim = sim;
            Rebuild();
            _sim.OnCustomerSpawned += AddCustomer;
            _sim.OnCustomerLeft += RemoveCustomer;
            _sim.OnShelfBuilt += AddShelf;
            _sim.OnStockerHired += AddStocker;
            _sim.OnTierUp += OnTierUp;
        }

        void Rebuild()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = new GameObject("Store").transform;
            _root.SetParent(transform, false);
            _shelves.Clear(); _customers.Clear(); _stockers.Clear(); _shopperPool.Clear(); _cashierFigures.Clear();

            BuildFloor();
            BuildRegister();
            foreach (var s in _sim.Shelves) AddShelf(s);
            foreach (var c in _sim.Customers) AddCustomer(c);
            foreach (var a in _sim.Stockers) AddStocker(a);
            FitCamera();
        }

        void OnTierUp(int tier) { BuildFloor(); FitCamera(); }

        // ------------------------------------------------------------------ building
        static Color Hex(string hex, Color fallback) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;

        static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = color;
            return go;
        }

        static GameObject Spawn(GameObject prefab, Transform parent, Vector3 pos, string name)
        {
            var go = Instantiate(prefab, parent, false);
            go.name = name;
            go.transform.localPosition = pos;
            return go;
        }

        void BuildFloor()
        {
            if (_floor != null) Destroy(_floor);
            var tier = _sim.TierDef;
            float size = tier.floorSize;
            var centre = new Vector3(0, 0, -size * 0.25f + 1.5f);
            var tile = art != null ? art.FloorTile(_sim.Tier) : null;
            if (tile != null)
            {
                _floor = new GameObject("Floor");
                _floor.transform.SetParent(_root, false);
                float ts = Mathf.Max(0.5f, art.floorTileSize);
                int n = Mathf.CeilToInt(size / ts);
                float start = -(n - 1) * ts / 2f;
                for (int ix = 0; ix < n; ix++)
                    for (int iz = 0; iz < n; iz++)
                        Spawn(tile, _floor.transform, centre + new Vector3(start + ix * ts, 0, start + iz * ts), "Tile");
            }
            else _floor = Prim(PrimitiveType.Cube, _root, centre + Vector3.down * 0.05f, new Vector3(size, 0.1f, size), Hex(tier.floorColorHex, Color.gray), "Floor");
            _builtTier = _sim.Tier;
        }

        void BuildRegister()
        {
            var p = StoreLayout.RegisterPos;
            var pos = new Vector3(p.x, 0, p.z);
            _register = (art != null && art.register != null)
                ? Spawn(art.register, _root, pos, "Register").transform
                : Prim(PrimitiveType.Cube, _root, pos + Vector3.up * 0.45f, new Vector3(1.6f, 0.9f, 0.7f), new Color(0.5f, 0.11f, 0.11f), "Register").transform;
            EnsureCollider(_register.gameObject);
            _register.gameObject.AddComponent<TapTarget>().kind = TapTarget.Kind.Register;

            // Queue zone: tapping anywhere on the line scans the front shopper.
            var q = Prim(PrimitiveType.Cube, _root, new Vector3(-1.0f, 0.01f, StoreLayout.QueueZ + 0.3f), new Vector3(5.6f, 0.02f, 1.6f), new Color(1, 1, 1, 0.05f), "QueueZone");
            q.GetComponent<Renderer>().enabled = false;
            q.AddComponent<TapTarget>().kind = TapTarget.Kind.Register;

            var baronPos = pos + new Vector3(1.6f, 0, -0.4f);
            var baron = (art != null && art.baron != null)
                ? Spawn(art.baron, _root, baronPos, "Baron")
                : MakeGreyboxPerson(_root, baronPos, new Color(0.5f, 0.11f, 0.11f), "Baron").root;
            baron.transform.localRotation = Quaternion.Euler(0, 200, 0);
            var ba = baron.AddComponent<PersonAnimator>();
            ba.Play("BaronIdle");

            for (int i = 0; i < 3; i++)
            {
                var fp = pos + new Vector3(i * 0.6f - 0.6f, 0, -0.8f); // behind the counter, facing the line
                var fig = (art != null && art.cashier != null)
                    ? Spawn(art.cashier, _root, fp, "Cashier" + i)
                    : MakeGreyboxPerson(_root, fp, new Color(0.15f, 0.39f, 0.92f), "Cashier" + i).root;
                fig.transform.localRotation = Quaternion.identity;
                fig.AddComponent<PersonAnimator>();
                fig.SetActive(false);
                _cashierFigures.Add(fig);
            }
        }

        static Collider EnsureCollider(GameObject go)
        {
            var c = go.GetComponentInChildren<Collider>();
            if (c != null) return c;
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(bounds.center);
            box.size = bounds.size == Vector3.zero ? Vector3.one : bounds.size;
            return box;
        }

        void AddShelf(Shelf s)
        {
            var v = new ShelfView();
            var pos = new Vector3(s.Position.x, 0, s.Position.z);
            var dept = _sim.E.departments.Find(d => d.row == s.Row);
            var deptColor = dept != null ? Hex(dept.colorHex, Color.gray) : Color.gray;

            var gondola = art != null ? art.Gondola(s.Row) : null;
            if (gondola != null) v.root = Spawn(gondola, _root, pos, "Shelf_" + s.Product.id);
            else
            {
                v.root = new GameObject("Shelf_" + s.Product.id);
                v.root.transform.SetParent(_root, false);
                v.root.transform.localPosition = pos;
                Prim(PrimitiveType.Cube, v.root.transform, new Vector3(0, 0.55f, -0.1f), new Vector3(1.9f, 1.1f, 0.5f), deptColor * 0.8f, "Body");
                Prim(PrimitiveType.Cube, v.root.transform, new Vector3(0, 1.15f, -0.32f), new Vector3(1.9f, 0.12f, 0.06f), new Color(0.98f, 0.8f, 0.08f), "PriceStrip");
            }
            EnsureCollider(v.root);
            v.root.AddComponent<TapTarget>().Init(TapTarget.Kind.Shelf, s);

            // Units: up to `cap`, laid out in two tiers of columns along the front of the gondola.
            var prefab = art != null ? art.ProductPrefab(s.Product.id) : null;
            var color = Hex(s.Product.colorHex, Color.white);
            float[] boards = gondola != null && art.shelfBoardHeights != null && art.shelfBoardHeights.Length > 0 ? art.shelfBoardHeights : new[] { 0.62f, 0.98f };
            float width = gondola != null ? art.shelfUsableWidth : 1.5f;
            float frontZ = gondola != null ? art.shelfFrontZ : 0.08f;
            int perRow = Mathf.CeilToInt(s.MaxStock / (float)boards.Length);
            for (int i = 0; i < s.MaxStock; i++)
            {
                int row = i / perRow, col = i % perRow;
                var up = new Vector3(-width / 2f + col * (width / Mathf.Max(1, perRow - 1)), boards[Mathf.Min(row, boards.Length - 1)], frontZ);
                var unit = prefab != null
                    ? Spawn(prefab, v.root.transform, up, "Unit")
                    : Prim(PrimitiveType.Cube, v.root.transform, up, new Vector3(0.2f, 0.24f, 0.2f), color, "Unit");
                var col2 = unit.GetComponent<Collider>(); if (col2 != null) Destroy(col2);
                v.units.Add(unit);
            }
            if (art != null && art.lowStockMarker != null) v.lowStockMarker = Spawn(art.lowStockMarker, v.root.transform, new Vector3(0, 1.85f, 0), "LowStock");
            else
            {
                v.lowStockMarker = Prim(PrimitiveType.Sphere, v.root.transform, new Vector3(0, 1.75f, 0), Vector3.one * 0.22f, new Color(0.97f, 0.44f, 0.44f), "LowStock");
                Destroy(v.lowStockMarker.GetComponent<Collider>());
            }
            _shelves[s] = v;
        }

        PersonView MakeGreyboxPerson(Transform parent, Vector3 pos, Color shirt, string name)
        {
            var v = new PersonView { root = new GameObject(name) };
            v.root.transform.SetParent(parent, false);
            v.root.transform.localPosition = pos;
            v.body = new GameObject("Body").transform;
            v.body.SetParent(v.root.transform, false);
            Destroy(Prim(PrimitiveType.Capsule, v.body, new Vector3(0, 0.55f, 0), new Vector3(0.45f, 0.5f, 0.35f), shirt, "Torso").GetComponent<Collider>());
            Destroy(Prim(PrimitiveType.Sphere, v.body, new Vector3(0, 1.18f, 0), Vector3.one * 0.34f, new Color(0.94f, 0.76f, 0.49f), "Head").GetComponent<Collider>());
            return v;
        }

        PersonView MakePerson(Transform parent, Vector3 pos, GameObject prefab, Color greyboxShirt, string name)
        {
            if (prefab == null) return MakeGreyboxPerson(parent, pos, greyboxShirt, name);
            var go = Spawn(prefab, parent, pos, name);
            var holder = new GameObject(name + "_Root");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = pos;
            go.transform.SetParent(holder.transform, false);
            go.transform.localPosition = Vector3.zero;
            return new PersonView { root = holder, body = go.transform, anim = go.AddComponent<PersonAnimator>() };
        }

        static readonly Color[] ShirtColors =
        {
            new Color(0.94f, 0.27f, 0.27f), new Color(0.13f, 0.77f, 0.37f), new Color(0.22f, 0.74f, 0.97f),
            new Color(0.96f, 0.62f, 0.04f), new Color(0.66f, 0.33f, 0.97f), new Color(0.93f, 0.28f, 0.6f),
        };

        void AddCustomer(Customer c)
        {
            PersonView v;
            if (_shopperPool.Count > 0) { v = _shopperPool.Pop(); v.root.SetActive(true); }
            else
            {
                GameObject prefab = null;
                if (art != null && art.shoppers != null && art.shoppers.Length > 0) prefab = art.shoppers[c.Look % art.shoppers.Length];
                v = MakePerson(_root, Vector3.zero, prefab, ShirtColors[c.Look % ShirtColors.Length], "Shopper");
                v.basket = art != null && art.basketProp != null
                    ? Spawn(art.basketProp, v.root.transform, new Vector3(0.3f, 0.36f, 0.05f), "Basket")
                    : Prim(PrimitiveType.Cube, v.root.transform, new Vector3(0.3f, 0.36f, 0.05f), Vector3.one * 0.18f, new Color(0.98f, 0.8f, 0.08f), "Basket");
                if (art != null && art.patienceGreen != null && art.patienceYellow != null && art.patienceRed != null)
                {
                    var at = new Vector3(0, 1.75f, 0);
                    v.moodGreen = Spawn(art.patienceGreen, v.root.transform, at, "MoodGreen");
                    v.moodYellow = Spawn(art.patienceYellow, v.root.transform, at, "MoodYellow");
                    v.moodRed = Spawn(art.patienceRed, v.root.transform, at, "MoodRed");
                }
                else
                {
                    var mood = Prim(PrimitiveType.Sphere, v.root.transform, new Vector3(0, 1.55f, 0), Vector3.one * 0.18f, Color.green, "Mood");
                    Destroy(mood.GetComponent<Collider>());
                    v.mood = mood.GetComponent<Renderer>();
                }
            }
            v.root.transform.localPosition = new Vector3(c.Position.x, 0, c.Position.z);
            v.bob = (c.Look % 100) * 0.06f;
            _customers[c] = v;
        }

        void RemoveCustomer(Customer c)
        {
            if (!_customers.TryGetValue(c, out var v)) return;
            _customers.Remove(c);
            v.root.SetActive(false);
            _shopperPool.Push(v);
        }

        void AddStocker(Stocker a)
        {
            var v = MakePerson(_root, new Vector3(a.Position.x, 0, a.Position.z), art != null ? art.stocker : null, new Color(0.08f, 0.5f, 0.24f), "Stocker" + a.Index);
            v.basket = Prim(PrimitiveType.Cube, v.root.transform, new Vector3(0, 0.62f, 0.26f), new Vector3(0.4f, 0.28f, 0.3f), new Color(0.71f, 0.53f, 0.31f), "Box");
            Destroy(v.basket.GetComponent<Collider>());
            _stockers[a] = v;
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            if (_sim == null) return;
            if (_builtTier != _sim.Tier) { BuildFloor(); FitCamera(); }
            float dt = Time.deltaTime;

            foreach (var kv in _shelves)
            {
                var s = kv.Key; var v = kv.Value;
                for (int i = 0; i < v.units.Count; i++) v.units[i].SetActive(i < s.Stock);
                v.lowStockMarker.SetActive(s.Stock <= Mathf.Max(1, Mathf.FloorToInt(s.MaxStock * 0.25f)));
            }

            foreach (var kv in _customers)
            {
                var c = kv.Key; var v = kv.Value;
                bool moving = c.Phase == CustomerPhase.Walk;
                MovePerson(v, c.Position, c.Heading, moving, dt);
                if (v.basket != null) v.basket.SetActive(c.Items > 0);
                bool queued = c.Phase == CustomerPhase.Queued || c.Phase == CustomerPhase.Scanning;
                if (v.anim != null)
                    v.anim.Play(c.Angry ? "Walkout"
                        : moving ? (c.Items > 0 ? "WalkWithBasket" : "Walk")
                        : c.Phase == CustomerPhase.Pick ? "BrowseAndPick"
                        : c.Phase == CustomerPhase.Scanning ? "PayAndLeaveHappy"
                        : queued ? (c.PatienceFrac < 0.35f ? "Impatient" : "WaitInLine") : "Idle");
                if (v.moodGreen != null)
                {
                    bool show = queued && !c.Angry;
                    v.moodGreen.SetActive(show && c.PatienceFrac >= 0.6f);
                    v.moodYellow.SetActive(show && c.PatienceFrac >= 0.3f && c.PatienceFrac < 0.6f);
                    v.moodRed.SetActive((show && c.PatienceFrac < 0.3f) || c.Angry);
                }
                if (v.mood != null)
                {
                    v.mood.gameObject.SetActive(queued || c.Angry);
                    v.mood.material.color = c.Angry ? new Color(0.94f, 0.27f, 0.27f)
                        : c.Phase == CustomerPhase.Scanning ? new Color(0.22f, 0.74f, 0.97f)
                        : Color.Lerp(new Color(0.97f, 0.3f, 0.35f), new Color(0.3f, 0.87f, 0.5f), c.PatienceFrac);
                }
            }

            foreach (var kv in _stockers)
            {
                var a = kv.Key; var v = kv.Value;
                bool walking = a.Phase == StockerPhase.Walk || a.Phase == StockerPhase.Home;
                MovePerson(v, a.Position, a.Heading, walking, dt);
                if (v.basket != null) v.basket.SetActive(a.CarryingBox && (v.anim == null || !v.anim.HasClips));
                if (v.anim != null) v.anim.Play(a.Phase == StockerPhase.Stock ? "Restock" : walking ? (a.CarryingBox ? "CarryBox" : "Walk") : "Idle");
            }

            for (int i = 0; i < _cashierFigures.Count; i++)
            {
                bool on = i < _sim.Upg[UpgradeId.Cashier];
                _cashierFigures[i].SetActive(on);
                if (on)
                {
                    bool busy = i < _sim.CashierJobs.Count && _sim.CashierJobs[i].Busy;
                    var pa = _cashierFigures[i].GetComponent<PersonAnimator>();
                    if (pa != null) pa.Play(busy ? "Scan" : "Idle");
                }
            }

            HandleTaps();
        }

        void MovePerson(PersonView v, Vec2 p, float heading, bool moving, float dt)
        {
            var t = v.root.transform;
            t.localPosition = new Vector3(p.x, 0, p.z);
            var target = Quaternion.Euler(0, heading * Mathf.Rad2Deg, 0);
            t.localRotation = Quaternion.Slerp(t.localRotation, target, Mathf.Min(1, dt * turnSpeed));
            v.bob += dt * bobSpeed;
            bool animated = v.anim != null && v.anim.HasClips;
            if (v.body != null && !animated) v.body.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(v.bob)) * bobHeight : 0, 0);
        }

        // ------------------------------------------------------------------ input
        void HandleTaps()
        {
            var pointer = Pointer.current;
            if (pointer == null || cam == null || !pointer.press.wasPressedThisFrame) return;
            if (DebugHudBlocks(pointer.position.ReadValue())) return;
            var ray = cam.ScreenPointToRay(pointer.position.ReadValue());
            if (!Physics.Raycast(ray, out var hit, 200f)) return;
            var tap = hit.collider.GetComponentInParent<TapTarget>();
            if (tap == null) return;
            if (tap.kind == TapTarget.Kind.Shelf && tap.shelf != null) _sim.RestockShelf(tap.shelf);
            else if (tap.kind == TapTarget.Kind.Register) _sim.ManualScan();
        }

        /// <summary>Set by the HUD so taps on buttons don't also hit the store.</summary>
        public static System.Func<Vector2, bool> DebugHudBlocks = _ => false;

        // ------------------------------------------------------------------ camera
        public void FitCamera()
        {
            if (cam == null) return;
            float size = _sim.TierDef.floorSize;
            bool portrait = cam.aspect < 0.9f;
            cam.fieldOfView = 38f;
            var target = new Vector3(0, 0, 0.6f - (size - 11f) * 0.25f);
            var dir = (portrait ? new Vector3(0, 1.8f, 0.85f) : new Vector3(0, 1.05f, 0.95f)).normalized;
            float vf = cam.fieldOfView * Mathf.Deg2Rad;
            float hf = 2 * Mathf.Atan(Mathf.Tan(vf / 2) * cam.aspect);
            float d = Mathf.Max(size * (portrait ? 0.56f : 0.51f) / Mathf.Tan(hf / 2), size * (portrait ? 0.5f : 0.53f) / Mathf.Tan(vf / 2));
            cam.transform.position = target + dir * d;
            cam.transform.LookAt(target);
        }

        float _lastAspect;
        void LateUpdate()
        {
            if (cam != null && !Mathf.Approximately(cam.aspect, _lastAspect)) { _lastAspect = cam.aspect; if (_sim != null) FitCamera(); }
        }
    }
}
