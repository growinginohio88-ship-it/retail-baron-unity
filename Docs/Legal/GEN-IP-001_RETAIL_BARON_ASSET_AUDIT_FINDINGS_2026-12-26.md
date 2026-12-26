# GEN-IP-001 — Retail Baron asset audit findings

**Audit date:** 2026-12-26  
**Repository:** `growinginohio88-ship-it/retail-baron-unity`  
**Branch reviewed:** `main`  
**Baseline commit:** `c7a0224c5a36510fe418ea80ec2f94568530e350`  
**Scope:** Unity `Assets/` tree, 3D/UI art, character pipeline, fonts, audio and supporting asset manifests. This is an evidence inventory, not a legal opinion or release clearance.

## File created in this audit branch

- `Docs/Legal/GEN-IP-001_RETAIL_BARON_ASSET_LEDGER_2026-12-26.csv` — 4,591 file-level rows. Each row records the exact repository path, file size, Git blob SHA-1, available work-order evidence and rights-review status.

The Git blob SHA-1 identifies the exact file version in this repository. It is not a file SHA-256. This pass did not download and re-hash every binary.

## Baseline inventory

The current `Assets/` tree contains **4,591 tracked files**:

- **2,175** non-`.meta` files (content, code, models, textures, audio, Unity assets and documentation).
- **2,416** Unity `.meta` files (importer/GUID metadata; not counted as standalone creative assets).

Notable content counts: 1,029 PNG, 277 GLB, 238 MAT, 186 C#, 113 prefab, 101 SVG, 86 Unity asset, 50 OGG, 12 TTF, 11 CSV, 5 WAV, plus project and support files.

## Per-file evidence coverage

| Evidence source | Listed files | Current-tree result | What the evidence proves |
|---|---:|---:|---|
| WO-01 to WO-03 | 118 GLB | 118 matched | Readme describes procedural glTF generation and Python source. No signed creator assignment is included. |
| WO-04 to WO-05 | 71 GLB | 71 matched | Readme describes original store environment/product models and procedural source. No signed creator assignment is included. |
| WO-06 | 16 GLB | 16 matched | Readme describes original Voltage Electronics models and procedural source. No signed creator assignment is included. |
| WO-08 UI kit | 351 file references | 350 files matched; one `mockups/` directory entry is not a file | Readme claims original vector work. No per-file creator/assignment record is included. |
| WO-07 rival stores | Current work-order folder inventoried | Present in repository | Readme describes original procedural designs and Python sources; individual ownership transfer is not evidenced. |
| WO-09 effects | Current work-order folder inventoried | Present in repository | Readme describes original procedural effects and source scripts; individual ownership transfer is not evidenced. |
| WO-10 audio | README says 35 sounds × OGG/M4A plus WAV masters | Current tree has 39 OGG and 5 WAV in WO-10; no M4A files | README claims original synthesis/no samples, but the tracked file set does not match the described deliverable set. |
| B035Audio | 11 OGG files | 11 present | No per-file source/license register was located in the current repository review. |
| Cast282 manifest | 34 character records; 60 texture names | 0 of 60 texture filenames matched the current tree | The manifest is not reconciled to the actual committed character assets. |
| Mixamo placeholders | — | 47 `.fbx.meta` files; 0 actual `.fbx` files | Pipeline notes say raw Mixamo FBX and extracted textures are gitignored. The source is intentionally not redistributed, but the project depends on external downloads and terms evidence. |
| POLISH_AAA master manifest | 1,112 deliverable paths | 0 matched to current `Assets/` paths | This manifest is not a live inventory of the current Unity Assets tree; its `deliverables/...` entries need a separately located package or replacement manifest. |

## Art and procedural source findings

- WO-01/03, WO-04/05 and WO-06 account for **205 GLB models**, and every listed filename was found in the current Unity tree. The work-order readmes describe Python-generated glTF assets and source folders. This is useful provenance evidence, but it does not prove who owns the underlying human-authored source code or that contributor rights were assigned to Genesis.
- WO-07 and WO-09 readmes describe original procedural art/effects with rebuild scripts. Retain the exact scripts, generator dependencies, build outputs and contribution history. A statement that art is original does not replace a signed assignment.
- WO-08 lists 351 file references; 350 actual files were found. Its README says the UI art is original vector work. Fredoka and Nunito font notices are included under SIL OFL 1.1.
- The `RB_MasterManifest.csv` is a 1,112-entry deliverable list, but its paths do not map to the current Unity `Assets/` tree. Do not use it as proof that the current 277 GLB, 1,029 PNG, 101 SVG or other runtime assets are individually covered.

