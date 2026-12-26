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
| WO-10 audio | 35 runtime sounds, OGG/M4A versions and separate masters | All 35 package OGG runtime files match Unity; 35 M4A alternates are not imported; 35 FLAC masters are listed but absent from the ZIP. Unity also has four extra 281-named OGG files and five WAV files to reconcile. | The README describes WAV masters, while the handoff/master manifest describe separate FLAC masters. Resolve the format and file-set discrepancy; the 10 extra package OGG files are preview/test reels. |
| B035Audio | 11 OGG files | 11 present | No per-file source/license register was located in the current repository review. |
| Cast282 manifest | 34 character records; 60 texture names | 0 of 60 texture filenames matched the current tree | The manifest is not reconciled to the actual committed character assets. |
| Mixamo placeholders | — | 47 `.fbx.meta` files; 0 actual `.fbx` files | Pipeline notes say raw Mixamo FBX and extracted textures are gitignored. The source is intentionally not redistributed, but the project depends on external downloads and terms evidence. |
| POLISH_AAA full package manifest | 1,112 manifest rows | The Drive ZIP contains 1,077 matching files (1,076 size matches; one `PROJECT_STATUS.md` size mismatch); 35 FLAC masters are absent from the ZIP. Of the 1,079 files in the ZIP, 867 have exact paths in Unity: 857 exact SHA-256 matches and 10 text-metadata differences; 212 are source/preview/alternate-format files not imported into Unity. | The master manifest is a package manifest, not a runtime-only manifest. All 277 GLB, 101 SVG, 386 non-preview PNG, 35 runtime OGG and 10 packaged TTF files match the source ZIP byte-for-byte. No binary hash mismatches were found. |

## Art and procedural source findings

- WO-01/03, WO-04/05 and WO-06 account for **205 GLB models**, and every listed filename was found in the current Unity tree. The work-order readmes describe Python-generated glTF assets and source folders. This is useful provenance evidence, but it does not prove who owns the underlying human-authored source code or that contributor rights were assigned to Genesis.
- WO-07 and WO-09 readmes describe original procedural art/effects with rebuild scripts. Retain the exact scripts, generator dependencies, build outputs and contribution history. A statement that art is original does not replace a signed assignment.
- WO-08 lists 351 file references; 350 actual files were found. Its README says the UI art is original vector work. Fredoka and Nunito font notices are included under SIL OFL 1.1.
- The `RB_MasterManifest.csv` is a 1,112-entry package manifest. The matching Drive `Full polished package.zip` was downloaded and passed ZIP integrity testing. Archive SHA-256: `c1c09a45f78b43a27a8826fa97d430f0e014c695e433f9dc4e7096a1eb67983f` (75,358,528 bytes). After removing the manifest's `deliverables/` prefix, 1,077 manifest rows resolve inside the ZIP: 1,076 byte-size matches and one text-size mismatch (`PROJECT_STATUS.md`, 2,070 expected vs 2,244 actual). The 35 absent rows are all FLAC masters; the handoff says those masters are separate, but they were not located in the audited active Retail Baron Asset Hub folders.
- A SHA-256 comparison between the ZIP and current Unity `Assets/` tree found **857 exact matches**, **10 text/count-manifest differences**, **212 package files not imported into Unity**, and **zero binary SHA-256 mismatches**. The 212 exclusions are generator source scripts, previews/contact sheets, test reels, alternate M4A audio and related support files. The 10 differences are CSV metadata/count files, not art/audio binaries: POLISH_AAA/RB_IntegrationMatrix.csv, RB_MasterManifest.csv and outlined_counts.csv; WO-01-03_counts.csv, WO-04-05_counts.csv, WO-06_counts.csv, WO-07_Rivals_PageQuill_BloomStem/out/RB_RIV_Counts.csv, WO-08_UI_Kit_HUD_TownMap/out/manifest.csv, and WO-10_Audio_Music/loop_points.csv and loudness_report.csv. Retain both versions until the current canonical versions are approved.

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

The repository has **12 TTF font files**. All 10 TTF files in the Full polished package match Unity byte-for-byte. The two additional Unity copies of Baloo 2 and Nunito are exact duplicates of the packaged versions. OFL 1.1 texts are included for the identified families (Baloo 2, Nunito, Pacifico, Playfair Display and Fredoka). Confirm exact upstream font versions, reserved-name restrictions and that the correct notices are included in the shipped package. Maintain one versioned source/notice record per family.

## Primary legal gaps

1. **1,143 content files** in the ledger still lack a per-file source or license record. Group-level work-order/source documentation exists for some of these files, but it is not a signed assignment or complete file-level chain of title.
2. **246 character-pipeline files** need exact source lineage and Mixamo/MPFB terms review. The missing FBX/textures are an intentional non-redistribution boundary, but the project still needs a reproducible and auditable source record.
3. WO-10 still needs reconciliation: four 281-named OGG variants and five WAV files in Unity are outside the 35-file runtime set; the 35 FLAC masters listed in the manifest were not found; the README says WAV masters while the handoff says FLAC. **11 B035Audio OGG files** lack a source/license register.
4. **350 WO-08 UI files** have an original-vector claim, not a signed creator assignment.
5. **83 WO-07/WO-09 files** have original/procedural claims and source scripts, but no contributor assignment schedule.
6. The 1,112-row POLISH_AAA manifest is now reconciled to the Drive source ZIP and Unity tree. The 10 text metadata differences need a canonical-version decision; the 212 excluded source/preview/alternate-format files should remain documented as non-runtime exclusions. The 35 FLAC masters need to be located and hashed separately.
7. The repository-wide copyright notice does not establish that Genesis owns every code or asset file.
8. A search of the active Personal Drive account for signed copyright/IP assignments, work-made-for-hire agreements, contractor agreements and contributor agreements did not locate signed transfer documents. This is a search result, not proof that no agreement exists elsewhere.

## Required closeout

- Resolve the 10 text/count-manifest differences and update the master manifest only after the canonical current versions are chosen.
- Locate the 35 separate FLAC masters, calculate SHA-256, and store them with the source package; if they no longer exist, document that fact and retain the OGG runtime masters.
- Preserve the Full polished package archive checksum and per-file SHA-256 inventory. Add the 63 generator scripts to a versioned source location if they are still needed for reproducibility; they are not Unity runtime files.
- Create one current source/license record for each runtime asset and link each file to the exact source script, creator, acquisition/creation date, provider terms or third-party license.
- Reconcile the 35 runtime OGG files, four extra 281-named OGG variants, five WAV files, 35 M4A alternates and 35 separately listed FLAC masters; confirm which master format is authoritative and retain source masters.
- Create a separate provenance/license register for all 11 B035Audio files.
- Reconcile all 34 Cast282 records and 60 texture references to actual committed files; retain official Mixamo terms and download evidence without redistributing prohibited source downloads.
- Verify all font versions and bundled OFL notices.
- Obtain signed creator/contractor assignments or valid work-made-for-hire documents where applicable.
- Recompute SHA-256 for every release asset and compare against the exact release build, not just the repository tree.

**No gameplay code, art, audio, character assets, Unity settings, build configuration or publishing settings were changed.** This branch adds audit records only.