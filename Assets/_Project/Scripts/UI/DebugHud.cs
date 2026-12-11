using System;
using RetailBaron.Core;
using RetailBaron.Simulation;
using RetailBaron.Store;
using UnityEngine;

namespace RetailBaron.UI
{
    /// <summary>
    /// Temporary on-screen HUD (IMGUI) so the greybox slice is playable on a phone today.
    /// The real UI Toolkit HUD replaces this in Phase 1; it reads the same simulation.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public GameLoop game;
        Rect _panel;
        bool _showUpgrades, _showTown;
        string _toast = "";
        float _toastT;
        GUIStyle _label, _big, _button;
        float _scale = 1;
        StoreSimulation _hooked;

        void Awake() { if (game == null) game = FindFirstObjectByType<GameLoop>(); }

        void OnEnable() { StoreView.DebugHudBlocks = p => _panel.Contains(new Vector2(p.x, Screen.height - p.y)); }

        void Hook(StoreSimulation s)
        {
            if (_hooked == s) return;
            _hooked = s;
            s.OnGoalComplete += (n, g) => Toast($"Goal complete: {g.text}  +${g.reward:N0}");
            s.OnRushStart += () => Toast($"RUSH HOUR! {s.E.rush.trafficMult}x shoppers for {s.E.rush.duration:0}s");
            s.OnTierUp += t => Toast($"Tier {t}: {s.TierDef.name}!");
            s.OnWalkout += c => Toast($"A shopper walked out  -{s.E.repLossWalkout}% rep");
            s.OnBuyout += r => Toast($"{r.name} is yours: +${s.RivalIncomePerMin(r):N0}/min");
        }

        void Toast(string msg) { _toast = msg; _toastT = 4f; }

        void Update() { if (_toastT > 0) _toastT -= Time.deltaTime; }

        void Styles()
        {
            _scale = Mathf.Max(1f, Screen.dpi > 0 ? Screen.dpi / 160f : Screen.height / 900f);
            int fs = Mathf.RoundToInt(15 * _scale);
            _label = new GUIStyle(GUI.skin.label) { fontSize = fs, wordWrap = true };
            _big = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(20 * _scale), fontStyle = FontStyle.Bold };
            _button = new GUIStyle(GUI.skin.button) { fontSize = fs, wordWrap = true };
        }

        void OnGUI()
        {
            if (game == null || game.Sim == null) return;
            var s = game.Sim;
            Hook(s);
            Styles();
            float w = Mathf.Min(Screen.width - 16, 420 * _scale);
            float rowH = 44 * _scale;

            // Top strip
            GUILayout.BeginArea(new Rect(8, 8, Screen.width - 16, 120 * _scale));
            GUILayout.Label($"${Math.Floor(s.Cash):N0}    Rep {s.Rep:0}%    {s.TierDef.name}" + (s.Combo > 1 ? $"    x{s.Combo:0.00}" : "") + (s.Rushing ? "    RUSH!" : ""), _big);
            GUILayout.Label(s.AllGoalsDone ? "Every goal done. Open a franchise to start again richer." : $"Goal {s.GoalIdx + 1}/{s.E.goals.Count}: {s.CurrentGoal.text}  (${s.CurrentGoal.reward:N0})", _label);
            if (_toastT > 0) GUILayout.Label(_toast, _label);
            GUILayout.EndArea();

            // Offline welcome card
            if (game.PendingOffline != null)
            {
                var r = game.PendingOffline;
                var rect = new Rect((Screen.width - w) / 2, Screen.height * 0.3f, w, 180 * _scale);
                GUILayout.BeginArea(rect, GUI.skin.box);
                GUILayout.Label("Welcome back, Baron!", _big);
                GUILayout.Label(r.NoCashier ? "Hire a Cashier and your store earns while you're away."
                    : $"Your store earned ${r.StoreProfit:N0} and your Town businesses ${r.RivalProfit:N0} in {r.Seconds / 60:0} min." + (r.ShelvesRanDry ? " Shelves ran dry: a Stocker keeps selling while you're away." : ""), _label);
                if (GUILayout.Button($"Collect ${r.Total:N0}", _button, GUILayout.Height(rowH))) game.CollectOffline();
                GUILayout.EndArea();
                _panel = rect;
                return;
            }

            // Bottom dock
            float dockH = rowH * (_showUpgrades ? 7.5f : _showTown ? 5.5f : 2.4f);
            _panel = new Rect(8, Screen.height - dockH - 8, Screen.width - 16, dockH);
            GUILayout.BeginArea(_panel, GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(s.Shelves.Count >= s.MaxShelvesNow ? "Floor full" : $"Shelf ${s.AddShelfCost:N0}", _button, GUILayout.Height(rowH))) s.TryAddShelf();
            if (GUILayout.Button(s.RestockCostAll > 0 ? $"Restock ${s.RestockCostAll:N0}" : "Stocked", _button, GUILayout.Height(rowH))) s.TryRestockAll();
            if (GUILayout.Button(s.Tier >= s.E.tiers.Count ? "Max tier" : $"Expand ${s.ExpandCost:N0}", _button, GUILayout.Height(rowH))) s.TryExpand();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_showUpgrades ? "Close" : "Upgrades", _button, GUILayout.Height(rowH))) { _showUpgrades = !_showUpgrades; _showTown = false; }
            if (GUILayout.Button(_showTown ? "Close" : "Town", _button, GUILayout.Height(rowH))) { _showTown = !_showTown; _showUpgrades = false; }
            if (s.CanFranchise && GUILayout.Button("Open franchise", _button, GUILayout.Height(rowH))) game.OpenFranchise();
            GUILayout.EndHorizontal();

            if (_showUpgrades)
                foreach (var u in s.E.upgrades)
                {
                    bool maxed = s.UpgradeMaxed(u.id);
                    string label = $"{u.name}  Lv {s.Upg[u.id]}/{u.max}  " + (maxed ? "MAX" : $"${s.UpgradeCost(u.id):N0}");
                    if (GUILayout.Button(label, _button, GUILayout.Height(rowH))) s.TryBuyUpgrade(u.id);
                }

            if (_showTown)
                foreach (var r in s.E.rivals)
                {
                    string label = !s.RivalUnlocked(r) ? $"{r.name}: opens at tier {r.unlockTier}"
                        : s.Owns(r) ? $"{r.name}: yours, +${s.RivalIncomePerMin(r):N0}/min"
                        : $"Buy {r.name} (Lv {s.RivalLevel(r)}) ${s.BuyoutCost(r):N0}";
                    if (GUILayout.Button(label, _button, GUILayout.Height(rowH))) s.TryBuyout(r);
                }
            GUILayout.EndArea();
        }
    }
}
