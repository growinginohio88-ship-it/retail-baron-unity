using System;
using System.Collections.Generic;
using RetailBaron.Core;
using RetailBaron.Simulation;
using RetailBaron.Store;
using UnityEngine;

namespace RetailBaron.UI
{
    /// <summary>
    /// Command-panel HUD (IMGUI, same tech as DebugHud so no new package deps).
    /// Hierarchy per Docs/AAA_Polish_Package/Scripts/UI/HUD_POLISH_NOTES.md:
    /// cash largest top-left in the safe area, goal card (never covered by toasts —
    /// toasts render below it), reputation bar, combo meter only while active,
    /// full-width rush banner, bottom dock Shelf/Restock/Expand with gold glow when
    /// affordable, Upgrades/Town/Settings sheets, Welcome Back offline panel.
    /// Portrait-first; scales by dpi like DebugHud; pads by Screen.safeArea.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        public GameLoop game;

        enum Sheet { None, Upgrades, Town, Settings }
        Sheet _sheet = Sheet.None;
        bool _confirmReset;

        readonly List<string> _toasts = new List<string>();
        readonly List<float> _toastT = new List<float>();
        readonly List<Rect> _blockRects = new List<Rect>();
        StoreSimulation _hooked;

        float _scale = 1f;
        Texture2D _px;
        GUIStyle _cash, _label, _small, _title, _button, _buttonGold, _buttonDim, _toastStyle;

