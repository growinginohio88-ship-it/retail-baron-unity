# RB-B02.1 — Baron Deco Style, Material & Scale Contract (Handoff to B03 / B04)

**Work order:** RB-B02 — Baron visual identity  
**Branch:** `rb-b02/baron-visual-identity`  
**Starting baseline SHA:** `0e62a53ffc0df108e637f4b24d33f205b00d1486` (`origin/main`, Retail Baron 2.9.1 / Android code 20)  
**Authority:** `Docs/BARON_STYLE.md` (v2.0 Baron Deco), `Docs/UI_ORGANIZATION_MAP.md`, `Docs/CHARACTER_PIPELINE.md`, `Docs/ALPHA_REVIEW_2026-12-24.md`

---

## 1. Locked Baron Deco Palette (v2.0)

Every new fixture, merchandise mesh, character uniform, environment surface, and UI element MUST draw from these exact palette values (`RetailBaron.UI.Palette` and `RetailBaron.Store.LowPoly.LowPolyPalette`):

| Role | Name | Hex | Linear / RGB | Allowed usage |
|---|---|---|---|---|
| **Hero** | Candy Apple Red | `#C1272D` | `(0.757, 0.153, 0.176)` | Primary brand fill, Baron tailcoat, fixture frames, primary dock/buttons |
| **Hero Bright** | Candy Bright | `#E03A31` | `(0.878, 0.227, 0.192)` | Highlighted candy surfaces, active buttons, accents |
| **Metal** | Baron Gold | `#F2C14E` | `(0.949, 0.757, 0.306)` | Trim, rims, crests, progress bars, selected indicators, reward highlights |
| **Metal Deep** | Brass | `#D9A441` | `(0.851, 0.643, 0.255)` | Rims, rails, structural brass, warm metallic trim |
| **Ground** | Baron Cream | `#FAF3E3` | `(0.980, 0.953, 0.890)` | UI card ground, shelf boards, walls, light surfaces |
| **Wood** | Warm Walnut | `#6B4632` | `(0.420, 0.275, 0.196)` | Counters, cabinetry, wooden fixtures, warm floors |
| **Trim / Shadow** | Burgundy | `#7A1622` | `(0.478, 0.086, 0.133)` | **Trim & shadows ONLY** — never large UI slabs or dark maroon fills |
| **Ink / Text** | Deep Ink | `#2A0D12` | `(0.165, 0.051, 0.071)` | Primary body/heading text on cream/gold (contrast ≥ 4.5:1) |
| **Action / Money** | Baron Teal | `#0E7C6B` | `(0.055, 0.486, 0.420)` | **Go / Confirm / Money ONLY** (START, Place, Restock, Order, positive cash) |
| **Cold / Accent** | Deep Green | `#1E4D3B` | `(0.118, 0.302, 0.231)` | Sparing accent (freezer header, produce valance) |

### Accessibility & Contrast Law (WO-10 / B02.6)
- Ordinary body text contrast target: **≥ 4.5:1** (WCAG AA).
- Cream (`#FAF3E3`) text on Candy (`#C1272D`) or Burgundy (`#7A1622`) or Teal (`#0E7C6B`).
- Deep Ink (`#2A0D12`) or Burgundy (`#7A1622`) text on Cream (`#FAF3E3`) and Gold (`#F2C14E` / `#D9A441`).
- **Never** light grey text on cream (flagged in 2.9.1 baseline on Shopper Card and Setup Card).
- Disabled controls remain legible (≥ 3:1 icon/label legibility) and never silently swallow taps (`UiButton.OnRefused`).

---

## 2. Shared Material IDs & Shaders (B03 Coordination)

All runtime 3D assets MUST use the pinned shaders already in `Always Included Shaders` and `Assets/_Project/Resources/ShaderKeepers/`:

| Shader | Keeper Material | Use |
|---|---|---|
| `Universal Render Pipeline/Lit` | `Keeper_Universal Render Pipeline_Lit.mat` | All fixtures, merchandise, cast characters, lighting fixtures, exterior props |
| `Universal Render Pipeline/Unlit` | `Keeper_Universal Render Pipeline_Unlit.mat` | Floor checker (`VP_floor_unlit`), contact shadows |
| `RB/BaronHero` | `Keeper_RB_BaronHero.mat` | Baron hero character only (`Cast282/Baron.prefab`) |
| `Sprites/Default` | `Keep_Sprites_Default.mat` | Fixed in-world 2D signs/sprites (never billboarded) |

