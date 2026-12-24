using System;
using System.Collections.Generic;
using RetailBaron.Simulation;
using UnityEngine;

namespace RetailBaron.Store
{
    /// <summary>
    /// RB-2.8.2 Phase 2 (view half) — selectable expansion + front-wall
    /// cutaway.
    ///
    /// Expansion: gold purchase pads stand at the store edge for the next
    /// parcel in each direction (west / back / east). Tapping a pad (or its
    /// build-tray card) previews the parcel: the exact gain strip outlined
    /// in gold on the ground with corner posts and a fixed name/cost board.
    /// Confirming in the tray buys it in the sim; the view then rebuilds
    /// floor + dressing on the new footprint with a short build moment
    /// (gold flash over the new strip, corner posts rising) — the floor is
    /// placeable immediately, the animation is pure celebration.
    ///
    /// Front-wall cutaway (Mark: "Front wall of the store should show when
    /// you back away or zoom all the way out"): the facade + sign group
    /// fades by camera zoom (CameraMath.FrontWallAlpha) — solid zoomed out
    /// and in the exterior view, gone at gameplay framing, smoothstep in
    /// between, smoothed again over time so toggles never pop. Nothing
    /// billboards; the sign is fixed-mounted geometry like everything else.
    /// </summary>
    public partial class StoreView
    {
        // ------------------------------------------------------------ pads + preview
        Transform _padsGroup;
        readonly List<SpriteRenderer> _padGlows = new List<SpriteRenderer>();
        Transform _previewGroup;
        Material _previewFillMat;
        public SectionId? PreviewSection { get; private set; }
        public event Action<SectionId> SectionPadTapped;

        static readonly Color CandyRed = new Color(0.757f, 0.153f, 0.176f);

        /// <summary>URP transparent surface, fully: _Surface alone does not
        /// set blend state, so alpha was ignored (Phase 2 frame review).</summary>
        internal static void MakeTransparent(Material mat, int queue = 3000)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = queue;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
        }
        static readonly Color CreamBright = new Color(0.98f, 0.95f, 0.89f);

        /// <summary>The next parcel on sale in each direction: the cheapest one on that
        /// edge that is not owned, not outgrown, and whose prerequisite is met.</summary>
        IEnumerable<SectionId> NextPadSections()
        {
            if (_sim == null) yield break;
            foreach (char edge in "WBEF")
                foreach (var def in ExpansionSections.ByPrice)
                {
                    if (def.edge != edge || _sim.SectionOwned(def.id) || _sim.SectionOutgrown(def.id)) continue;
                    if (!def.prerequisite.HasValue || _sim.SectionOwned(def.prerequisite.Value)) yield return def.id;
                    break;
                }
        }

        static Sprite _padGlowSprite;
        /// <summary>A lit circle, 2.6 m across with its halo: soft fill, brighter rim, light fading off outside it.</summary>
        static Sprite PadGlowSprite
        {
            get
            {
                if (_padGlowSprite != null) return _padGlowSprite;
                const int N = 128; const float Rim = 0.62f;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float fill = 0.52f * (1f - Mathf.SmoothStep(0f, 1f, (d - Rim + 0.04f) / 0.08f));
                        float rim = 0.55f * Mathf.Exp(-Mathf.Pow((d - Rim) / 0.05f, 2f));
                        float halo = d > Rim ? 0.5f * Mathf.Pow(Mathf.Clamp01((1f - d) / (1f - Rim)), 2f) : 0f;
                        px[y * N + x] = new Color32(255, 204, 78, (byte)(Mathf.Clamp01(Mathf.Max(fill, halo) + rim) * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                return _padGlowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N / 2.6f);
            }
        }

        void TickPadGlow()
        {
            float a = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 1.8f);
            foreach (var g in _padGlows) if (g != null) g.color = new Color(1f, 1f, 1f, a);
        }

