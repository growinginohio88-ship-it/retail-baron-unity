# RB-B03 — Content and customization

**Status:** Ready for CEO delegation — UNASSIGNED; implementation not started by this order.
**Starting baseline:** Retail Baron 2.9.1 / Android code 20, canonical repository `main`, gameplay merge `66c289b18cc7a420ff8f9cb5ba866c69a32f4f32`; governance head at issue `309d5fe8149235b8ae7c13bc763352d86e7246fd`. Fetch current main before starting and record exact SHA. Never use the retired HQ 2.8.4 snapshot.
**Authority:** CEO-directed master review, 2026-12-24; [alpha evidence](../ALPHA_REVIEW_2026-12-24.md), [Baron style](../BARON_STYLE.md), [UI organization](../UI_ORGANIZATION_MAP.md), [sandbox targets](../BENCHMARK_DESIGN_PASS.md), [contributor rules](../../AGENTS.md).

## Shared controls
- Create one isolated branch named for this order; check for overlapping work before edits. Do not merge, bump app version/code, sign a release, publish, spend, or replace the current APK without CEO approval. Do not make a new independent master.
- Preserve existing store layout/navigation, package ID, player saves and functional systems. No UI relocation or new top-level destinations; escalate conflicts with CEO. Use newest approved Baron Deco visual rules over older dark-maroon styling. Preserve unique original assets and Unity .meta pairs; map replacements and keep editable masters out of runtime Assets.
- Phone-first portrait; offline core game; plain language a 9–10-year-old can understand. No fake controls, stock, features or proof. Every new item has a meaningful function or explicitly approved purpose.
- Target <=80 MB APK (WO-11), hard project target <100 MB; verify combined build later, not merely source size. Preserve 2.9.1's reported 64.6 MB footprint where practical. No visual degradation merely to meet size.
- Handoff: starting/head SHA, changed files, mapping/manifest and rights, real test results (including failures/skips), before/after proof at matching gameplay state, unresolved items and exact integration instructions. Mark unavailable Unity/device checks as pending. Use canonical Drive for large review assets; link privately rather than publishing private paths in public source.

**Priority:** P0/P1 — visible variety and meaningful player choice. Covers WO-06, remaining customization and collection targets. Owns physical fixture/product assets, catalog bindings and approved customization gaps, not brand/UI layout or general economy rebalance.

## Objective
Turn the existing 16-department, 160+ logical catalog into an exciting physical collection. Let players make stores feel different, with visible unlocks and functional equipment, without introducing filler or bloating the APK.

## Execution packages
| ID | Task | Required deliverable |
|---|---|---|
| B03.1 | Inventory and coverage audit | Enumerate every current product ID, department, unlock rank, fixture compatibility, active render/thumbnail and fallback. Audit existing fixture IDs, styles, decorations, stock sockets and actual behavior. Separate usable art from generic/repeated geometry. Produce gap matrix before adding new items. |
| B03.2 | 30 new distinct fixture models (WO-06) | Deliver the planned 30 new fixtures/fixture variants with coherent art, empty stock sockets, matching icons, stable IDs, dimensions and placement footprints. Each variant must have an understandable function or approved meaningful capacity/service/style effect. Avoid duplicate meshes counted as new models. Confirm exact roster with CEO if it changes mechanics. |
| B03.3 | 80 distinct goods models (WO-06) | Deliver the planned 80 distinct physical merchandise models, prioritized by early exposure and weakest generic fallbacks; recognizable at normal zoom. Match inventory pictures and actual stock count. Separate packaging, category silhouettes, pricing and stock bindings. Audit all 160+ logical products; report remaining reuse honestly. |
| B03.4 | Cold displays and placement | Improve fridge/freezer/dairy/bakery merchandise visibility without clipping through glass. Validate all fixture types, rotations, shelf stock sockets, picking/restocking and capacity. Preserve customer/staff pathing. |
| B03.5 | Customization and collections | Verify 6 sign styles, 8 colors, 3 sizes, wall/floor/roof/trim colors, 6 uniform colors, per-product prices/promotions, existing decoration sets and branch identities. Compare documented targets (3+ fixture styles, 60+ functional decor pieces, facilities such as baskets/carts/self-checkout) against actual controls, assets, saves and effects. Implement only already-approved missing items; otherwise put exact missing scope and proposed effects to CEO. No cosmetic filler. |
| B03.6 | Unlocks and inventory integration | Connect models, icons and approved new variants to existing Build/Stock/Shop screens and rank/dept unlocks. Show why an item is locked; no fake entries. Keep original product/department indices, saves, migration and compatible old fixtures. |
| B03.7 | Size and art quality | Optimized textures/atlases and reusable materials, controlled LOD, no duplicate source art shipped. Coordinate B02 visual review and B04 full-store stress scenarios. |

## Acceptance gates
- [ ] Inventory matrix accounts for every live product and fixture and identifies reused/generic assets.
- [ ] 30 distinct new fixture models and 80 distinct new goods models delivered and bound in live gameplay; any approved reduced scope recorded explicitly. Do not count color swaps alone toward distinct model targets.
- [ ] 16 departments and 160+ products remain selectable at valid ranks; no index changes or missing unlock paths.
- [ ] Stock appearance changes as products are assigned, sold and replenished; cold items are identifiable at normal zoom; every new fixture is reachable and placeable.
- [ ] Every tested customization visibly changes its intended target, has a real effect where promised, and persists across save/reload and branch switching where supported.
- [ ] Demonstrate at least grocery, electronics and luxury or other supported specialty store builds, plus a full-line store; test old-save compatibility and near-full layouts.
- [ ] Art manifest, exact asset bindings, tested counts, screenshots and remaining gaps included. Report APK impact only when measured.

## Dependencies
B02 must provide material/shape/scale contract before final mass export; B03 supplies stock/collider/fixture contracts to B04. Reserve catalog IDs centrally and do not concurrently edit economy definitions without coordination. No new second-floor engine or unapproved monetization scope.