## Audio

- The WO-10 README states that 35 sounds were synthesized from scratch, with OGG and M4A versions plus 24-bit WAV masters. The current Unity Assets tree contains **39 OGG and 5 WAV** in the WO-10 folder, and no M4A. There are also **11 separate OGG files** under `Assets/_Project/Resources/B035Audio/`.
- Four extra OGGs in WO-10 appear to be alternate/281-named versions; the README and runtime file set need one current, authoritative track list.
- B035Audio has no per-file source/license schedule in the current repository. Do not assume the WO-10 “no samples” statement covers this separate folder.
- For WO-10, preserve the source scripts, fixed random seeds, generator dependencies and original masters. Confirm who authored the compositions and scripts and obtain the appropriate written assignments.

## Characters and Mixamo

- `Assets/_Project/Characters/Cast282/manifest.json` contains **34 character records** and references **60 texture filenames**. None of those 60 filenames were found in the current Git tree.
- The character folder contains **47 FBX metadata placeholders** but no actual FBX files. The character pipeline describes 12 Mixamo characters and 26 animation clips; raw Mixamo FBX and extracted diffuse textures are deliberately gitignored to avoid redistributing raw downloads.
- The pipeline README states Mixamo assets may be used in compiled games, but the applicable Adobe/Mixamo terms, download/account evidence and exact source file list are not bundled here. Obtain and retain the terms/version applicable to the downloads.
- Map each committed derived mesh, material, prefab and animation to its original source. Confirm that no raw or extracted Mixamo asset is being redistributed in source packages or parity uploads, and confirm the compiled-game permission covers the exact derived files used.

## Fonts

The repository has **12 TTF font files**. OFL 1.1 texts are included for the identified families (Baloo 2, Nunito, Pacifico, Playfair Display and Fredoka). Confirm exact upstream font versions, reserved-name restrictions and that the correct notices are included in the shipped package. Some families have multiple copies/weights in separate work-order folders; maintain one versioned source/notice record per family.

## Primary legal gaps

1. **1,143 content files** in the ledger have no per-file source or license record in this pass.
2. **246 character-pipeline files** need exact source lineage and Mixamo/MPFB terms review. The missing FBX/textures are an intentional non-redistribution boundary, but the project still needs a reproducible and auditable source record.
3. **44 WO-10 audio files** have a broad original-synthesis claim, but the README and current file set do not reconcile. **11 B035Audio OGG files** lack a source/license register.
4. **350 WO-08 UI files** have an original-vector claim, not a signed creator assignment.
5. **83 WO-07/WO-09 files** have original/procedural claims and source scripts, but no contributor assignment schedule.
6. The 1,112-row POLISH_AAA manifest does not describe the current Unity Assets tree and must not be treated as the release asset ledger.
7. The repository-wide copyright notice does not establish that Genesis owns every code or asset file.

## Required closeout

- Reconcile the POLISH_AAA deliverables package or replace its stale manifest with a current path-by-path inventory.
- Create one current source/license record for each runtime asset and link each file to the exact source script, creator, acquisition/creation date, provider terms or third-party license.
- Reconcile the 39 WO-10 OGG and 5 WAV files against the stated 35-sound deliverable; identify the 4 alternate versions and determine whether M4A files are missing or intentionally not shipped.
- Create a separate provenance/license register for all 11 B035Audio files.
- Reconcile all 34 Cast282 records and 60 texture references to actual committed files; retain official Mixamo terms and download evidence without redistributing prohibited source downloads.
- Verify all font versions and bundled OFL notices.
- Obtain signed creator/contractor assignments or valid work-made-for-hire documents where applicable.
- Recompute SHA-256 for every release asset and compare against the exact release build, not just the repository tree.

**No gameplay code, art, audio, character assets, Unity settings, build configuration or publishing settings were changed.** This branch adds audit records only.