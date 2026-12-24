# Retail Baron contributor rules

The only working baseline is this repository's `main`. As of 2026-12-24 it is version 2.9.1, Android version code 20. The HQ copy is historical and must not be built or edited.

- Start from current main and record the starting commit. Do not restore an older project export over current files.
- Inspect open PRs before editing; avoid parallel conflicting edits and duplicate version increments. Reconcile unique changes before closing older PRs.
- Preserve approved UI layout, existing saves, package identity, original assets and Unity .meta pairs. Never downgrade version/code or silently change signing identity.
- Run simulation tests, full Unity EditMode and PlayMode when available, and check Android artifact identity, signing, size and SHA-256. State any missing device checks.
- Keep one active verified candidate in the designated private Drive, paired with exact source commit. Archive superseded packages; never publish without CEO approval.
- Do not commit credentials or signing material.

