using System.Collections.Generic;
using RetailBaron.Core;
using RetailBaron.Simulation;
using RetailBaron.UI;
using UnityEngine;

namespace RetailBaron.Feel
{
    /// <summary>
    /// Juice for the 12-trigger table (JUICE_AND_FEEDBACK_NOTES.md): floating cash,
    /// combo flare, restock pop, sold-out flash, walkout cue, goal stamp, tier-up
    /// (biggest moment), upgrade pulse, rush flare, buyout gold takeover.
    /// IMGUI overlays + screen flashes; no particle prefabs required. Palette-aligned
    /// (navy #0B1120, gold #FACC15, cream) — no rainbow. Reduced Motion swaps big
    /// moves for color flashes and removes camera shake. Never blocks input:
    /// overlays are draw-only and taps pass through to StoreView/GameHud.
    /// Haptics use Handheld.Vibrate (single fixed buzz; no amplitude control on
    /// Android via this API, and iOS treats it as a short impact) gated by
    /// GameSettings.VibrationOn, reserved for major moments + manual sales.
    /// </summary>
    public class JuiceDirector : MonoBehaviour
    {
        public GameLoop game;
        public Camera cam;

        struct FloatText { public string text; public Vector2 pos; public float t, life, size; public Color color; }
        struct Flash { public Color color; public float t, life, peak; }
        struct Stamp { public string text; public float t, life; public Color color; }

        readonly List<FloatText> _floats = new List<FloatText>();
        readonly List<Flash> _flashes = new List<Flash>();
        readonly List<Stamp> _stamps = new List<Stamp>();
        StoreSimulation _hooked;
        Texture2D _px;
        float _shakeT, _shakeAmp;
        Vector3 _camBase;
        bool _camBaseSet;
        int _walkoutStreak;

        static readonly Color Gold = new Color(0.980f, 0.800f, 0.082f);       // #FACC15
        static readonly Color Cream = new Color(0.953f, 0.918f, 0.847f);      // #F3EAD8
        static readonly Color Navy = new Color(0.043f, 0.067f, 0.125f);       // #0B1120
        static readonly Color Alert = new Color(0.85f, 0.32f, 0.25f);

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameLoop>();
            if (cam == null) cam = Camera.main;
            _px = new Texture2D(1, 1);
            _px.SetPixel(0, 0, Color.white);
            _px.Apply();
        }