### Shared Material Cache (`LowPolyPalette`)
B03 fixtures and products SHOULD reuse `LowPolyPalette.Mat(color)`, `LowPolyPalette.GlossMat(color, smoothness, metallic)`, `LowPolyPalette.EmissiveMat(base, emission)`, and `LowPolyPalette.GlassMat` rather than allocating per-instance materials:
- `LP_C1272D` (Candy), `LP_7A1622` (BurgundyShadow), `LP_F2C14E` (Gold), `LP_FAF3E3` (Cream), `LP_0E7C6B` (Teal), `LP_8C6138` (Wood), `LP_Glass` (transparent alpha `0.16`, `RenderQueue.Transparent`, `_ZWrite = 0`, `ShadowCastingMode.Off`, `receiveShadows = false`).
- **Mobile budget:** ≤ 6 materials per cast character; ≤ 3 materials per fixture; textures ≤ 1024px (512px for crowd/goods); target combined APK ≤ 80 MB (hard cap < 100 MB).

---

## 3. Fixture, Product & Socket Scale Contract (Handoff to B03)

All 3D models use **1 Unity unit = 1 metre**, Y-up, `+Z` = customer-facing front, `-Z` = back/staff side.

### Root Pivot Convention
- **Every fixture:** Root pivot at **floor centre `(0, 0, 0)`** of the placement footprint. Never bake world offsets or rotations into meshes.
- **Every product mesh:** Root pivot at **bottom centre `(0, 0, 0)`** so `StoreView` can place stock directly onto shelf board `Y` coordinates without sinking or floating.
- **Every character:** Root pivot at **floor centre between feet `(0, 0, 0)`**, facing `+Z`.

### Standard Fixture Dimensions & Stock Sockets
| Fixture Family | Footprint (`W × D`) | Total Height | Stock Socket / Board Y (`local Y`) | Usable Width (`X`) | Front Socket `Z` | Notes |
|---|---|---|---|---|---|---|
| **Standard Shelf / Gondola** (`ShelfUnitModel`) | `1.90 × 0.62 m` | `1.78 m` | `0.26, 0.66, 1.06, 1.46 m` | `1.62 m` | `+0.10 m` | Top visible stock stands on top/open tiers (`StoreView`); crowned-cart end-cap on `+X` |
| **Chilled / Cold (`Fridge`, `Freezer`, `DairyCase`)** | `1.90 × 0.62 m` | `1.78 m` | `0.26, 0.66, 1.06, 1.46 m` | `1.56 m` | `+0.06 m` | Must include self-lit `ColdInterior` emissive back + `LightStrip`; glass at `Z = +0.255 m` (`GlassMat`, `ShadowCastingMode.Off`) so goods never clip glass |
| **Checkout Counter (`CheckoutModel`)** | `2.00 × 0.88 m` | `1.80 m` | Counter top `Y = 0.95 m` | `1.90 m` | `+0.44 m` (queue) / `-0.44 m` (cashier) | Same footprint across all 3 till tiers (0, 1, 2) |
| **Product Unit (1 stock item)** | `0.18–0.32 × 0.14–0.26 m` | `0.16–0.34 m` | Bottom pivot `Y = 0` | Fits 4–6 across `1.62 m` | Must clear `Z = +0.22 m` inside cold glass | Silhouette must read cleanly from phone overhead camera (~11–16 m distance) |
| **Characters (Adult)** | Radius `~0.28 m` | `1.65–1.78 m` | Floor pivot `Y = 0` | — | Facing `+Z` | Friendly proportions (~5.5–6.5 heads), Humanoid rig |

---

## 4. Shape, Lighting & World Rules

- **Shape language:** Smooth stylized realism — rounded bevels, smooth normals, Gilded-Age department-store dressing (stepped Art Deco trim, brass rails, walnut counters, crowned-cart motif).
- **Lighting:** Warm inviting key light; `StoreViewLighting` enforces `MaxRealtimeLights = 6` (chandeliers prioritized, no point-light shadows), emissive bulbs + horizontal `LightPool` discs.
- **No billboarding (non-negotiable):** `FaceCameraYaw` is a permanent no-op. All signs, price boards, and world labels use fixed orientation (`FixedLabelRot28` or `ShelfMountRot28`).
- **No decorative-only fakes:** Starter store (9 × 9 m, Rank 1) is modest and uncluttered; materials and architectural richness visibly scale with Rank (1 → 8).

