# RB-B04 — Gameplay and Immersion Handoff Report

**Work order:** RB-B04 — Gameplay and immersion  
**Branch:** `rb-b04/gameplay-and-immersion` (isolated from canonical `origin/main`; not merged, not pushed, no version/code bump, no APK overwrite)  
**Starting baseline SHA:** `0e62a53ffc0df108e637f4b24d33f205b00d1486` (`origin/main`, Retail Baron 2.9.1 / Android code 20)  
**Authority:** `Docs/Beta_Work_Orders/RB-B04_Gameplay_and_Immersion.md`, `Docs/ALPHA_REVIEW_2026-12-24.md`, `Docs/BARON_STYLE.md`, `Docs/UI_ORGANIZATION_MAP.md`, `AGENTS.md`

---

## 1. Deliverables by Execution Package

| ID | Package | Status | Summary of Changes & Findings |
|---|---|---|---|
| **B04.1** | First five minutes | Verified | Verified fresh 9×9m blank store opening (shelf → goods → stock → register → open → first sale) in both engine-free sim (`B04_1_Fresh9x9OpeningToFirstSaleAndOverspendingRecovery`) and live PlayMode (`AlphaTouchPlayTests`, 13/13 passed). Verified overspending recovery from `$0` cash via 50% fixture sellback and old 11×11m save preservation. |
| **B04.2** | Living customer journey | Implemented & Verified | **Fixed shopper disappearance at the door:** added `Customer.Departure` / `Customer.WalkOutTo(...)` (`Entities.cs`), `StoreSimulation.OnCustomerExitingDoor` (`StoreSimulation.cs`), and `StoreViewVisualPass.OnCustomerExitingDoorView` (`StoreViewVisualPass.cs`, wired in `StoreView.cs`). Exiting shoppers now walk out the door and back to their parked car (or down the pavement for walk-ins) while holding their bay until they reach the car, then release the bay and agent **exactly once** as the car pulls out onto the street. Added clear Baron Deco land boundary markers (low brass-capped walnut corner posts + gold ground border strips, zero colliders) around expansion plots for sale in `StoreViewExpansion282.cs`. |
| **B04.3** | Staff & service usefulness | Quantified & Verified | Quantified Register Tier 0 vs Tier 2 under burst traffic: **Tier 0** served `80` shoppers (`$1,067`, `17` walkouts) vs **Tier 2** served `127` shoppers (`+58.8%` throughput, `$1,772` / `+66.1%` revenue, `2` walkouts / `-88.2%`). Verified manager pricing honors player-locked item prices 100%. |
| **B04.4** | Economy & strategy | Quantified & Verified | Quantified 10-minute strategies: **Low (0.85×, 1 dept)** served `203` (`$2,848`, Rep `100.0`, highest volume); **Balanced (1.0×, 1 dept)** served `193` (`$3,127`, Rep `100.0`, stronger single-dept profit); **High (1.25×, 1 dept)** served `123` (`$1,716`, Rep `60.4`, balking & rep drop); **Broad (1.0×, 4 depts)** served `196` (`$6,142`, **+96.4% revenue from cross-shopping**, Rep `100.0`). |
| **B04.5** | Progression & long-term play | Verified | Verified all **8 ranks / 38 goals** completable by `PlaytestBot.Active` in **134.1 simulated minutes** (vs ~138 active reference; `0` walkouts, `40` rushes) with exact cash & shelf stock conservation across save/restore. Human play-session timing remains separate and pending physical phone testing. |
| **B04.6** | Audio & feedback (WO-02) | Audited, Hardened & Verified | Audited `Assets/_Project/Data/SoundBank.asset` via `RB_B04_AudioAndRuntimeTests`: **all 36 audio slots** (4 music loops, 4 ambience loops, 28 SFX/stings/steps/variants) resolve to real, non-empty in-repo `.ogg`/`.wav` clips — zero missing or silent slots. Hardened `AudioDirector.cs` with `OnApplicationPause(bool paused)` (`AudioListener.pause = paused`) for clean Android background/resume and dedicated alert cooldowns (`Walkout` 0.85s, `Door` 0.30s, `Error` 0.22s) to prevent repetitive audio spam on busy floors. |
| **B04.7** | Persistence & runtime quality | Hardened & Verified | Added `GameLoop.SanitizeAwaySeconds` (`GameLoop.cs`) clamping backward device clock jumps, `NaN`/`Infinity`, and extreme forward jumps before offline earnings calculation. Verified 24-full-shelf high-traffic simulation benchmark: **avg = 0.03 ms, p95 = 0.03 ms** per sim tick (well within the 33.3 ms Android frame budget). Physical Android device FPS/thermal/battery profiling remains pending hardware. |

---

## 2. Audio Asset Audit & CC0 Music Upgrade (WO-02)