        static readonly Color Navy = new Color(0.043f, 0.067f, 0.125f, 0.92f);   // #0B1120
        static readonly Color NavySoft = new Color(0.118f, 0.161f, 0.231f, 0.92f); // #1E293B
        static readonly Color Cream = new Color(0.953f, 0.918f, 0.847f);          // #F3EAD8
        static readonly Color Gold = new Color(0.980f, 0.800f, 0.082f);           // #FACC15
        static readonly Color GoldDeep = new Color(0.831f, 0.635f, 0.090f);       // #D4A017
        static readonly Color RepGood = new Color(0.30f, 0.72f, 0.45f);
        static readonly Color RepLow = new Color(0.85f, 0.32f, 0.25f);

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameLoop>();
            _px = new Texture2D(1, 1);
            _px.SetPixel(0, 0, Color.white);
            _px.Apply();
        }

        void OnEnable()
        {
            // Same delegate DebugHud used: taps on HUD panels must not fall through
            // to the store. Pointer position is bottom-left origin; IMGUI is top-left.
            StoreView.DebugHudBlocks = p =>
            {
                var gui = new Vector2(p.x, Screen.height - p.y);
                foreach (var r in _blockRects) if (r.Contains(gui)) return true;
                return false;
            };
        }

        void Hook(StoreSimulation s)
        {
            if (_hooked == s) return;
            _hooked = s;
            s.OnGoalComplete += (n, g) => Toast($"Goal complete: {g.text}  +${g.reward:N0}");
            s.OnRushStart += () => Toast("Rush hour — traffic surging");
            s.OnRushEnd += () => Toast("Rush over — floor settling");
            s.OnTierUp += t => Toast($"{s.TierDef.name} unlocked");
            s.OnWalkout += c => { if (s.Rep < 50f) Toast("Reputation falling — restock empty shelves"); };
            s.OnBuyout += r => Toast($"{r.name} acquired");
            s.OnShelfBuilt += sh => Toast("Shelf built");
        }

        void Toast(string msg)
        {
            _toasts.Add(msg);
            _toastT.Add(3.5f);
            if (_toasts.Count > 3) { _toasts.RemoveAt(0); _toastT.RemoveAt(0); }
        }

        void Update()
        {
            for (int i = _toastT.Count - 1; i >= 0; i--)
            {
                _toastT[i] -= Time.deltaTime;
                if (_toastT[i] <= 0) { _toasts.RemoveAt(i); _toastT.RemoveAt(i); }
            }
        }

        void Styles()
        {
            _scale = Mathf.Max(1f, Screen.dpi > 0 ? Screen.dpi / 160f : Screen.height / 900f);
            int fs = Mathf.RoundToInt(15 * _scale);
            _label = new GUIStyle(GUI.skin.label) { fontSize = fs, wordWrap = true, normal = { textColor = Cream } };
            _small = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(13 * _scale) };
            _cash = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(34 * _scale), fontStyle = FontStyle.Bold, normal = { textColor = Cream } };
            _title = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(20 * _scale), fontStyle = FontStyle.Bold };
            _button = new GUIStyle(GUI.skin.button) { fontSize = fs, wordWrap = true, fontStyle = FontStyle.Bold };
            _buttonGold = new GUIStyle(_button) { normal = { textColor = new Color(0.10f, 0.08f, 0.02f) } };
            _buttonDim = new GUIStyle(_button) { normal = { textColor = new Color(0.55f, 0.58f, 0.62f) } };
            _toastStyle = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        }

        void Panel(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _px);
            GUI.color = old;
        }

        void Bar(Rect r, float frac, Color fill)
        {
            Panel(r, new Color(0f, 0f, 0f, 0.45f));
            var inner = new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(frac), r.height - 4);
            Panel(inner, fill);
        }

        // Big dock/sheet button: gold glow fill when affordable, dim when not.
        bool BigButton(Rect r, string text, bool affordable)
        {
            if (affordable)
            {
                var glow = new Rect(r.x - 3 * _scale, r.y - 3 * _scale, r.width + 6 * _scale, r.height + 6 * _scale);
                Panel(glow, new Color(Gold.r, Gold.g, Gold.b, 0.35f));
                Panel(r, GoldDeep);
            }
            else Panel(r, new Color(0.16f, 0.19f, 0.25f, 0.9f));
            return GUI.Button(r, text, affordable ? _buttonGold : _buttonDim);
        }

        void OnGUI()
        {
            if (game == null || game.Sim == null) return;
            var s = game.Sim;
            Hook(s);
            Styles();
            _blockRects.Clear();

            var safe = Screen.safeArea;
            float pad = 10 * _scale;
            float left = safe.x + pad;
            float top = Screen.height - (safe.y + safe.height) + pad; // safeArea is bottom-left origin
            float width = safe.width - pad * 2;
            float bottom = Screen.height - safe.y - pad;

            // ---- Rush banner: full width, only while rushing ----
            float y = top;
            if (s.Rushing)
            {
                var banner = new Rect(0, y - pad, Screen.width, 34 * _scale);
                Panel(banner, GoldDeep);
                GUI.Label(banner, $"RUSH HOUR — {s.RushT:0}s", new GUIStyle(_toastStyle) { normal = { textColor = Navy } });
                y += 30 * _scale;
            }

            // ---- Cash (largest) + tier, reputation bar ----
            var cashRect = new Rect(left, y, width * 0.62f, 44 * _scale);
            GUI.Label(cashRect, $"${Math.Floor(s.Cash):N0}", _cash);
            GUI.Label(new Rect(left + width * 0.62f, y + 6 * _scale, width * 0.38f, 40 * _scale),
                $"{s.TierDef.name}\nTier {s.Tier}", new GUIStyle(_small) { alignment = TextAnchor.UpperRight });
            y += 46 * _scale;

            GUI.Label(new Rect(left, y, 90 * _scale, 20 * _scale), $"Rep {s.Rep:0}", _small);
            Bar(new Rect(left + 78 * _scale, y + 4 * _scale, width * 0.45f, 12 * _scale),
                s.Rep / 100f, s.Rep < 50f ? RepLow : RepGood);

            // Combo meter only when > 1.0 / window active
            if (s.Combo > 1.001f && s.ComboTimer > 0)
            {
                float cx = left + width * 0.62f;
                GUI.Label(new Rect(cx, y, width * 0.38f, 20 * _scale), $"Combo x{s.Combo:0.00}", _small);
                Bar(new Rect(cx, y + 20 * _scale, width * 0.36f, 8 * _scale),
                    s.ComboTimer / Mathf.Max(0.01f, s.E.comboWindow), Gold);
            }
            y += 26 * _scale;

            // ---- Goal card (toasts go below this, never over it) ----
            var goalRect = new Rect(left, y, width, 58 * _scale);
            Panel(goalRect, Navy);
            Panel(new Rect(goalRect.x, goalRect.y, 4 * _scale, goalRect.height), Gold);
            _blockRects.Add(goalRect);
            if (s.AllGoalsDone)
            {
                GUI.Label(new Rect(left + 12 * _scale, y + 8 * _scale, width - 24 * _scale, 44 * _scale),
                    "Every goal complete. Open a franchise to start again richer.", _label);
            }
            else
            {
                var g = s.CurrentGoal;
                GUI.Label(new Rect(left + 12 * _scale, y + 5 * _scale, width - 110 * _scale, 34 * _scale),
                    $"Goal {s.GoalIdx + 1}/{s.E.goals.Count}: {g.text}", _label);
                GUI.Label(new Rect(left + width - 100 * _scale, y + 5 * _scale, 88 * _scale, 24 * _scale),
                    $"+${g.reward:N0}", new GUIStyle(_label) { alignment = TextAnchor.UpperRight, normal = { textColor = Gold } });
                double val = s.GoalValue(g);
                Bar(new Rect(left + 12 * _scale, y + 40 * _scale, width - 24 * _scale, 10 * _scale),
                    g.target > 0 ? (float)(val / g.target) : 0f, Gold);
            }
            y += 64 * _scale;

            // ---- Toasts below the goal card ----
            foreach (var t in _toasts)
            {
                var tr = new Rect(left, y, width, 26 * _scale);
                Panel(tr, NavySoft);
                GUI.Label(tr, t, _toastStyle);
                y += 30 * _scale;
            }

            // ---- Welcome Back (offline earnings): one line, one CTA ----
            if (game.PendingOffline != null)
            {
                var r = game.PendingOffline;
                float w = Mathf.Min(width, 440 * _scale), h = 170 * _scale;
                var rect = new Rect((Screen.width - w) / 2, Screen.height * 0.32f, w, h);
                Panel(rect, Navy);
                Panel(new Rect(rect.x, rect.y, rect.width, 4 * _scale), Gold);
                _blockRects.Add(rect);
                GUI.Label(new Rect(rect.x + 16 * _scale, rect.y + 14 * _scale, w - 32 * _scale, 30 * _scale), "Welcome back", _title);
                string line = r.NoCashier
                    ? "Hire a Cashier and your store earns while you are away."
                    : $"Earned while away: ${r.Total:N0}" + (r.ShelvesRanDry ? "  (shelves ran dry)" : "");
                GUI.Label(new Rect(rect.x + 16 * _scale, rect.y + 52 * _scale, w - 32 * _scale, 48 * _scale), line, _label);
                if (BigButton(new Rect(rect.x + 16 * _scale, rect.y + h - 62 * _scale, w - 32 * _scale, 48 * _scale),
                        r.Total > 0 ? $"Collect ${r.Total:N0}" : "Back to the floor", true))
                    game.CollectOffline();
                return; // modal: dock hidden until dismissed
            }

            // ---- Bottom dock ----
            float dockBtnH = 56 * _scale, subBtnH = 44 * _scale, gap = 8 * _scale;
            float dockH = dockBtnH + subBtnH + gap * 3;
            var dock = new Rect(left, bottom - dockH, width, dockH);
            Panel(new Rect(dock.x - pad / 2, dock.y - pad / 2, dock.width + pad, dock.height + pad), Navy);
            _blockRects.Add(dock);

            float bw = (width - gap * 2) / 3f;
            bool floorFull = s.Shelves.Count >= s.MaxShelvesNow;
            if (BigButton(new Rect(left, dock.y, bw, dockBtnH),
                    floorFull ? "Shelf\nFloor full" : $"Shelf\n${s.AddShelfCost:N0}",
                    !floorFull && s.Cash >= s.AddShelfCost))
                s.TryAddShelf();
            if (BigButton(new Rect(left + bw + gap, dock.y, bw, dockBtnH),
                    s.RestockCostAll > 0 ? $"Restock\n${s.RestockCostAll:N0}" : "Restock\nStocked",
                    s.RestockCostAll > 0 && s.Cash >= s.RestockCostAll))
                s.TryRestockAll();
            bool maxTier = s.Tier >= s.E.tiers.Count;
            if (BigButton(new Rect(left + (bw + gap) * 2, dock.y, bw, dockBtnH),
                    maxTier ? "Expand\nMax tier" : $"Expand\n${s.ExpandCost:N0}",
                    !maxTier && s.Cash >= s.ExpandCost))
                s.TryExpand();

            float sy = dock.y + dockBtnH + gap;
            if (BigButton(new Rect(left, sy, bw, subBtnH), "Upgrades", _sheet == Sheet.Upgrades))
                _sheet = _sheet == Sheet.Upgrades ? Sheet.None : Sheet.Upgrades;
            if (BigButton(new Rect(left + bw + gap, sy, bw, subBtnH), "Town", _sheet == Sheet.Town))
                _sheet = _sheet == Sheet.Town ? Sheet.None : Sheet.Town;
            if (s.CanFranchise)
            {
                if (BigButton(new Rect(left + (bw + gap) * 2, sy, bw, subBtnH), "Franchise", true))
                    game.OpenFranchise();
            }
            else if (BigButton(new Rect(left + (bw + gap) * 2, sy, bw, subBtnH), "Settings", _sheet == Sheet.Settings))
                _sheet = _sheet == Sheet.Settings ? Sheet.None : Sheet.Settings;

            if (_sheet != Sheet.None) DrawSheet(s, left, width, dock.y - gap);
        }

        void DrawSheet(StoreSimulation s, float left, float width, float dockTop)
        {
            float rowH = 52 * _scale, gap = 6 * _scale;
            int rows = _sheet == Sheet.Upgrades ? s.E.upgrades.Count
                     : _sheet == Sheet.Town ? s.E.rivals.Count : 7;
            float h = 56 * _scale + rows * (rowH + gap) + 12 * _scale;
            var rect = new Rect(left, dockTop - h, width, h);
            Panel(rect, Navy);
            Panel(new Rect(rect.x, rect.y, rect.width, 4 * _scale), Gold);
            _blockRects.Add(rect);

            string title = _sheet == Sheet.Upgrades ? "Upgrades" : _sheet == Sheet.Town ? "Town" : "Settings";
            GUI.Label(new Rect(rect.x + 14 * _scale, rect.y + 10 * _scale, width - 90 * _scale, 32 * _scale), title, _title);
            // Large close target for thumbs
            if (BigButton(new Rect(rect.x + width - 76 * _scale, rect.y + 6 * _scale, 64 * _scale, 44 * _scale), "Close", false))
            {
                _sheet = Sheet.None;
                _confirmReset = false;
                return;
            }

            float y = rect.y + 56 * _scale;
            float innerW = width - 28 * _scale, x = rect.x + 14 * _scale;

            if (_sheet == Sheet.Upgrades)
            {
                foreach (var u in s.E.upgrades)
                {
                    bool maxed = s.UpgradeMaxed(u.id);
                    int cost = maxed ? 0 : s.UpgradeCost(u.id);
                    string text = $"{u.name}  Lv {s.Upg[u.id]}/{u.max}\n{u.desc}" + (maxed ? "  —  Max" : $"  —  ${cost:N0}");
                    if (BigButton(new Rect(x, y, innerW, rowH), text, !maxed && s.Cash >= cost))
                        s.TryBuyUpgrade(u.id);
                    y += rowH + gap;
                }
            }
            else if (_sheet == Sheet.Town)
            {
                foreach (var r in s.E.rivals)
                {
                    bool owned = s.Owns(r), unlocked = s.RivalUnlocked(r);
                    string text;
                    if (!unlocked) text = $"{r.name}\nOpens at tier {r.unlockTier}";
                    else if (owned) text = $"{r.name} — yours\n+${s.RivalIncomePerMin(r):N0}/min  ·  Level {s.RivalLevel(r)}";
                    else text = $"{r.name}  ·  Acquire ${s.BuyoutCost(r):N0}\n{r.blurb}";
                    // Owned rivals get the gold treatment; buyout CTA is "Acquire".
                    if (BigButton(new Rect(x, y, innerW, rowH), text, owned || (unlocked && s.Cash >= s.BuyoutCost(r))))
                    {
                        if (unlocked && !owned) s.TryBuyout(r);
                    }
                    y += rowH + gap;
                }
            }
            else // Settings
            {
                ToggleRow(x, ref y, innerW, rowH, gap, "Sound", GameSettings.SoundOn, v => GameSettings.SoundOn = v);
                ToggleRow(x, ref y, innerW, rowH, gap, "Music", GameSettings.MusicOn, v => GameSettings.MusicOn = v);
                ToggleRow(x, ref y, innerW, rowH, gap, "Vibration", GameSettings.VibrationOn, v => GameSettings.VibrationOn = v);
                ToggleRow(x, ref y, innerW, rowH, gap, "Reduced Motion", GameSettings.ReducedMotion, v => GameSettings.ReducedMotion = v);

                // Stocker refill threshold: "Restock when below"
                if (BigButton(new Rect(x, y, innerW, rowH),
                        $"Restock when below {s.RefillThreshold * 100:0}%  (tap to change)", false))
                {
                    s.RefillThreshold = s.RefillThreshold >= 0.75f ? 0.25f : s.RefillThreshold + 0.25f;
                }
                y += rowH + gap;

                if (!_confirmReset)
                {
                    if (BigButton(new Rect(x, y, innerW, rowH), "Start over", false)) _confirmReset = true;
                }
                else
                {
                    GUI.Label(new Rect(x, y, innerW, rowH),
                        "Start over? Cash, shelves, upgrades and Town businesses are lost.", _label);
                    y += rowH + gap;
                    float hw = (innerW - gap) / 2f;
                    if (BigButton(new Rect(x, y, hw, rowH), "Cancel", false)) _confirmReset = false;
                    if (BigButton(new Rect(x + hw + gap, y, hw, rowH), "Start over", true))
                    {
                        _confirmReset = false;
                        _sheet = Sheet.None;
                        game.ResetGame();
                    }
                }
            }
        }

        void ToggleRow(float x, ref float y, float w, float rowH, float gap, string label, bool value, Action<bool> set)
        {
            if (BigButton(new Rect(x, y, w, rowH), $"{label}: {(value ? "On" : "Off")}", value))
                set(!value);
            y += rowH + gap;
        }
    }
}
