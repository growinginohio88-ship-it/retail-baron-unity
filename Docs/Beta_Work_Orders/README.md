# Retail Baron — Beta work orders B02–B04

Issued 2026-12-24 following the master review of version 2.9.1 (Android code 20). **All three are unassigned, ready for CEO delegation.** This is a documentation-only package; no implementation, release approval, build or version bump has been performed.

| Order | Scope | Dependency |
|---|---|---|
| [RB-B02 — Visual identity](RB-B02_Visual_Identity.md) | Title, UI textures, characters, environments | Send style/scale contract to B03 early |
| [RB-B03 — Content and customization](RB-B03_Content_and_Customization.md) | 30 fixtures, 80 distinct goods, catalog and sandbox | Final asset production follows B02 contract |
| [RB-B04 — Gameplay and immersion](RB-B04_Gameplay_and_Immersion.md) | Opening, customers, staff, economy, progression, audio and device verification | Logic and audio audit may start in parallel; final runtime checks require B02/B03 integration |

B01 (technical foundation) and B05 (closed-testing candidate) remain separate, outside this package. Keep all work on isolated branches from current canonical main; coordinate shared files and integrate only after CEO review. No competing master, no APK overwrite, no premature claim of release readiness. See [AGENTS.md](../../AGENTS.md).

Each order contains seven execution packages, acceptance gates and a common evidence/handoff contract. The CEO decides assignment, approved scope changes and final integration.