        void BuildSectionPads()
        {
            if (_padsGroup != null) Destroy(_padsGroup.gameObject);
            _padsGroup = null;
            _padGlows.Clear();
            if (_sim == null || _root == null) return;
            _padsGroup = new GameObject("SectionPads").transform;
            _padsGroup.SetParent(_root, false);
            var r = _sim.Footprint;
            foreach (var id in NextPadSections())
            {
                var def = ExpansionSections.Def(id);
                var (gain, strip, _) = _sim.SectionPreview(id);
                if (strip.Area < 0.05f) continue; // rank already covers it: no pad, tray card explains
                // Pad stands just outside the current wall, centred on the strip.
                Vector3 padPos = def.edge == 'W' ? new Vector3(r.MinX - 1.6f, 0, strip.CentreZ)
                    : def.edge == 'E' ? new Vector3(r.MaxX + 1.6f, 0, strip.CentreZ)
                    : def.edge == 'F' ? new Vector3(r.MaxX - 1.2f, 0, r.MaxZ + 2.3f) // clear of the door, the lamps and the shopfront pennants
                    : new Vector3(strip.CentreX, 0, r.MinZ - 1.1f);
                var pad = new GameObject("SectionPad_" + id);
                pad.transform.SetParent(_padsGroup, false);
                pad.transform.localPosition = padPos;
                // A soft pool of gold light on the ground, breathing slowly (TickPadGlow).
                var glow = new GameObject("PadGlow").AddComponent<SpriteRenderer>();
                glow.transform.SetParent(pad.transform, false);
                glow.transform.localPosition = new Vector3(0, 0.07f, 0);
                glow.transform.localRotation = Quaternion.Euler(90, 0, 0);
                glow.sprite = PadGlowSprite;
                _padGlows.Add(glow);
                // Fixed board on two posts: name + price, readable from the street side.
                foreach (float sx in new[] { -0.95f, 0.95f })
                {
                    var post = Prim(PrimitiveType.Cube, pad.transform, new Vector3(sx, 0.55f, -0.75f),
                        new Vector3(0.09f, 1.1f, 0.09f), GoldMat, "PadPost");
                    Destroy(post.GetComponent<Collider>());
                }
                // RB-B04.2: clear Baron Deco land boundary markers (low corner posts + gold ground border, no colliders).
                float padMinX = strip.MinX + 0.14f, padMaxX = strip.MaxX - 0.14f;
                float padMinZ = strip.MinZ + 0.14f, padMaxZ = strip.MaxZ - 0.14f;
                if (padMaxX > padMinX + 0.3f && padMaxZ > padMinZ + 0.3f)
                {
                    var fence = new GameObject("PlotBoundary_" + id).transform;
                    fence.SetParent(_padsGroup, false);
                    var walnut = new Color(0.42f, 0.275f, 0.196f);
                    foreach (var (cx, cz) in new[] { (padMinX, padMinZ), (padMaxX, padMinZ), (padMinX, padMaxZ), (padMaxX, padMaxZ) })
                    {
                        var post = Prim(PrimitiveType.Cube, fence, new Vector3(cx, 0.24f, cz), new Vector3(0.08f, 0.48f, 0.08f), walnut, "BoundPost");
                        var cap = Prim(PrimitiveType.Cube, fence, new Vector3(cx, 0.50f, cz), new Vector3(0.11f, 0.06f, 0.11f), GoldMat, "BoundCap");
                        Destroy(post.GetComponent<Collider>());
                        Destroy(cap.GetComponent<Collider>());
                    }
                    float bw = padMaxX - padMinX, bd = padMaxZ - padMinZ;
                    float midX = (padMinX + padMaxX) * 0.5f, midZ = (padMinZ + padMaxZ) * 0.5f;
                    foreach (var (rx, rz, sx, sz) in new[]
                    {
                        (midX, padMinZ, bw, 0.06f), (midX, padMaxZ, bw, 0.06f),
                        (padMinX, midZ, 0.06f, bd), (padMaxX, midZ, 0.06f, bd),
                    })
                    {
                        var rail = Prim(PrimitiveType.Cube, fence, new Vector3(rx, 0.03f, rz), new Vector3(sx, 0.04f, sz), GoldMat, "BoundLine");
                        Destroy(rail.GetComponent<Collider>());
                    }
                }
                Plaque(pad.transform, new Vector3(0, 1.45f, -0.75f), def.name, $"${def.cost:N0} · {gain:0} m²");
                var hit = pad.AddComponent<BoxCollider>();
                hit.center = new Vector3(0, 0.8f, 0);
                hit.size = new Vector3(1.9f, 1.8f, 1.9f);
                var tt = pad.AddComponent<TapTarget>();
                tt.kind = TapTarget.Kind.SectionPad;
                tt.section = id;
            }
        }

