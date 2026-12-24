# RB-B04 — Gameplay and immersion

**Status:** Ready for CEO delegation — UNASSIGNED; implementation not started by this order.
**Starting baseline:** Retail Baron 2.9.1 / Android code 20, canonical repository `main`, gameplay merge `66c289b18cc7a420ff8f9cb5ba866c69a32f4f32`; governance head at issue `309d5fe8149235b8ae7c13bc763352d86e7246fd`. Fetch current main before starting and record exact SHA. Never use the retired HQ 2.8.4 snapshot.
**Authority:** CEO-directed master review, 2026-12-24; [alpha evidence](../ALPHA_REVIEW_2026-12-24.md), [Baron style](../BARON_STYLE.md), [UI organization](../UI_ORGANIZATION_MAP.md), [sandbox targets](../BENCHMARK_DESIGN_PASS.md), [contributor rules](../../AGENTS.md).

## Shared controls
- Create one isolated branch named for this order; check for overlapping work before edits. Do not merge, bump app version/code, sign a release, publish, spend, or replace the current APK without CEO approval. Do not make a new independent master.
- Preserve existing store layout/navigation, package ID, player saves and functional systems. No UI relocation or new top-level destinations; escalate conflicts with CEO. Use newest approved Baron Deco visual rules over older dark-maroon styling. Preserve unique original assets and Unity .meta pairs; map replacements and keep editable masters out of runtime Assets.
- Phone-first portrait; offline core game; plain language a 9–10-year-old can understand. No fake controls, stock, features or proof. Every new item has a meaningful function or explicitly approved purpose.
- Target <=80 MB APK (WO-11), hard project target <100 MB; verify combined build later, not merely source size. Preserve 2.9.1's reported 64.6 MB footprint where practical. No visual degradation merely to meet size.
- Handoff: starting/head SHA, changed files, mapping/manifest and rights, real test results (including failures/skips), before/after proof at matching gameplay state, unresolved items and exact integration instructions. Mark unavailable Unity/device checks as pending. Use canonical Drive for large review assets; link privately rather than publishing private paths in public source.

**Priority:** P0/P1 — make existing mechanics satisfying and prove a coherent game. Covers WO-02 audio, gameplay acceptance of WO-03/04/05/07/08/09/13, immersion and progression. B02 owns art/rig appearance; B03 owns fixture/goods content.

## Objective
Ensure a child can open a store and sell the first item without confusion, while experienced players can choose different profitable strategies, expand a company and enjoy a believable living shop.

## Execution packages
| ID | Task | Required deliverable |
|---|---|---|
| B04.1 | First five minutes | Test fresh game from empty 9×9m shop: buy/place shelf, assign goods, buy stock, warehouse pickup, restock, place register, open, greet and serve first customer. Check every instruction/affordability hint, blocked placement, camera gesture, wrong shelf and overspending recovery. Keep tap-to-move intuitive. Verify old 11×11m saves. |
| B04.2 | Living customer journey | Complete arrival-to-departure loop: walking/car arrivals, parking, entry, shopping, queue, payment or walkout, exit and return to car/pavement. Fix disappearance at door; release parking/agent resources exactly once. Keep visible stock and realistic baskets. Verify no stuck agents or duplicated cash/goods. Add clear land boundary presentation in coordination with B02; no collision/layout changes without validation. |
| B04.3 | Staff and service usefulness | Test cashiers, restockers, cleaners/janitors, guards, managers and other existing roles through real sessions. Compare wages, workload, throughput and net profit. Validate duty/dismissal, manager price locks and automation, three register tiers and multi-till staffing. Balanced manager test currently only guards against >3% loss; quantify value rather than guarantee every hire earns more. |
| B04.4 | Economy and strategy | Compare low-price/high-volume, premium, specialist and broad-range stores; test suppliers, promotions, demand, mood, reputation, theft, cleanliness and queue bottlenecks. Record profit, costs, stockouts, wait times, customer retention and recovery from poor choices. Fix exploitable/dead-end mechanics; CEO approval for major rebalance or new currencies. |
| B04.5 | Progression and long-term play | Run all 8 ranks / 38 goals and company growth, acquisitions, branch visits/operations, daily objectives and franchise behavior. Verify milestones pay once, branch and warehouse accounts reconcile, no unreachable unlocks, and distinct strategies remain viable. Compare actual pacing to bot targets (~138 active/~191 casual minutes reference; not human times). Propose richer post-rank-8 rewards if needed, without silently adding unapproved systems or second floors. |
| B04.6 | Audio and feedback (WO-02) | Audit current SoundBank, licensed tracks and synth fallbacks. Deliver cohesive title/store/Town ambience, checkout, order/restock, cash, upgrade, goal, walkout, warning, button and movement cues as appropriate. Bind real clips, verify volume sliders/mute, no overlapping loops or repetitive alerts, pause/resume and haptics. Coordinate visuals with B02. |
| B04.7 | Persistence and runtime quality | Verify force-close, save/reload, corrupted-save recovery, app background/resume, offline earnings/expenses, clock-change handling, old-save migration, multiple stores and transaction idempotence. Profile starter, 24 full shelves, busy checkout and branch switching; document FPS/frame time, memory, battery/heat and loading. |

## Acceptance gates
- [ ] First sale achievable without outside explanation; no softlock on a reasonable opening path, and understandable recovery when money is short.
- [ ] Customer departure paths complete, parking slots released, no stuck routing, no phantom sales or goods. Check arrivals/walkouts, high traffic and near-full layouts.
- [ ] Pricing, staff, suppliers, security and upgrades have visible, measured effects; compare scenarios and explain tradeoffs without forced single best strategy.
- [ ] All 8 ranks and 38 goals completable in repeatable simulation runs; branch/auction/franchise/reward and save/restore tests cover money/stock conservation.
- [ ] Record actual human play sessions separately from simulation pacing. No claim that the game is fun or child-friendly from automated tests alone.
- [ ] Sound package complete and correctly routed; no unlicensed files, no silent placeholders presented as final audio.
- [ ] Full engine-free tests and Unity EditMode/PlayMode run on assigned source; correct any stale test expectations with rationale. Device evidence requires a physical phone. Proposed performance threshold: sustained 30 fps on representative lower-end Android (p95 frame time <=33.3ms), 60 fps where supported; report device, conditions and measured results.
- [ ] No save loss, no confirmed blocker or critical regression; documented remaining gaps for CEO decision.

## Dependencies
May begin simulation/logic/audio audit immediately. Use B02 rig and visual integration contracts and B03 final catalog/stock socket bindings before full runtime acceptance. B01 is a separate technical workstream; do not alter signing/CI ownership or claim B05 closed testing clearance. No release build without CEO authorization.
