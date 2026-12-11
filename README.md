# Retail Baron (Unity)

Mobile retail tycoon, Unity 6.3 LTS + URP, iOS and Android. This repo is the port of the browser
prototype (v5); the prototype stays the design reference for numbers and feel.

## What works today (Phase 0, first part of Phase 1)

- **The whole game simulation in plain C#** (`Assets/_Project/Scripts/Simulation`): shoppers, queue,
  combo scans, cashiers, stockers, rush hours, 26-goal chain, 5 tiers, upgrades, rivals and buyouts,
  offline earnings, franchise prestige, save data. No Unity types inside, so it is fully testable.
- **Economy numbers generated from the prototype's `economy.js`** (`EconomyDefaults.cs`), editable in
  an `Economy` asset in the Inspector.
- **Pacing tests** (`Assets/_Project/Tests/EditMode`): a port of the prototype's playtest bot plays the
  game. Current result: active player finishes the chain in about 21.0 min, casual in about 24.9 min
  (prototype: 20.4 and 25.2). The tests fail if either drifts more than 10%. 16 tests in total.
- **A playable store scene**: game loop, autosave, offline "welcome back" earnings, a store view that
  uses the team's art where it exists and greybox shapes where it doesn't, character clips
  (Walk, WaitInLine, Scan, Restock...), tap a shelf to restock, tap the line to scan, and a temporary
  on-screen HUD (IMGUI) for buying shelves, expanding, upgrades and rival buyouts.
- **Starter art from the team's Drive** in `Assets/_Project/Art`: 12 products, 4 department gondolas,
  5 tier floors, checkout lane, Baron, cashier, stocker, low-stock marker, patience bubbles, and the
  three texture atlases from the Polish Pass 2 handoff. Reference data (palette, juice/haptics spec,
  WO-07 offsets, scene budget) is in `Assets/_Project/Data/Reference`, the handoff brief in `Docs/`.

## First-time setup (about 15 minutes)

1. Install **Unity 6.3 LTS** with Android Build Support (and iOS Build Support on a Mac) from Unity Hub.
2. Clone this repo. (Art is plain git for now; see `.gitattributes` for switching to Git LFS later.)
3. In Unity Hub: **New project > Universal 3D (URP)**, name it anything, create it, then close Unity.
   Copy that project's `Packages/` and `ProjectSettings/` folders into the root of this repo
   (next to `Assets/`). Commit them. From then on, open this repo folder in Unity Hub with **Add > Add project from disk**.
4. In Unity: **Window > Package Manager > + > Add package by name**, add:
   - `com.unity.inputsystem` (say Yes to enabling the new input backend and restarting)
   - `com.unity.cloud.gltfast` (imports the team's `.glb` files)
   - `com.unity.test-framework` (usually already there)
5. Menu **Retail Baron > 1. Create Economy and Art Catalog assets**
6. Menu **Retail Baron > 3. Auto-fill Art Catalog from imported art** (links every `.glb` it finds by name)
7. Menu **Retail Baron > 2. Build greybox Store scene**, then press **Play**.
8. Run the tests: **Window > General > Test Runner > EditMode > Run All**.

To play on a phone: **File > Build Profiles > Android > Switch Platform**, add `Scenes/Store` to the
scene list if it isn't there, plug in the phone with USB debugging on, **Build and Run**.

## Adding more art from Drive

Drop any `RB_*.glb` into a folder under `Assets/_Project/Art/` and run menu step 3 again. Names follow
the team's manifest: `RB_PRD_<ProductName>`, `RB_ENV_Gondola_<Department>`, `RB_ENV_FloorTier<N>`,
`RB_CHR_*`. Anything not found stays greybox. Shopper art is a modular kit (body, bottoms, hair,
accessories); those parts need assembling into whole shopper prefabs before the catalog can use them.

If products float or clip on the gondolas, tune **Shelf Board Heights**, **Shelf Usable Width** and
**Shelf Front Z** on the Art Catalog asset; no code change needed.

## Layout

```
Assets/_Project/
  Scripts/Simulation/   plain C# game rules (asmdef: no engine references)
  Scripts/Core/         GameLoop, SaveService
  Scripts/Store/        StoreView, PersonAnimator, TapTarget
  Scripts/UI/           DebugHud (temporary; UI Toolkit HUD next)
  Scripts/Data/         EconomyAsset, ArtCatalog (ScriptableObjects)
  Scripts/Editor/       Retail Baron menu: asset setup, scene builder, art auto-fill, pacing bot
  Tests/EditMode/       pacing and simulation tests
  Art/                  the team's .glb and atlases
  Data/Reference/       palette, juice/haptics spec, scene budget, WO-07 offsets
Docs/                   handoff brief from the art team
```

## Next up

- UI Toolkit HUD in the Gilded Toybox style (Baloo 2 + Nunito, palette from `RB_MasterPalette.json`)
- Juice: wire the 12 triggers in `RB_Juice_Haptics_Spec.csv` (VFX, sounds, haptics) to the simulation events
- Town scene with the three rival interiors (WO-06 Voltage, WO-07 Page & Quill and Bloom & Stem with the -5.5, 0, -6.5 offset)
- GPU instancing for products and LOD switching per the scene budget (60 fps, 120 draw calls on a 2022 mid-range phone)
