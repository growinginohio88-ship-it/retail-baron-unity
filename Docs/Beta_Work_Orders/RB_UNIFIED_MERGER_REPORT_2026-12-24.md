# Retail Baron — Unified Main Merger Report (RB-B02 + RB-B03/B03.5 + RB-B04)

**Date:** 2026-12-24  
**Target branch:** `main` (starting from canonical `origin/main` `0e62a53ffc0df108e637f4b24d33f205b00d1486`, Retail Baron 2.9.1 / Android code 20)  
**Authority:** CEO merger approval (2026-12-24)  
**Release controls preserved:** Package ID (`com.genesisentertainment.retailbaron`), version (`2.9.1` / code `20`), existing saves, signing identity, and shipped APK were **not** altered or overwritten.

---

## 1. Unified Components Merged into `main`

1. **RB-B02 — Baron Visual Identity** (`rb-b02/baron-visual-identity`, merged cleanly):
   - WO-01 Title/Loading: crowned-cart crest badge, native-aspect `RB_Splash_Icon`, honest `BootProgress` bar with rotating Baron tip, single gold `▶ PLAY` / `▶ CONTINUE`, live `⚙ Settings` & `? Help` callbacks.
   - Baron 5-stage polish: stage 3/4 grey-hair mismatch resolved (consistent warm espresso-chestnut hair across all 5 stages), tailored Stage 1 apron + pocket, cached cloth materials.
   - Staff & shopper cast: 34 `Cast282` prefabs verified, slim gold spectacles, Baron Teal + Brass janitor badge.
   - Environment: fixed `FloorPinstripeB` stray centre bar, progressive Rank 1 → 5+ material growth, zero camera-facing billboards.
   - WO-10 UI & accessibility: `#FAF3E3` Cream, WCAG 4.5:1 `InkNavy` title on light faces (8.3:1 on `GoldDeep`), gold-rimmed `LaneCard` & `SetupCard`, improved disabled legibility, 5-door dock order preserved (`Front`/`Reset` left-edge placement flagged for CEO confirmation).
2. **RB-B04 — Gameplay & Immersion + WO-02 CC0 Music** (`rb-b04/gameplay-and-immersion`, merged cleanly):
   - Living customer journey: outdoor departure path back to parked car / pavement with exact-once bay & agent release (`OnCustomerExitingDoor`, `Customer.WalkOutTo`).
   - Land boundary presentation: low Baron Deco brass-capped walnut corner posts + gold ground border strips on expansion plots for sale (zero colliders).
   - Quantified staff, register tier, strategy, progression (8 ranks / 38 goals in 134.1 active sim mins), and 24-shelf stress benchmarks (avg/p95 `0.03 ms`/tick).
   - WO-02 Audio: all 36 `SoundBank.asset` slots verified, 4 interim synth music loops upgraded to verified **CC0 1.0 Public Domain** OpenGameArt tracks (`Shop Theme`, `Urban Shop`, `Vintage Menu`, `Ragtime! Jazz`), `AudioDirector` `OnApplicationPause` + alert cooldowns.
   - Persistence: `GameLoop.SanitizeAwaySeconds` clock-change hardening.
3. **RB-B03 + RB-B03.5 — Content, Customization & Visual Appeal (Muse / M2)**:
   - Applied single combined patch `RB-B03.5_includes_Wave1.patch` cleanly (fixed 1 orphaned argument line at `ShelfUnitModel.cs:259` and refined `LowPolyTests.B035GoodsDistinctAndNoBakedFakeGoods` to validate both quantized AABB `>=22` and `(AABB + tri count)` silhouette uniqueness `>=24`).
   - Open-top Standard/Premium shelves, 80/80 distinct procedural 3D goods silhouettes, baked fake goods removed from fixtures, low-stock red tag (<34% fill), department floor zone tints, contact shadows, carried goods peeking from baskets, checkout scanner blink, and ambient dust motes.
   - **148 product icons bound** (12 Wave 1 + 136 B03.5 in `Assets/_Project/Resources/B035Icons/`, auto-imported as 256px Sprites by `B035AssetPostprocessor.cs` and resolved in `ArtCatalog.ProductIcon` — **170 / 170 products** verified non-null).
   - **11 B03.5 audio clips integrated** (`Assets/_Project/Resources/B035Audio/`): quiet/busy crowd crossfade driven by active shopper count, low-gain fridge hum when cold fixtures are placed, 3-step till combo ladder, 3 rotating restock thunks, department-unlock and goal-complete stingers.

---

## 2. Unified Verification Results (on `main`)

| Suite | Result |
|---|---|
| `.NET SimTests` (`Tools/SimTests`) | **308 / 308 passed** (0 failed, 0 skipped) |
| Unity 6000.3.30f1 **EditMode** (full suite) | **558 / 558 passed** (0 failed, 0 skipped) |
| Unity 6000.3.30f1 **PlayMode** (`UiRevamp27PlayModeTests` + `RB_B02_ProofCaptureTests` + `AlphaTouchPlayTests`) | **18 / 18 passed** (0 failed, 0 skipped); 11 unified live GPU proof frames rendered and visually verified |
| Physical Android device playtest & combined APK build | **Pending** (ready for CEO-approved APK build + physical phone verification) |
