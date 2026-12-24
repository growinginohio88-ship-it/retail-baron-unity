# RB-B02 — Baron visual identity

**Status:** Ready for CEO delegation — UNASSIGNED; implementation not started by this order.
**Starting baseline:** Retail Baron 2.9.1 / Android code 20, canonical repository `main`, gameplay merge `66c289b18cc7a420ff8f9cb5ba866c69a32f4f32`; governance head at issue `309d5fe8149235b8ae7c13bc763352d86e7246fd`. Fetch current main before starting and record exact SHA. Never use the retired HQ 2.8.4 snapshot.
**Authority:** CEO-directed master review, 2026-12-24; [alpha evidence](../ALPHA_REVIEW_2026-12-24.md), [Baron style](../BARON_STYLE.md), [UI organization](../UI_ORGANIZATION_MAP.md), [sandbox targets](../BENCHMARK_DESIGN_PASS.md), [contributor rules](../../AGENTS.md).

## Shared controls
- Create one isolated branch named for this order; check for overlapping work before edits. Do not merge, bump app version/code, sign a release, publish, spend, or replace the current APK without CEO approval. Do not make a new independent master.
- Preserve existing store layout/navigation, package ID, player saves and functional systems. No UI relocation or new top-level destinations; escalate conflicts with CEO. Use newest approved Baron Deco visual rules over older dark-maroon styling. Preserve unique original assets and Unity .meta pairs; map replacements and keep editable masters out of runtime Assets.
- Phone-first portrait; offline core game; plain language a 9–10-year-old can understand. No fake controls, stock, features or proof. Every new item has a meaningful function or explicitly approved purpose.
- Target <=80 MB APK (WO-11), hard project target <100 MB; verify combined build later, not merely source size. Preserve 2.9.1's reported 64.6 MB footprint where practical. No visual degradation merely to meet size.
- Handoff: starting/head SHA, changed files, mapping/manifest and rights, real test results (including failures/skips), before/after proof at matching gameplay state, unresolved items and exact integration instructions. Mark unavailable Unity/device checks as pending. Use canonical Drive for large review assets; link privately rather than publishing private paths in public source.

**Priority:** P0 — first impressions and visual acceptance. Covers WO-01, WO-10, visual parts of WO-03/WO-13; supports B03/B04. Owns character, branding, interface and architecture visual contracts; B03 owns merchandise/fixture production, B04 owns audio and gameplay.

## Objective
Make every screen unmistakably Baron: smooth, warm, cheerful, readable and handcrafted; a modest starter shop that visibly becomes an impressive retail empire. Do not change game mechanics or redraw the UI layout.

## Execution packages
| ID | Task | Required deliverable |
|---|---|---|
| B02.1 | Style lock and live baseline | Audit current title/loading, starter store, late-rank store, HUD, Baron and cast. Capture identical camera states. Publish palette/material/shape/lighting rules and fixture/product dimensions/pivot handoff to B03. Use candy red, gold/brass, cream, walnut; teal for action/money; burgundy trim only. |
| B02.2 | Title, splash, loading | Complete WO-01. Original crowned-cart branding, correct logo aspect, friendly Baron, warm recognizable shop. Real progress bar, readable Start/Settings/Help and no artwork masquerading as controls. Preserve existing organization and real callbacks. |
| B02.3 | Baron hero and rank stages | Finish face, hair, hands and moustache polish across five stages. Preserve recognizable icon silhouette, top hat, clothing progression and existing wardrobe. Verify front/side/back, carry/scan/walk/wave, material seams and thumbnail clarity. Resolve stage 3/4 grey-hair mismatch. |
| B02.4 | Staff and shopper cast | Audit every shipped character against latest friendly proportions and rig requirements. Replace scary/uncanny or inconsistent assets; distinguish staff roles, ages and customers. Preserve rig and animation bindings; verify eye/blink/breathing where supported and no goggle eyes, toothy grins or jagged silhouettes. Real rigged assets preferred; procedural fallback only. |
| B02.5 | Environment polish | Warm lighting, readable floors/walls, shopfront, warehouse, Town and rank-specific material growth. Starter is modest, high ranks visibly richer. Fixed in-world signs; no camera-facing billboards. Preserve geometry/colliders and all existing placements. Coordinate fixtures with B03. |
| B02.6 | UI texture and accessibility | Complete WO-10. Unify panels, illustrated buttons, gold rims, readable pricing/stock/mood cards, contrast and selected/disabled states. Keep Build/Stock/Staff/Shop/More order, reserved HUD lanes and existing page hierarchy. Flag Front/Reset relocation in 2.9.1 for CEO review; do not silently move it again. |
| B02.7 | Visual integration QA | Audit live asset bindings and fallback art, shader coverage and missing materials. Remove only verified unused runtime duplicates with rollback mapping; never delete source masters. |

## Acceptance gates
- [ ] Title and loading communicate the actual game; live Start/Help/Settings and progress function.
- [ ] Five Baron stages and every active cast family shown at normal phone zoom plus close/front/side/back views; no uncanny face or animation seam accepted without review.
- [ ] Starter, middle and final rank capture comparisons demonstrate coherent Baron identity and visually meaningful progression.
- [ ] Five dock controls remain in approved order; all panels within safe area at representative narrow/tall screens; no clipping, overlap or invisible interactions. Ordinary text contrast target 4.5:1; preserve documented touch target rules where applicable.
- [ ] No camera-facing sign behavior reintroduced, no broken assets, no missing shaders or new gameplay regressions.
- [ ] Asset rights/manifest and real visual evidence supplied; device acceptance pending until observed.

## Dependencies
Send style/scale contract first to B03, then coordinate common material IDs and fixture stock sockets. Coordinate character animation call sites and any new feedback with B04; B04 owns timing/logic and audio. Do not modify shared catalog data or gameplay files without integration coordination.