        void Update()
        {
            if (game != null && game.Sim != null) Hook(game.Sim);
            float dt = Time.deltaTime;
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i]; f.t += dt;
                if (!GameSettings.ReducedMotion) f.pos.y -= 60f * dt; // rise (IMGUI y is down)
                _floats[i] = f;
                if (f.t >= f.life) _floats.RemoveAt(i);
            }
            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                var f = _flashes[i]; f.t += dt; _flashes[i] = f;
                if (f.t >= f.life) _flashes.RemoveAt(i);
            }
            for (int i = _stamps.Count - 1; i >= 0; i--)
            {
                var s = _stamps[i]; s.t += dt; _stamps[i] = s;
                if (s.t >= s.life) _stamps.RemoveAt(i);
            }
            ApplyShake(dt);
        }

        void Hook(StoreSimulation s)
        {
            if (_hooked == s) return;
            _hooked = s;
            // 1/2. Sale manual (stronger) / auto (lighter); combo multiplies feel
            s.OnSale += (c, amt, manual) =>
            {
                float scale = Mathf.Max(1f, Screen.dpi > 0 ? Screen.dpi / 160f : Screen.height / 900f);
                float jitter = (Random.value - 0.5f) * 80f * scale;
                AddFloat($"+${amt:N0}",
                    new Vector2(Screen.width * 0.5f + jitter, Screen.height * (manual ? 0.42f : 0.48f)),
                    manual ? 30f : 20f, manual ? Gold : Cream, manual ? 1.1f : 0.8f);
                if (manual) Vibrate();
                // 3. Combo step flare
                if (s.Combo > 1.15f) AddFlash(Gold, 0.10f, 0.25f);
            };
            // 4. Restock pop
            s.OnRestock += (sh, units, cost) =>
            {
                AddFloat($"+{units} stocked", new Vector2(Screen.width * 0.5f, Screen.height * 0.55f), 18f, Cream, 0.8f);
                AddFlash(Cream, 0.06f, 0.2f);
            };
            s.OnShelfBuilt += sh =>
            {
                AddFloat("Shelf built", new Vector2(Screen.width * 0.5f, Screen.height * 0.55f), 20f, Gold, 1f);
                AddFlash(Gold, 0.10f, 0.3f);
            };
            // 5. Sold out flash
            s.OnSoldOut += (c, sh) =>
            {
                AddFloat("Sold out", new Vector2(Screen.width * 0.5f, Screen.height * 0.38f), 20f, Alert, 1f);
                AddFlash(Alert, 0.12f, 0.3f);
            };
            // 6. Walkout cue — a real cost, not a joke
            s.OnWalkout += c =>
            {
                _walkoutStreak++;
                AddFloat("Walkout", new Vector2(Screen.width * 0.5f, Screen.height * 0.34f), 20f, Alert, 1f);
                AddFlash(Alert, _walkoutStreak >= 3 ? 0.22f : 0.12f, 0.35f);
                if (_walkoutStreak >= 3) { Vibrate(); _walkoutStreak = 0; }
            };
            s.OnCustomerLeft += c => { if (c != null && !c.Angry) _walkoutStreak = 0; };
            // 7. Goal stamp
            s.OnGoalComplete += (n, g) =>
            {
                AddStamp($"Goal complete  +${g.reward:N0}", Gold);
                AddFlash(Gold, 0.16f, 0.4f);
                Vibrate();
            };
            // 8. Tier up — biggest moment (with buyout)
            s.OnTierUp += t =>
            {
                AddStamp(s.TierDef.name, Gold, 2.2f);
                AddFlash(Gold, 0.45f, 0.9f);
                Shake(0.35f, 0.12f);
                Vibrate();
            };
            // 9. Upgrade pulse
            s.OnUpgrade += (id, lvl) =>
            {
                AddFloat($"{s.E.Upgrade(id).name} Lv {lvl}", new Vector2(Screen.width * 0.5f, Screen.height * 0.6f), 20f, Gold, 1f);
                AddFlash(Gold, 0.10f, 0.3f);
            };
            // 10/11. Rush start/end (banner itself is GameHud's; juice adds flare)
            s.OnRushStart += () => { AddFlash(Gold, 0.25f, 0.5f); Vibrate(); };
            s.OnRushEnd += () => AddFlash(Cream, 0.10f, 0.4f);
            // 12. Rival buyout — gold takeover
            s.OnBuyout += r =>
            {
                AddStamp($"{r.name} acquired", Gold, 2.2f);
                AddFlash(Gold, 0.55f, 1.1f);
                Shake(0.3f, 0.10f);
                Vibrate();
            };
        }

        void AddFloat(string text, Vector2 pos, float size, Color color, float life)
        {
            if (_floats.Count > 24) _floats.RemoveAt(0); // fewer, sharper — no spam
            _floats.Add(new FloatText { text = text, pos = pos, size = size, color = color, life = life });
        }

        void AddFlash(Color color, float peak, float life) =>
            _flashes.Add(new Flash { color = color, peak = peak, life = life });

        void AddStamp(string text, Color color, float life = 1.6f) =>
            _stamps.Add(new Stamp { text = text, color = color, life = life });

        void Vibrate()
        {
            if (GameSettings.VibrationOn) Handheld.Vibrate();
        }

        void Shake(float seconds, float amp)
        {
            if (GameSettings.ReducedMotion) return; // reduced motion: flashes only
            _shakeT = seconds;
            _shakeAmp = amp;
        }

        void ApplyShake(float dt)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (!_camBaseSet) { _camBase = cam.transform.position; _camBaseSet = true; }
            if (_shakeT > 0)
            {
                _shakeT -= dt;
                float a = _shakeAmp * Mathf.Clamp01(_shakeT / 0.35f);
                cam.transform.position = _camBase + new Vector3(
                    (Random.value - 0.5f) * 2f * a, (Random.value - 0.5f) * 2f * a, 0f);
                if (_shakeT <= 0) cam.transform.position = _camBase;
            }
        }

        void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.dpi > 0 ? Screen.dpi / 160f : Screen.height / 900f);

            foreach (var f in _flashes)
            {
                float a = f.peak * (1f - f.t / f.life);
                var old = GUI.color;
                GUI.color = new Color(f.color.r, f.color.g, f.color.b, a);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _px);
                GUI.color = old;
            }

            foreach (var f in _floats)
            {
                float a = 1f - Mathf.Clamp01(f.t / f.life);
                float pop = GameSettings.ReducedMotion ? 1f
                    : 1f + 0.25f * Mathf.Max(0f, 1f - f.t / 0.15f); // 1.25 -> 1.0 pop-in
                var style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(f.size * scale * pop),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(f.color.r, f.color.g, f.color.b, a) }
                };
                GUI.Label(new Rect(f.pos.x - 160 * scale, f.pos.y - 20 * scale, 320 * scale, 44 * scale), f.text, style);
            }

            foreach (var s in _stamps)
            {
                float a = 1f - Mathf.Clamp01(s.t / s.life);
                float pop = GameSettings.ReducedMotion ? 1f
                    : 1f + 0.35f * Mathf.Max(0f, 1f - s.t / 0.2f);
                float w = Screen.width * 0.86f, h = 64 * scale;
                var rect = new Rect((Screen.width - w) / 2f, Screen.height * 0.26f, w, h);
                var old = GUI.color;
                GUI.color = new Color(Navy.r, Navy.g, Navy.b, 0.88f * a);
                GUI.DrawTexture(rect, _px);
                GUI.color = new Color(s.color.r, s.color.g, s.color.b, a);
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4 * scale), _px);
                GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - 4 * scale, rect.width, 4 * scale), _px);
                GUI.color = old;
                var style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(24 * scale * pop),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(s.color.r, s.color.g, s.color.b, a) }
                };
                GUI.Label(rect, s.text, style);
            }
        }
    }
}