        /// <summary>A leaning red board with a gold frame and two cream lines, big enough
        /// to read at the default zoom. It leans back because the camera looks down.</summary>
        void Plaque(Transform parent, Vector3 pos, string title, string line)
        {
            var g = new GameObject("Plaque").transform;
            g.SetParent(parent, false); g.localPosition = pos; g.localRotation = Quaternion.Euler(-38f, 0, 0);
            var frame = Prim(PrimitiveType.Cube, g, Vector3.zero, new Vector3(2.78f, 1.10f, 0.08f), GoldMat, "PlaqueFrame");
            var board = Prim(PrimitiveType.Cube, g, new Vector3(0, 0, 0.03f), new Vector3(2.62f, 0.94f, 0.08f), CandyRed, "PlaqueBoard");
            foreach (var go in new[] { frame, board }) Destroy(go.GetComponent<Collider>());
            FixedBoardText(g, new Vector3(0, 0.21f, 0.09f), title.ToUpperInvariant(), 0.058f, CreamBright);
            FixedBoardText(g, new Vector3(0, -0.20f, 0.09f), line, 0.058f, CreamBright);
        }

        GameObject FixedBoardText(Transform parent, Vector3 pos, string text, float charSize, Color color)
        {
            var go = new GameObject("BoardText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, 180, 0); // readable from +z (street/camera side)
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = art != null ? art.displayFont : null;
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (art != null && art.displayFont != null)
                go.GetComponent<MeshRenderer>().material = art.displayFont.material;
            return go;
        }

        /// <summary>Show (or clear) the gold footprint preview for a parcel.</summary>
        public void SetSectionPreview(SectionId? id)
        {
            bool had = PreviewSection != null;
            PreviewSection = id;
            if (_previewGroup != null) Destroy(_previewGroup.gameObject);
            if (_previewFillMat != null) { Destroy(_previewFillMat); _previewFillMat = null; }
            _previewGroup = null;
            // The previewed plot's own for-sale pad steps out: one board, not two.
            if (_padsGroup != null)
                foreach (Transform pad in _padsGroup) pad.gameObject.SetActive(id == null || pad.name != "SectionPad_" + id);
            if (id == null && had) { _panTarget = _panBeforePreview; _zoomTarget = _zoomBeforePreview; }
            if (id == null || _sim == null || _root == null) return;
            if (!had) { _panBeforePreview = _panTarget; _zoomBeforePreview = _zoomTarget; }
            var def = ExpansionSections.Def(id.Value);
            var (gain, strip, _) = _sim.SectionPreview(id.Value);
            _previewGroup = new GameObject("SectionPreview").transform;
            _previewGroup.SetParent(_root, false);
            bool unlockOnly = gain < 0.05f;
            if (unlockOnly)
            {
                // Rank already covers the parcel's land line: highlight a crisp gold
                // boundary band along that edge so previewing still gives clear 3D feedback.
                var r = _sim.Footprint;
                strip = def.edge == 'W' ? new FootprintRect(r.MinX, Mathf.Min(r.MaxX, r.MinX + 2.0f), r.MinZ, r.MaxZ)
                    : def.edge == 'E' ? new FootprintRect(Mathf.Max(r.MinX, r.MaxX - 2.0f), r.MaxX, r.MinZ, r.MaxZ)
                    : def.edge == 'F' ? new FootprintRect(r.MinX, r.MaxX, Mathf.Max(r.MinZ, r.MaxZ - 1.0f), r.MaxZ)
                    : new FootprintRect(r.MinX, r.MaxX, r.MinZ, Mathf.Min(r.MaxZ, r.MinZ + 2.0f));
            }
            // The back wall stands between the camera and any plot behind it, so that
            // outline is drawn at the height of the wall top instead of on the grass.
            float lift = _previewLift = def.edge == 'B' && !unlockOnly ? BackWallTop : 0f;
            // Translucent gold fill over the exact gain strip (or unlock boundary band).
            var fillMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard"));
            _previewFillMat = fillMat;
            fillMat.SetColor("_BaseColor", new Color(0.98f, 0.78f, 0.28f, unlockOnly ? 0.24f : 0.36f));
            if (fillMat.HasProperty("_Color")) fillMat.SetColor("_Color", new Color(0.98f, 0.78f, 0.28f, unlockOnly ? 0.24f : 0.36f));
            MakeTransparent(fillMat, 2950);
            var fill = Prim(PrimitiveType.Cube, _previewGroup,
                new Vector3(strip.CentreX, lift + 0.04f, strip.CentreZ),
                new Vector3(strip.Width, 0.06f, strip.Depth), Color.white, "PreviewFill");
            fill.GetComponent<Renderer>().material = fillMat;
            Destroy(fill.GetComponent<Collider>());
            // Gold outline bars + corner posts with ball finials.
            void Bar(Vector3 pos, Vector3 scale)
            {
                var b = Prim(PrimitiveType.Cube, _previewGroup, pos, scale, GoldMat, "PreviewEdge");
                Destroy(b.GetComponent<Collider>());
            }
            float w = strip.Width, d = strip.Depth;
            Bar(new Vector3(strip.CentreX, lift + 0.09f, strip.MinZ + 0.07f), new Vector3(w, 0.14f, 0.16f));
            Bar(new Vector3(strip.CentreX, lift + 0.09f, strip.MaxZ - 0.07f), new Vector3(w, 0.14f, 0.16f));
            Bar(new Vector3(strip.MinX + 0.07f, lift + 0.09f, strip.CentreZ), new Vector3(0.16f, 0.14f, d));
            Bar(new Vector3(strip.MaxX - 0.07f, lift + 0.09f, strip.CentreZ), new Vector3(0.16f, 0.14f, d));
            foreach (float cx in new[] { strip.MinX + 0.12f, strip.MaxX - 0.12f })
                foreach (float cz in new[] { strip.MinZ + 0.12f, strip.MaxZ - 0.12f })
                {
                    var post = Prim(PrimitiveType.Cube, _previewGroup, new Vector3(cx, (lift + 1.3f) / 2f, cz),
                        new Vector3(0.15f, lift + 1.3f, 0.15f), CandyRed, "PreviewPost");
                    Destroy(post.GetComponent<Collider>());
                    var ball = Prim(PrimitiveType.Sphere, _previewGroup, new Vector3(cx, lift + 1.38f, cz),
                        Vector3.one * 0.24f, GoldMat, "PreviewFinial");
                    Destroy(ball.GetComponent<Collider>());
                }
            // On a narrow side plot the board leans outward, clear of the shop wall.
            _previewBoardX = def.edge == 'W' ? Mathf.Min(strip.CentreX, strip.MaxX - 1.5f)
                : def.edge == 'E' ? Mathf.Max(strip.CentreX, strip.MinX + 1.5f) : strip.CentreX;
            Plaque(_previewGroup, new Vector3(_previewBoardX, lift + 1.0f, strip.CentreZ), def.name,
                unlockOnly ? $"${def.cost:N0} · slots only" : $"${def.cost:N0} · {gain:0} m²");
            _previewStrip = strip;
            FrameSectionPreview();
        }

        Vector2 _panBeforePreview; float _zoomBeforePreview = 1f;
        FootprintRect _previewStrip;
        float _previewLift, _previewBoardX;
        const float BackWallTop = 2.7f;

        /// <summary>WO-05: ease the camera to where the whole outlined plot and its board sit
        /// between the top bar and the Build tray. Zooms out only as far as that takes.</summary>
        public void FrameSectionPreview()
        {
            if (PreviewSection == null || cam == null || CameraLocked || !_camBaseSet) return;
            if (ExteriorView) ToggleExteriorView();
            var keepPan = _pan; float keepZoom = _zoom;
            var goal = new Vector2(0.5f, 0.59f); var room = new Vector2(0.90f, 0.40f);
            for (float z = 0.85f; ; z -= 0.05f)
            {
                _zoom = Mathf.Max(CameraMath.MinZoom, z);
                _pan = new Vector2(_previewStrip.CentreX - _camBaseTarget.x, _previewStrip.CentreZ - _camBaseTarget.z);
                Vector2 size = Vector2.zero;
                for (int i = 0; i < 5; i++)
                {
                    ApplyCameraRig();
                    var (min, max) = PreviewOnScreen();
                    size = max - min;
                    var off = (min + max) * 0.5f - goal;
                    var at = new Vector3(_camBaseTarget.x + _pan.x, 0, _camBaseTarget.z + _pan.y);
                    float perX = cam.WorldToViewportPoint(at + Vector3.right).x - cam.WorldToViewportPoint(at + Vector3.left).x;
                    float perZ = cam.WorldToViewportPoint(at + Vector3.forward).y - cam.WorldToViewportPoint(at + Vector3.back).y;
                    _pan += new Vector2(off.x * 2f / perX, off.y * 2f / perZ);
                }
                if ((size.x <= room.x && size.y <= room.y) || _zoom <= CameraMath.MinZoom) break;
            }
            _panTarget = _pan; _zoomTarget = _zoom;
            _pan = keepPan; _zoom = keepZoom;
            ApplyCameraRig();
        }

        /// <summary>Screen box (0..1) of the previewed plot, corner posts and board included.</summary>
        public (Vector2 min, Vector2 max) PreviewOnScreen()
        {
            Vector2 min = Vector2.one * 9f, max = Vector2.one * -9f;
            void Add(float x, float y, float z)
            {
                Vector2 p = cam.WorldToViewportPoint(_root.TransformPoint(new Vector3(x, _previewLift + y, z)));
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            var s = _previewStrip;
            foreach (float y in new[] { 0f, 1.5f })
            {
                Add(s.MinX, y, s.MinZ); Add(s.MaxX, y, s.MinZ); Add(s.MinX, y, s.MaxZ); Add(s.MaxX, y, s.MaxZ);
            }
            foreach (float sx in new[] { -1.4f, 1.4f }) { Add(_previewBoardX + sx, 0.5f, s.CentreZ + 0.4f); Add(_previewBoardX + sx, 1.5f, s.CentreZ - 0.4f); }
            return (min, max);
        }

        // ------------------------------------------------------------ build moment
        float _buildMomentT = -1f;
        FootprintRect _buildStrip;
        Transform _buildFlash;
        Material _buildFlashMat;

        void OnSectionBuiltView(SectionId id)
        {
            // The sim already extended the footprint; rebuild architecture on
            // it and celebrate over the strip that was just gained.
            var (_, strip, _) = _sim.SectionPreview(id); // gain is 0 now; strip recomputed below
            _buildStrip = strip;
            BuildFloor();
            BuildDressing();
            FitCamera();
            BuildSectionPads();
            SetSectionPreview(null);
            _buildMomentT = 0f;
            if (_buildFlash != null) Destroy(_buildFlash.gameObject);
            _buildFlash = new GameObject("BuildMoment").transform;
            _buildFlash.SetParent(_root, false);
            PlacementConfirmed?.Invoke(new Vector3(_sim.Footprint.CentreX, 0, _sim.Footprint.CentreZ));
        }

        void Expansion282Frame(float dt)
        {
            TickFrontWall(dt);
            if (_buildMomentT < 0f) return;
            _buildMomentT += dt;
            float t = _buildMomentT / 1.1f;
            if (t >= 1f)
            {
                _buildMomentT = -1f;
                if (_buildFlash != null) Destroy(_buildFlash.gameObject);
                if (_buildFlashMat != null) { Destroy(_buildFlashMat); _buildFlashMat = null; }
                _buildFlash = null;
                return;
            }
            // Rising gold corner posts + a fading flash slab over the whole
            // (new) footprint edge strip: simple, readable, gone in ~1 s.
            if (_buildFlash != null && _buildFlash.childCount == 0)
            {
                var r = _sim.Footprint;
                if (_buildFlashMat != null) Destroy(_buildFlashMat);
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard"));
                _buildFlashMat = mat;
                mat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.4f, 0.35f));
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(1f, 0.85f, 0.4f, 0.35f));
                MakeTransparent(mat, 2960);
                var slab = Prim(PrimitiveType.Cube, _buildFlash,
                    new Vector3(r.CentreX, 0.06f, r.CentreZ),
                    new Vector3(r.Width, 0.08f, r.Depth), Color.white, "BuildFlash");
                slab.GetComponent<Renderer>().material = mat;
                Destroy(slab.GetComponent<Collider>());
                foreach (float cx in new[] { r.MinX + 0.15f, r.MaxX - 0.15f })
                    foreach (float cz in new[] { r.MinZ + 0.15f, r.MaxZ - 0.15f })
                    {
                        var post = Prim(PrimitiveType.Cube, _buildFlash, new Vector3(cx, 0.8f, cz),
                            new Vector3(0.16f, 1.6f, 0.16f), GoldMat, "BuildPost");
                        Destroy(post.GetComponent<Collider>());
                    }
            }
            if (_buildFlash != null)
            {
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.6f));
                _buildFlash.localScale = new Vector3(1f, rise, 1f);
                foreach (var rend in _buildFlash.GetComponentsInChildren<Renderer>())
                {
                    var c = rend.material.color;
                    c.a = rend.gameObject.name == "BuildFlash" ? 0.35f * (1f - t) : 1f - t * t;
                    rend.material.color = c;
                    if (rend.material.HasProperty("_BaseColor")) rend.material.SetColor("_BaseColor", c);
                }
            }
        }

        // ------------------------------------------------------------ front-wall cutaway
        readonly Dictionary<Renderer, (Material mat, Color col)> _frontBaseColors = new Dictionary<Renderer, (Material, Color)>();
        readonly List<Material> _frontClonedMats = new List<Material>();
        float _frontAlpha = -1f; // -1 = uninitialised (snap on first tick)

        void DisposeExpansion282Materials()
        {
            if (_previewFillMat != null) { Destroy(_previewFillMat); _previewFillMat = null; }
            if (_buildFlashMat != null) { Destroy(_buildFlashMat); _buildFlashMat = null; }
            foreach (var m in _frontClonedMats) if (m != null) Destroy(m);
            _frontClonedMats.Clear();
            _frontBaseColors.Clear();
        }

        /// <summary>Clone front-group materials into transparent variants and
        /// record base colours, so the fade never touches shared interior
        /// materials. Called at the end of BuildExterior.</summary>
        void PrepareFrontFade()
        {
            foreach (var m in _frontClonedMats) if (m != null) Destroy(m);
            _frontClonedMats.Clear();
            _frontBaseColors.Clear();
            if (_frontGroup == null) return;
            foreach (var rend in _frontGroup.GetComponentsInChildren<Renderer>(true))
            {
                var tm = rend.GetComponent<TextMesh>();
                if (tm != null) continue; // sign lettering fades via TextMesh.color
                var src = rend.sharedMaterial;
                if (src == null) continue;
                var mat = new Material(src);
                MakeTransparent(mat);
                rend.sharedMaterial = mat;
                _frontClonedMats.Add(mat);
                var baseCol = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color;
                _frontBaseColors[rend] = (mat, baseCol);
            }
            _frontAlpha = -1f;
            _exteriorColorKey28 = ""; // repaint sandbox colours into the registry next tick
        }

        /// <summary>Exterior-colour painting (StoreViewSign28) records its
        /// chosen colour here so the fade multiplies the right base.</summary>
        internal void NoteFrontBaseColor(Renderer rend, Color c)
        {
            if (rend != null && _frontBaseColors.TryGetValue(rend, out var entry))
                _frontBaseColors[rend] = (entry.mat, c);
        }

        public float FrontWallAlphaNow => Mathf.Max(0f, _frontAlpha);

        void TickFrontWall(float dt)
        {
            if (_frontGroup == null || _sim == null) return;
            float target = CameraMath.FrontWallAlpha(_zoom, ExteriorView);
            if (_frontAlpha < 0f) _frontAlpha = target;
            else _frontAlpha = Mathf.MoveTowards(_frontAlpha, target, dt * 2.6f);
            bool show = _frontAlpha > 0.004f;
            if (_frontGroup.gameObject.activeSelf != show) _frontGroup.gameObject.SetActive(show);
            if (!show) return;
            foreach (var kv in _frontBaseColors)
            {
                if (kv.Key == null || kv.Value.mat == null) continue;
                var c = kv.Value.col;
                c.a = kv.Value.col.a * _frontAlpha;
                kv.Value.mat.color = c;
                if (kv.Value.mat.HasProperty("_BaseColor")) kv.Value.mat.SetColor("_BaseColor", c);
            }
            foreach (var tm in _frontGroup.GetComponentsInChildren<TextMesh>(true))
            {
                var c = tm.color;
                if (Mathf.Abs(c.a - _frontAlpha) > 0.004f) { c.a = _frontAlpha; tm.color = c; }
            }
        }

        // ------------------------------------------------------------ facade detail
        /// <summary>Baron Deco storefront detail over the facade segments:
        /// pilasters with gold capitals, shop windows with gold mullions and
        /// cream glass, a striped fixed canopy over the entrance, and a
        /// burgundy plinth. All fixed geometry inside the front group, so it
        /// fades with the cutaway and widens with the footprint.</summary>
        void BuildFacadeDetail282(FootprintRect r, float frontZ, Vec2 door)
        {
            if (_frontGroup == null) return;
            var burgundy = new Color(0.35f, 0.07f, 0.13f);
            var glass = new Color(0.98f, 0.88f, 0.66f); // warm lit shop window, not grey slab
            float z = frontZ + 0.26f;
            // Plinth + gold string course along the whole front.
            var plinth = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(r.CentreX, 0.22f, z),
                new Vector3(r.Width, 0.44f, 0.1f), burgundy, "FacadePlinth");
            Destroy(plinth.GetComponent<Collider>());
            var course = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(r.CentreX, 2.72f, z),
                new Vector3(r.Width, 0.12f, 0.1f), GoldMat, "FacadeCourse");
            Destroy(course.GetComponent<Collider>());
            // Pilasters every ~2.75 m, skipping the entrance gap.
            for (float x = r.MinX + 0.35f; x <= r.MaxX - 0.3f; x += 2.75f)
            {
                if (Mathf.Abs(x - door.x) < 1.9f) continue;
                var pil = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, 1.6f, z),
                    new Vector3(0.34f, 3.2f, 0.12f), burgundy, "FacadePilaster");
                Destroy(pil.GetComponent<Collider>());
                var cap = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, 3.02f, z + 0.02f),
                    new Vector3(0.46f, 0.16f, 0.16f), GoldMat, "FacadeCapital");
                Destroy(cap.GetComponent<Collider>());
                var foot = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, 0.52f, z + 0.02f),
                    new Vector3(0.46f, 0.16f, 0.16f), GoldMat, "FacadePilasterFoot");
                Destroy(foot.GetComponent<Collider>());
            }
            // Shop windows between pilasters, either side of the door.
            for (float x = r.MinX + 1.72f; x <= r.MaxX - 1.2f; x += 2.75f)
            {
                if (Mathf.Abs(x - door.x) < 2.4f) continue;
                var frame = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, 1.55f, z),
                    new Vector3(1.9f, 1.9f, 0.08f), GoldMat, "WindowFrame");
                Destroy(frame.GetComponent<Collider>());
                var pane = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, 1.55f, z + 0.03f),
                    new Vector3(1.74f, 1.74f, 0.05f), glass, "WindowGlass");
                // Phase 4: the shop window glows from inside, with shelf
                // silhouettes against the light — not a flat cream slab.
                pane.GetComponent<Renderer>().material = LowPoly.LowPolyPalette.EmissiveMat(
                    new Color(0.99f, 0.90f, 0.70f), new Color(0.62f, 0.46f, 0.24f));
                Destroy(pane.GetComponent<Collider>());
                foreach (float sy in new[] { 1.05f, 1.55f, 2.05f })
                {
                    var shelfLine = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, sy, z + 0.065f),
                        new Vector3(1.56f, 0.07f, 0.03f), burgundy, "WindowShelfLine");
                    Destroy(shelfLine.GetComponent<Collider>());
                    for (int gi = 0; gi < 4; gi++)
                    {
                        var goods = Prim(PrimitiveType.Cube, _frontGroup,
                            new Vector3(x - 0.58f + gi * 0.39f, sy + 0.17f, z + 0.065f),
                            new Vector3(0.24f, 0.27f, 0.03f),
                            gi % 2 == 0 ? CandyRed : GoldMat, "WindowGoods");
                        Destroy(goods.GetComponent<Collider>());
                    }
                }
                var crossbar = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, 1.55f, z + 0.07f),
                    new Vector3(1.74f, 0.07f, 0.04f), GoldMat, "WindowCrossbar");
                Destroy(crossbar.GetComponent<Collider>());
                foreach (float off in new[] { -0.44f, 0.44f })
                {
                    var mull = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x + off, 1.55f, z + 0.06f),
                        new Vector3(0.07f, 1.74f, 0.04f), GoldMat, "WindowMullion");
                    Destroy(mull.GetComponent<Collider>());
                }
                var sill = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(x, 0.55f, z + 0.05f),
                    new Vector3(2.0f, 0.1f, 0.14f), CreamBright, "WindowSill");
                Destroy(sill.GetComponent<Collider>());
            }
            // Entrance canopy: candy/gold striped fixed awning over the door.
            for (int i = 0; i < 7; i++)
            {
                var stripe = Prim(PrimitiveType.Cube, _frontGroup,
                    new Vector3(door.x - 1.8f + i * 0.6f, 2.62f, frontZ + 0.72f),
                    new Vector3(0.6f, 0.09f, 1.25f), i % 2 == 0 ? CandyRed : CreamBright, "CanopyStripe");
                stripe.transform.localRotation = Quaternion.Euler(16f, 0, 0);
                Destroy(stripe.GetComponent<Collider>());
            }
            var canopyEdge = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(door.x, 2.42f, frontZ + 1.28f),
                new Vector3(4.2f, 0.16f, 0.07f), GoldMat, "CanopyEdge");
            Destroy(canopyEdge.GetComponent<Collider>());
            // Door surround: burgundy posts + gold lintel.
            foreach (float sx in new[] { -1.7f, 1.7f })
            {
                var post = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(door.x + sx, 1.35f, z),
                    new Vector3(0.3f, 2.7f, 0.14f), burgundy, "DoorPost");
                Destroy(post.GetComponent<Collider>());
            }
            var lintel = Prim(PrimitiveType.Cube, _frontGroup, new Vector3(door.x, 2.78f, z),
                new Vector3(3.7f, 0.2f, 0.16f), GoldMat, "DoorLintel");
            Destroy(lintel.GetComponent<Collider>());
        }
    }
}
