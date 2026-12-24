using System.Collections.Generic;
using RetailBaron.Characters;
using RetailBaron.Simulation;
using RetailBaron.Store.LowPoly;
using UnityEngine;

namespace RetailBaron.Store
{
    /// <summary>
    /// Alpha store view: the reason icon over an unhappy shopper (WO-08), the
    /// till model that matches its tier (WO-07) and the Baron's career stage (WO-03).
    /// </summary>
    public partial class StoreView
    {
        // ------------------------------------------------------------------ why they're unhappy
        static readonly Sprite[] _reasonSprites = new Sprite[5];
        static readonly Color ReasonInk = new Color(0.17f, 0.05f, 0.07f);

        /// <summary>A small badge that says WHY: empty shelf, mess, waiting or price.
        /// Shown to anyone annoyed, and to a queue that is losing patience.</summary>
        void SyncReasonBadge(PersonView v, Customer c)
        {
            var band = StoreSimulation.BandFor(c);
            var why = c.ReasonNow;
            bool show = !c.IsThief && why != MoodReason.None && (band == MoodBand.Annoyed || band == MoodBand.Leaving);
            if (v.reason == null)
            {
                if (!show) return;
                var go = new GameObject("ReasonBadge");
                go.transform.SetParent(v.root.transform, false);
                v.reason = go.AddComponent<SpriteRenderer>();
            }
            if (v.reason.gameObject.activeSelf != show) v.reason.gameObject.SetActive(show);
            if (!show) return;
            v.reason.sprite = ReasonSprite(why);
            v.reason.color = band == MoodBand.Leaving ? new Color(1f, 0.55f, 0.50f) : Color.white;
            v.reason.transform.position = v.root.transform.position + Vector3.up * 2.12f;
            v.reason.transform.rotation = FixedLabelRot28;
            // The badge replaces the plain amber/red face: one icon, one message.
            if (v.moodYellow != null) v.moodYellow.SetActive(false);
            if (v.moodRed != null) v.moodRed.SetActive(false);
        }

        static Sprite ReasonSprite(MoodReason why)
        {
            int k = (int)why;
            if (_reasonSprites[k] != null) return _reasonSprites[k];
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Reason_" + why, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                    float r = p.magnitude;
                    var col = Color.Lerp(new Color(0.76f, 0.08f, 0.12f), new Color(0.98f, 0.95f, 0.88f), Edge(0.82f - r));
                    col = Color.Lerp(col, ReasonInk, Edge(-Glyph(why, p)));
                    col.a = Edge(0.97f - r);
                    px[y * n + x] = col;
                }
            tex.SetPixels(px); tex.Apply(false, true);
            return _reasonSprites[k] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 0.46f);
        }

        static float Edge(float d) => Mathf.Clamp01(d * 40f + 0.5f);
        static float Box(Vector2 p, Vector2 at, Vector2 half) => Mathf.Max(Mathf.Abs(p.x - at.x) - half.x, Mathf.Abs(p.y - at.y) - half.y);
        static float Line(Vector2 p, Vector2 a, Vector2 b, float w)
        {
            var ab = b - a;
            return (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)).magnitude - w;
        }

        /// <summary>Signed distance to each glyph (negative = ink).</summary>
        static float Glyph(MoodReason why, Vector2 p)
        {
            switch (why)
            {
                case MoodReason.EmptyShelf: // two uprights and three bare boards
                    float d = Mathf.Min(Box(p, new Vector2(-0.44f, 0), new Vector2(0.06f, 0.46f)), Box(p, new Vector2(0.44f, 0), new Vector2(0.06f, 0.46f)));
                    foreach (float y in new[] { 0.40f, 0f, -0.40f }) d = Mathf.Min(d, Box(p, new Vector2(0, y), new Vector2(0.44f, 0.055f)));
                    return d;
                case MoodReason.Mess: // a drop over a puddle
                    float drop = Mathf.Min((p - new Vector2(0, 0.12f)).magnitude - 0.20f,
                        Mathf.Max(Mathf.Abs(p.x) - (0.52f - p.y) * 0.45f, Mathf.Max(p.y - 0.52f, 0.12f - p.y)));
                    return Mathf.Min(drop, new Vector2(p.x / 0.55f, (p.y + 0.36f) / 0.17f).magnitude * 0.17f - 0.17f);
                case MoodReason.Wait: // a clock
                    float ring = Mathf.Abs(p.magnitude - 0.48f) - 0.065f;
                    return Mathf.Min(ring, Mathf.Min(Line(p, Vector2.zero, new Vector2(0, 0.32f), 0.05f), Line(p, Vector2.zero, new Vector2(0.23f, -0.10f), 0.05f)));
                default: // a dollar sign: two half rings and a bar
                    float top = Mathf.Abs((p - new Vector2(0, 0.17f)).magnitude - 0.19f) - 0.06f;
                    if (p.x > 0.02f && p.y < 0.17f && p.y > 0f) top = 1f;
                    float low = Mathf.Abs((p - new Vector2(0, -0.17f)).magnitude - 0.19f) - 0.06f;
                    if (p.x < -0.02f && p.y > -0.17f && p.y < 0f) low = 1f;
                    return Mathf.Min(Mathf.Min(top, low), Box(p, Vector2.zero, new Vector2(0.045f, 0.52f)));
            }
        }

        // ------------------------------------------------------------------ the till follows its tier
        int _builtRegisterTier = -1;

        void BuildRegisterModel()
        {
            _register = UseLowPoly
                ? BuildLowPolyCheckout(_regGroup)
                : (art != null && art.register != null)
                    ? Spawn(art.register, _regGroup, Vector3.zero, "Register").transform
                    : Prim(PrimitiveType.Cube, _regGroup, Vector3.up * 0.45f, new Vector3(1.6f, 0.9f, 0.7f), new Color(0.5f, 0.11f, 0.11f), "Register").transform;
            EnsureCollider(_register.gameObject);
            _register.gameObject.AddComponent<TapTarget>().kind = TapTarget.Kind.Register;
            _builtRegisterTier = _sim.RegisterTier;
        }

        void SyncRegisterTier()
        {
            if (_register == null || _builtRegisterTier == _sim.RegisterTier) return;
            Destroy(_register.gameObject);
            BuildRegisterModel();
        }

        // ------------------------------------------------------------------ the Baron's career stage
        int _baronStageShown = -1;
        PersonAnimator _baronStageOn;
        public int BaronStageNow => BaronStages.StageForRank(EffectiveRank);

        void SyncBaronStage()
        {
            int stage = BaronStageNow;
            if (_baronAnim == null || (stage == _baronStageShown && _baronStageOn == _baronAnim)) return;
            _baronStageShown = stage; _baronStageOn = _baronAnim;
            if (_baronAnim.GetComponentInChildren<Cast282Figure>() != null) BaronStages.Apply(_baronAnim.gameObject, stage);
            if (_portrait28 != null) _portrait28.SetStage(stage);
        }
    }
}