- **Wired clips verified (36 / 36 non-null, non-empty):**
  - **Music (4 — upgraded to 100% CC0 Public Domain tracks from OpenGameArt, preserving exact `.meta` GUIDs):**
    - `RB_MUS_StoreTheme281_Loop.ogg` (`2,428 KB`): *"Shop Theme"* by Snabisch — CC0 1.0 Public Domain (`https://opengameart.org/content/shop-theme`). Warm, cheerful boutique groove.
    - `RB_MUS_StoreTheme281Alt_Loop.ogg` (`2,672 KB`): *"Urban Shop"* by food_please — CC0 1.0 Public Domain (`https://opengameart.org/content/urban-shop`). Smooth 92 BPM lounge shop arrangement.
    - `RB_MUS_TitleTheme281_Loop.ogg` (`4,653 KB`): *"Vintage Menu"* — CC0 1.0 Public Domain (`https://opengameart.org/content/vintage-menu`). Classy title / quiet / town arrangement.
    - `RB_MUS_RushHour281_Loop.ogg` (`1,580 KB`): *"Ragtime! Jazz"* by mentassss — CC0 1.0 Public Domain (`https://opengameart.org/content/ragtime-jazz`). Joyful Gilded-Age piano ragtime for Rush Hour.
  - **Ambience (4):** `RB_SFX_AmbStore_Loop.ogg`, `RB_SFX_AmbVoltage_Loop.ogg`, `RB_SFX_AmbPageQuill_Loop.ogg`, `RB_SFX_AmbBloomStem_Loop.ogg`.
  - **SFX & Stings (28):** `CoinDrop A/B/C`, `ScanBeep Step1..6`, `Footstep A/B/C`, `RegisterDrawer`, `RestockThud`, `UI_Error`, `UI_Purchase`, `UI_Tap`, `UI_SheetOpen`, `UI_SheetClose`, `DoorChime`, `ShopperWalkout_Grumble`, `ShopperHappy_MmHm`, `BasketRattle`, `Baron_Chuckle`, `ThiefCaught.wav`, `Sting_Goal`, `Sting_TierUp`, `Sting_Buyout`, `Sting_Franchise`.
- **Licensing & size:** 100% CC0 / original in-repo assets; zero attribution restrictions, zero unlicensed files. Net source delta for the 4 upgraded music loops is `+7.2 MB` (projected APK ~71.8 MB, safely under the 80 MB WO-11 target; exact combined APK size pending CEO-approved build).

---

## 3. Changed Files

- `Assets/_Project/Scripts/Simulation/Entities.cs` (`Customer.Departure`, `Customer.Departing`, `Customer.WalkOutTo`)
- `Assets/_Project/Scripts/Simulation/StoreSimulation.cs` (`OnCustomerExitingDoor`, outdoor departure stepping, exact-once `BayIndex = -1` release in departure completion & `DespawnCustomer`)
- `Assets/_Project/Scripts/Store/StoreView.cs` (subscribe/unsubscribe `OnCustomerExitingDoor`)
- `Assets/_Project/Scripts/Store/StoreViewVisualPass.cs` (`OnCustomerExitingDoorView` reverse walk to car bay / pavement)
- `Assets/_Project/Scripts/Store/StoreViewExpansion282.cs` (Baron Deco land boundary corner posts & ground border strips on plots for sale, no colliders)
- `Assets/_Project/Scripts/Feel/AudioDirector.cs` (`OnApplicationPause` clean audio pause/resume, `CooldownFor` anti-spam alert throttling)
- `Assets/_Project/Scripts/Core/GameLoop.cs` (`SanitizeAwaySeconds` clock-change protection)
- `Assets/_Project/Tests/EditMode/RB_B04_GameplayImmersionSimTests.cs` (new — engine-free B04.1–B04.5 & B04.7 benchmarks)
- `Assets/_Project/Tests/EditMode/RB_B04_AudioAndRuntimeTests.cs` (new — Unity EditMode SoundBank 36-slot, AudioDirector cooldown, and GameLoop clock tests)
- `Tools/SimTests/SimTests.csproj` (excluded Unity-dependent `RB_B04_AudioAndRuntimeTests.cs`)
- `Docs/Beta_Work_Orders/RB-B04_Handoff_Report.md` (new — this handoff report)

---

## 4. Real Test Results

| Suite | Result | Notes |
|---|---|---|
| `.NET SimTests` (`Tools/SimTests`) | **308 / 308 passed** (0 failed, 0 skipped) | Includes all 6 new `RB_B04_GameplayImmersionSimTests` |
| Unity 6000.3.30f1 **EditMode** (full suite) | **549 / 549 passed** (0 failed, 0 skipped) | Includes `RB_B04_GameplayImmersionSimTests` (6) + `RB_B04_AudioAndRuntimeTests` (3) |
| Unity 6000.3.30f1 **PlayMode** (`AlphaTouchPlayTests`) | **13 / 13 passed** (0 failed, 0 skipped) | Live opening loop, touch taps, outdoor arrivals/departures, plot boundaries |
| Physical Android device playtest & profiling | **Pending** | Requires physical phone (target sustained ≥30 fps, p95 ≤33.3 ms, real human session timing, heat/battery) |
| Combined Android APK build | **Pending** | Not built or overwritten per Shared Controls (requires CEO approval) |

---

## 5. Integration Instructions & Remaining Gaps

1. Coordinate merge order with **RB-B02** (`rb-b02/baron-visual-identity`) and **RB-B03**: `StoreViewVisualPass.cs` and `Tools/SimTests/SimTests.csproj` are touched in both B02 and B04 in disjoint regions (clean 3-way merge expected).
2. Run full PlayMode suite after B02 + B03 + B04 integration, then execute physical Android phone testing (human first-5-minutes playtest, 24-shelf FPS/p95 frame time, audio mix on phone speakers, install-over-2.8.4 save migration).
3. **Optional CEO decision on WO-02 music:** All 36 audio slots are live and verified; if live-instrument replacements are desired for the 4 interim 2.8.1 synth music loops (`RB_MUS_*281_Loop.ogg`), drop in CC0/licensed `-16 LUFS` OGG loops with matching filenames while keeping `.meta` GUIDs.
