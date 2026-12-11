# Unity first-open checklist (final bundle, 2026-12-10)

Already verified headless in Unity 6000.3.30f1 before packaging:
- Auto-fill (patched menu): "29 pieces found, 20 whole shoppers", no missing art, 0 import failures
- Economy.asset regenerated from elevated EconomyDefaults (startingCash 75)
- Store scene built at Assets/_Project/Scenes/Store.unity (GameHud + JuiceDirector + AudioDirector wired)
- EditMode tests: 16/16 passed (incl. pacing bot)
- glTFast pinned 6.21.0 (6.10.3 fails multi-primitive skinned characters)

On first Editor open:
1. Confirm no missing script/reference warnings; catalog shoppers = 20 outlined variants.
2. Assign the URP pipeline asset: Assets/_Project/Settings/RetailBaron_URP.asset (created, deliberately not assigned) in Project Settings > Graphics, then check materials.
3. Press Play on Store scene: check HUD layout portrait, vertex-colour materials render coloured (toon/vertex-colour material check), audio levels, haptics.
4. Phone pass + Tier 5 performance checklist in Docs/AAA_Polish_Package/Checklists/ (device FPS still decides full-detail shipping).
5. Known follow-ups: rival stores/UI kit/audio banks hookup; Baloo 2 font wiring for HUD. (74 duplicate starter GLBs removed 2026-12-10; Auto-fill re-verified 29/20, tests 16/16.)