---

## 5. Character Animation Call Sites (Handoff to B04)

`PersonAnimator` (`Assets/_Project/Scripts/Store/PersonAnimator.cs`, `[DefaultExecutionOrder(100)]`) is the single animation interface for both Humanoid `Cast282` prefabs and `LowPolyFigure` fallbacks:

- **Looping calls (`PersonAnimator.Play(clip)`):**
  - Locomotion: `"Walk"`, `"Idle"`, `"Hurry"`, `"Walkout"`, `"WalkWithBasket"`, `"PushCart"`
  - Work / Interaction: `"CarryBox"` / `"Carry"`, `"Scan"`, `"Restock"` / `"Stock"`, `"BrowseAndPick"`, `"WaitInLine"`
- **One-shot reactions (`PersonAnimator.React(clip, seconds)`):**
  - `"BaronCelebrate"` → Humanoid `"Cheer"` (LowPoly `HatTip`)
  - `"BaronWorried"` → Humanoid `"SadIdle"` (LowPoly `Handoff`)
  - `"Wave"` → Humanoid `"Wave"`
- **Foot sync:** `PersonAnimator.FootSyncTarget(groundSpeed)` maps ground speed against `WalkClipSpeed = 1.35f` (clamped `0.55..2.3f`, matching Baron's `3.0 m/s` stride).
- **Life layer:** `CharacterLifeLayer` drives breathing (chest bone), eye darts (eye/head bones), and eyelid blink blendshapes where present.
- **Baron career stages:** `BaronStages.Apply(baronGo, stage)` (`stage = 1..5`, mapped from rank via `BaronStages.StageForRank(rank)`) is called automatically by `StoreView.SyncBaronStage()` and mirrored to `BaronPortraitStage28.SetStage(stage)`.

---

## 6. Live Baseline Audit Findings (2.9.1 / `0e62a53`)

Issues identified in live 2.9.1 captures (`_logs/alpha/frames/` & `_out/screenshots_284/01_title.png`) to be resolved in B02.2–B02.7:
1. **Title / Loading (B02.2 / WO-01):** Currently displays a flat crimson radial backdrop with the square app icon, a gold `PLAY` button, and no live warm store backdrop, no Settings/Help buttons, and no Baron Teal primary CTA (`▶ START` / `▶ CONTINUE`).
2. **Baron Stages (B02.3):**
   - Stage 3 & 4 apply `FirstGrey` hair dye while Stage 5 reverts to rich dark brown (`null` dye) — creating an unintended grey-hair mismatch.
   - Stage 1 apron gold waist ribbon (`ApronTie`) spans `half = 1.5 rad` at a wide radius, floating past the apron edges on both sides.
3. **Staff & Shopper Cast (B02.4):** Audit `Cast282` prefabs + `CharacterLifeLayer` attachment + customer accessory proportions (glasses/hats) + procedural fallback face safety.
4. **Environment (B02.5):**
   - `StoreViewVisualPass.BuildImperialDressing()` places `FloorPinstripeB` at `centreZ` instead of `backZ + 1.05f`, drawing a stray yellow bar directly across the middle of the starter shop floor.
   - Rank 1–5 dressed floor tint is identical (`Color.white`), and architectural material growth between modest starter (Rank 1) and high ranks (Rank 5–8) can be made visibly richer.
5. **UI Texture & Accessibility (B02.6 / WO-10):**
   - Alpha lane cards (`ShelfCard`, `PriceCard`, `ShopperCard`, `CratePill`, `CratePicker`) use flat cream panels (`UiKit.Panel`) instead of gold-rimmed Baron Deco cards (`UiKit.RimmedPanel`) with header ribbons.
   - `ShopperCard` body text and `SetupCard` step text have low contrast on cream; `BuildTray` disabled action buttons (`Rotate`, `To Tray`, `Restock`, `Open Store`) have muted low-contrast labels.
   - **CEO Review Flag:** `Front` and `Reset` buttons were relocated to the left edge in 2.9.1 to clear the stockroom door; preserved in place and flagged for CEO confirmation.
6. **Visual Integration QA (B02.7):** Audit live asset bindings, shader keepers, and unused runtime duplicates in `Assets/_Project/Art/` and `Resources/`.
