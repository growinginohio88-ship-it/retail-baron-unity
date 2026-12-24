# Retail Baron 2.9.1 (code 20): alpha readiness review

Date: 2026-12-24. Branch: `alpha/core-loop-work-orders`. Based on 2.8.4 plus commit `197d731`.

## Verdict

**Ready to put on a phone for a first internal playtest. Not ready to send to outside alpha testers yet.**
The core loop works from an empty store to the first sale in editor tests. Two things stand between this
build and outside testers:

1. **No one has run it on a phone.** Touch feel, frame rate, heat, sound and installing over 2.8.4 are untested.
2. **Title art and audio (WO-01, WO-02) have not been delivered.** Testers will judge both.

## The build

| | |
|---|---|
| APK | `_out/Retail_Baron_2_9_1_alpha.apk` |
| Size | 64,614,841 bytes (64.6 MB). 2.8.4 was 87.9 MB. 35.4 MB under the 100 MB cap |
| SHA-256 | `A14F5C712B71205B4B3220B019A010D5084E76594DB04AD172D73C6B44AB63B2` |
| Identity | `com.genesisentertainment.retailbaron`, 2.9.1, versionCode 20, ARM64, min SDK 25, target SDK 36 |
| Certificate | Same as 2.8.4 (`f449ab80...`), so it should install over it. Not tried on a device |
| Permissions | Vibrate only (plus Android's internal receiver permission) |
| Checks | 10 of 10 shaders found; no FBX, keystore or secret files inside; zipalign OK |

Most of the size drop comes from the asset pruning already committed in `197d731`, which had never been built.

## Test results

| Suite | Result |
|---|---|
| Rule tests without Unity (.NET) | 302 of 302 passed |
| Unity EditMode | 540 of 540 passed (`edit_final291.xml`) |
| Unity PlayMode | 57 of 58 passed, 1 skipped (`play_final291.xml`) |

The skipped test needs an old prototype character file that is no longer in the project. An earlier full PlayMode run had
11 failures: ten older screenshot tests set the store's rank without resizing its floor, and one expected more shoppers
than were inside at that moment. The tests were corrected. The APK was built from the same code straight after the final run.

All of this ran in the Unity editor on a PC. Screenshots are in `_logs/alpha/frames`, result files in `_logs/alpha`.

## Work orders

| Work order | State | Notes |
|---|---|---|
| WO-03 Opening, Baron stages | Mostly done | Shelf, goods, stock, register, open, first customer. Five outfits by rank. |
| WO-04 Click-to-move | Done in editor | Restock and ring inside 60 seconds by taps alone is a test. |
| WO-07 Register tiers | Done in editor | Three tills, same footprint, faster each time. |
| WO-08 Shopper mood, reputation | Done in editor | Shopper card, four reason icons, plain reasons for reputation moves. |
| WO-09 Pricing, manager | Done in editor | Price card, presets, locks, manager pricing. |
| WO-11 Size | Target met | 64.6 MB against a target of 80 MB. Source art was not moved out of the project. |
| WO-13 Handoff | Partly done | Version, signing path, full test runs, this review. Baron face, hair, hand and moustache polish not started. |
| WO-06 Catalogue | Shelf display only | Real stock is now visible. The 30 new fixtures and 80 distinct goods models are not started. |
| WO-05 Starter store, land | Done in editor, except below | 9 x 9 m starter, 10-shelf limit, four new small plots. No second floor (the brief says later). Parking already added real bays (6 / 8 / 11 / 14). |
| WO-10 UI texture | **Not started** | |
| WO-01 Title art, WO-02 Audio | **Not started** | Assigned to the droid team in the brief. |
| WO-12 Hosting, WO-14 Premium | **Not started** | Not needed for a closed alpha. Hosting needs the domain, access and sign-in choices. |

## The starter store (WO-05)

- **Size.** A new game opens on an empty 9 x 9 m floor; it was 11 x 11 m. The camera frames all of it.
- **Shelf limits.** 10 / 11 / 12 / 13 for ranks 1-4, up from 3 / 6 / 9 / 12. Rank 5 and up are unchanged. The price of
  each extra shelf still climbs 45%, so money is the early limit rather than a cap.
- **Proof it fits.** Tests place 8 and 10 shelves plus the till, check that shoppers can reach all of them, and
  walk the Baron between every pair of shelves.
- **Land.** Four small plots join the five large ones: Front Porch $280, Back Room $300, Side Bay $320, East Bay $340.
  Each adds 9-18 m2, one shelf slot and one shopper. A small plot disappears from sale once the store outgrows it.
- **Shoppers arrive on foot.** They used to pop up at the door while their car was still driving in. Now they wait until
  it parks, step out beside it and walk to the door; neighbours walk up the pavement. The walk takes a few seconds:
  in a simulated ten minutes takings moved between -4% and +3% at ranks 1, 4 and 8. Shoppers served fell 3% at rank 1 and
  13-15% at ranks 4 and 8, with fewer walkouts. The goal-pacing test does not include the walk.
- **Previews.** Signs show name, price and size. The camera moves so the whole plot sits above the Build tray; a test
  checks all nine.
- **Upgrade pads.** Each plot for sale is marked by a softly glowing gold circle instead of a red and white bullseye.
- **Existing players keep their floor.** Rank 1 saves from 2.8.4 stay at 11 x 11 m with every shelf where it was.
- **Bug fixed: blocked stockroom.** Shelves could be placed across the stockroom door, so the Baron could never fetch
  stock again. That spot is now protected, and an old save with something there has it moved aside.
- **Starter floor is bare.** The bench, bin, ATM and plants by the door return at rank 2. They blocked the front aisle.
- **Pacing.** The simulated player still finishes all goals within the original time limits. It now changes the goods on
  a spare shelf when a new one is too expensive; with the old shelf limits that change made no real difference (137 minutes).

## What changed for the player

- **Tap to move.** The Baron walks to the tapped spot and stays. Shelf, register, queue, shopper and stockroom
  taps each do the obvious thing. The BE THE BARON mode is gone. Blocked spots show a red X.
- **You can see the stock.** Signs, name plates and filler blocks used to cover the goods. Each unit now stands on
  top of its shelf and disappears when sold. Glass cases keep goods inside, where they are harder to see.
- **The opening tells one story.** The tour, Build tray, checklist and open-store message used to disagree about
  whether the shelf or register came first.
- **Unattended line.** One soft chime and one advice line; waiting too long ends in a walkout with the goods.
- **Front and Reset** moved to the left edge. They sat on top of the stockroom door.

Existing bugs fixed: the crate the Baron carries was never drawn on the current model, and the .NET rule tests
did not compile.

## Known gaps to watch in the first playtest

- Fridge and freezer stock is hard to see from the normal camera height.
- The Baron's stage 3-4 hair has a slight grey that stage 5 (the original icon model) does not.
- Manager "Balanced" pricing is tested to stay within 3% of default takings, not to beat them.
- Shelves now draw their goods more openly; frame rate with 24 full shelves needs a real phone.
- Shoppers still disappear at the door when they leave; they do not walk back to their car.
- Plots for sale have a sign and a pad, but no fence around the ground they cover.
- The APK is signed with a debug key. A Play Store release needs a proper release key.

- The register upgrade card and the manager pricing card pass their rule tests, but nobody has looked at them on screen.
- The rule tests cover the walkout and the reputation reasons; those were not checked in screenshots.

## First phone test (about 15 minutes)

1. Install over 2.8.4 without uninstalling. The old save should load.
2. Start a new game. Reach the first sale without help. Note every hesitation. Does 9 x 9 m feel right?
3. Tap floor, shelf, stockroom, register and a shopper. Drag to pan, pinch to zoom.
4. Leave the register with a line waiting. Check that the alert is noticeable but not annoying.
5. Change one price in under three taps from the shelf.
6. Fill a large store and watch frame rate and heat for five minutes.
7. Close the app mid-game and reopen it.

## Rebuilding

Unity 6000.3.30f1 with Android Build Support. Set `RB_APK_OUTPUT`, `RB_KEYSTORE_PATH`, `RB_KEYSTORE_PASS`,
`RB_KEY_ALIAS` and `RB_KEY_PASS`, then run
`RetailBaron.EditorTools.PrototypeBuild.BuildAndroidApk` in batch mode. The build uses your key and then clears
it from the project settings. Without `RB_KEYSTORE_PATH` the APK will not install over earlier builds.
