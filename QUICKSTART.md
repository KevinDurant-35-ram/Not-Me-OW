# 60s of Fun — Quick-Start & Playtest Verification Guide

Unity 6000.3.4f1 · URP 17.3 (Forward+) · Input System only · Blender 4.5 (asset generation)

## 0. One-time: (re)generate the 3D asset pack (optional — FBXs are already in the project)
```
"C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe" -b --python Tools/Blender/generate_models.py
```
Writes 31 stylized low-poly FBXs (pests, viewmodels, appliances, props, furniture) into `Assets/Art/Models/{Pests,Viewmodels,Props,Environment}`.
Authored in Unity space (+Z forward, +Y up, 1u = 1m), transforms applied, named pivot hierarchy, material name tags
(`__metal __gloss __glass __eye __emit`) that `AssetImportValidator` turns into URP/Lit on import.

## 1. Verify the imported assets
`Tools > 60s of Fun > Validate 3D Asset Pack` → Console must read
`3D asset pack: 31/31 found, 0 pivot errors, 0 non-URP materials`.

## 2. Build the slice
`Tools > 60s of Fun > Build Full Vertical Slice` (idempotent, ~5 s). It:
- adds the `Viewmodel` + `Pest` layers, enables Run In Background
- generates surface textures (`Assets/Generated/Textures`), materials (`Assets/Generated/Materials`), URP volume profile
- forges the UI sprite set (`Assets/Generated/UI` + `UiSpriteLibrary.asset`), the 11 `ModifierCardSO` cards (`Assets/Data/Cards`)
  and `Assets/Data/GameBalanceConfig.asset` (spec defaults; existing tuning is kept)
- builds the 5-room apartment (15 renovation zones, 3 windows, front door, fuse box, supply stack, glue bucket,
  3 paint buckets, 3 mousetraps, 3 vents, 5 appliances, furniture), lighting rig, Painter + URP camera stack, pests, systems
- saves `Assets/Scenes/60sOfFun_VerticalSlice.unity` (build index 0)

## 3. Play
Open the scene → Play. Main menu: **PLAY SHIFT (4×60s)** or **QUICK ROUND (1×60s)**.

| Input | Action |
|---|---|
| WASD / Shift / Space | move / sprint (+6° FOV) / hop (out of glue) |
| LMB | smart tool picked from what you aim at: roller (base coat / paint / varnish) · paste brush (wallpaper strips) · **hammer** (click per nail strike) · **putty knife** (hold on a crack) · **mop** (tiles) · PAINT BAZOOKA when drafted |
| RMB | use the left-hand gadget: spray (start) · **mallet** / **air horn** (unlocked in the upgrade tree) — a stun only PAUSES the raid |
| F / MMB | **mop-stick slap shot** (pinball flight; into an appliance / the front door / an open window = full finisher) |
| Q / mouse wheel | swap between unlocked gadgets |
| E (tap / hold) | grab vulnerable pest · latch window (0.35s) · reset trap · tape supplies (1.2s) · flip fuse box · spill glue |
| Holding a pest | **E** at an appliance = TIME-OUT (100% of the raid's damage back + speed) · **LMB** slap out the front door / out an open window · **E** elsewhere = shake (50%) |
| Click / Space | pick an upgrade-tree node between shifts |
| Esc · R · F9 · F10 | pause & settings · rematch · clean HUD capture · 0.35× slow-mo on dunks/punts |

## 4. Automated Play-Mode self-tests
`Tools > 60s of Fun > Run Self-Tests` → enters Play Mode, runs, exits, writes **`Temp/60s_SelfTest_Report.txt`**.
The runner pauses Play Mode and advances frames with `EditorApplication.Step()` (fixed 0.02s), so results are
deterministic and independent of editor focus. Current result: **ALL PASS (156/156)** covering raids (calm / telegraphed warning / one raider / dunk = damage undone / escape), both maps (Sunny Loft smoke test: rooms, kit, navmesh, 100% completion, tutorial), feel (popups, hit-stop, view punch), clean UI (deduped banner, alert chips, prompt formatting), two-stage zones (base coat → wallpaper strips, cracks → paint, nails → varnish, mop), work-spot aim assist, 5m floor reach + steep look-down mopping, mousetrap re-arm grace + aim assist, all five gadgets incl. LASER LURE,
assets & pivots, `_CleanProgress` shader drive, 2.2s / 2.2× spot-fix math, −50% supply chew + taping, grab → stuff into
Soup Pot / Washer (spinning `Drum_Pivot`) / Fridge / Toilet / Chandelier, trick-shot dunk, front-door HOME RUN, window
OUTTA HERE, scruff shake, combo/IN THE ZONE, +8% paint-coated assist, glue trapping the Mouse **and** slowing the Painter −60%,
12s draft (3+1 cards), Paint Bazooka area/kickback/coating, Blow-the-Fuse at 0:35 + fuse-box recovery, PASS/EVICTED at 00:00,
Shift 1→2, `<0.4s` rematch, Quick Round flow, live clock, and "no runtime errors logged".

## 5. Review shots
`Tools > 60s of Fun > Capture Review Shots` → 23 PNGs (1600×900, full URP stack + UI) in `Temp/`:
`Review_01_Hallway_FuseBox` · `02_Kitchen_Stove_Fridge` · `03_Bathroom_Washer_Toilet` · `04_Pest_Trio_Lineup` ·
`05_FPP_Holding_Cat` · `06_Card_Draft` · `07_Blackout_Glowing_Eyes` · `08_Full_HUD` · `09_Tutorial` · `10_VFX` · `11_Wallpaper_Strips` · `12_Hammer_Nails` · `13_Putty_Cracks` · `14_Mallet_Bonk` · `15_Net_Gun` · `16_Laser_Lure` · `17_Retro_Living` · `18_MainMenu_MapPicker` · `19_Loft_Menu` · `20_Loft_Living_HUD` · `21_Loft_OpenPlan` · `22_Loft_Bedroom` · `23_Loft_Bathroom`. UiForge also writes `Temp/UI_IconSheet.png`.

## Code map
- `Assets/Shaders/RenovationSurface.shader` — URP wipe-fill (roller-stroke edges, wet sheen) + sabotage overlay + coral attack rim + `_TarMode`
- `Assets/Scripts/Core` — `GameBalanceConfig`, `ModifierCardSO`, `MatchModifierContext` (+ `CardDraftController`), `GameEventBus`,
  `InputInterfaces` (+ `LocalPainterInput`), `MatchStateController`, `ApartmentLightingController`, `TrailerCaptureTools`, `SfUtil`
- `Assets/Scripts/Player` — `PainterController`, `PainterToolSystem`, `PainterViewmodelRig`, `PestGrabSystem`
- `Assets/Scripts/World` — `RenovationZone` (+ `ApartmentRoom`), `InteractiveProps` (`IInteractable`; `WindowLatch`, `Mousetrap`,
  `SupplyStack`, `FuseBox`, `SwingingFrontDoor` in `InteractiveProps/`), `SandboxAppliances` (base; `SoupPot`, `WashingMachine`,
  `RetroFridge`, `VintageToilet`, `ChandelierFan` in `SandboxAppliances/`), `EmergentMessSystem` (`KnockablePaintBucket`,
  `GlueBucket`, `GluePuddle`, `PaintCoatedState` in `EmergentMess/`), `NavMeshBootstrap`
- `Assets/Scripts/AI` — `PestCoordinator`, `PestBaseAI`, `CatPestAI`, `BirdPestAI`, `MousePestAI`, `PestProceduralAnimator`
- `Assets/Scripts/Feedback` — `ProceduralSfxBank` (41 synthesized SFX + 2 music loops), `AudioManager`, `JuiceVfxPool`
- `Assets/Scripts/UI` — `StylizedUiController`, `CardDraftUi`, `DirectionalPingHud`, `SettingsManager`, `UiSpritePainter`, `UiSpriteLibrary`, `UiKit`
- `Assets/Editor` — `UiForge`, `AssetImportValidator`, `ModifierCardGenerator`, `SixtySecondsPrototypeBuilder`, `SixtySecondsSelfTest`, `ReviewShots`

Note: Unity only serializes a MonoBehaviour/ScriptableObject whose file name matches its class, so each concrete component
named in the spec's grouped files lives in its own file inside the matching sub-folder.

## v2 art & onboarding rework (2026-11-22)
- **Models:** `generate_models.py` v2. Holding-edge bevels + Catmull-Clark subdivision + smooth normals, chibi pests with
  big sparkly eyes, eyelids, ears, 3-segment tails, collar/bell, pigeon wing tips & tail fan, gloves with finger/thumb pivots.
  Exported **flat** (Blender's `bake_space_transform` corrupts grandchildren); the parent travels as FBX custom property
  `sf_parent` and `AssetImportValidator` rebuilds the hierarchy, so every pivot has identity rotation at any depth.
- **Shading:** `Assets/Shaders/ToonLit.shader` (cel ramp, tinted shadows, blob highlight, rim, emission, ink outline).
  The importer bakes smoothed normals into UV3 so outlines never split on hard edges; glass stays URP/Lit transparent.
- **Animation:** `PestProceduralAnimator` v2 (species gaits, spring tails/ears/lean, squash & stretch, blinking, look-at,
  pigeon head pump, mode poses) and `PainterViewmodelRig` v2 (finger grip, tool strokes, sway springs, punt wind-up).
- **VFX:** `VfxAtlas` (16 procedural tiles) + multi-layer `JuiceVfxPool` effects (new `Vfx.Pow` comic burst on dunks/punts).
- **Icons:** `UiForge` v2 renders model icons in a preview scene (black/white double render for alpha) and turns them into
  outlined stickers; abstract glyphs are painted at 2x.
- **Onboarding:** main-menu **TUTORIAL** (9 guided steps with scripted pests, objective card, world arrow, auto step-back
  on mistakes, ends in a real shift), onboarding cards wait for SPACE (T = tutorial), and `WorldHintHud` shows live
  "[E] GRAB / [E] STUFF / [LMB] PUNT / HOLD [E] TAPE / [E] FUSE" bubbles in every match.

## v3 work points, gadgets & fixes (2026-11-22)
- **Whole-wall zones (11)**, area-weighted progress: wallpaper walls = roll a base coat over the whole wall, then hang strips one by one;
  paint walls = fill 3 cracks (putty knife) then paint; wood floors = hammer 6 nails then varnish; tile floors = mop.
  Sabotage strips the top stage first, then pries nails / re-cracks putty. Code: `RenovationZone.cs`, `WorkSpot.cs`, shader `_ProgressA/_Strips`.
- **Gadgets** (`PainterGadgets.cs`, `NetProjectile.cs`, pest reactions in `PestBaseAI` Bonk/Scare/Net/LureTo) with own models, synth SFX and VFX.
- **Hands v3** (2-segment fingers, cuffs, watch), tools ~1.5× bigger, new viewmodels: hammer, putty knife, mop, mallet, horn, net gun, laser.
- **Fixes:** the Painter root is on *Ignore Raycast* — its own capsule used to swallow the aim ray when looking down (floor mopping /
  traps only worked from some angles); floors reach 5.2m and work through small props; traps & work spots are aim-assisted;
  re-armed traps ignore the mouse still sitting on them.

## v4 maps, clean UI & game feel (2026-11-22)
- **Two maps**, one scene each (`Assets/Scenes/60sOfFun_RetroFlat.unity`, `60sOfFun_SunnyLoft.unity`), picked on the main menu
  (remembered in PlayerPrefs). Layouts: `Assets/Editor/MapLayouts.cs`; runtime: `MapCatalog`, `MapInfo`. Retro Flat got a rug,
  bookshelf, armchair, floor lamp, TV stand, plants, kitchen counter; Sunny Loft is new (open-plan living/kitchen, long corridor,
  bedroom + bathroom with tub, brick + herringbone, park view, morning light). 10 new decor models in the Blender generator.
- **UI v4**: one status cluster top-centre (timer pill, shift, progress bar with the 75% line), card icons top-right, alert chips
  top-left (only when active), one-line prompt + hold ring at the crosshair, compact tool belt, single deduped banner slot,
  pause = settings + controls. Menu: one button column + map cards with rendered previews.
- **Feel**: `FeelDirector` (hit-stop, view punch, FOV punch, world popups via `PopupHud`), "+N%" ticks while working, stage /
  wall completion beats, footsteps + landing dip, gadget-ready pings, 75%-reached callout.

## v5 readable loop, raids & model rework (2026-11-22)
- **Raids** (`PestCoordinator`): pests no longer harass non-stop. CALM (they wander, no sabotage) → 3s WARNING
  ("CAT RAID → KITCHEN!", HUD chip, edge arrow, "RAIDER!" marker) → RAID: one pest, one room, up to 12s (clock pauses
  while it is stunned / held). KO the raider (appliance, punt, yeet, scruff shake, horn-to-vent) → **RAID REPELLED, its
  damage is undone**; otherwise "…GOT AWAY". One raid every 20s (Chill 24s, Nightmare 16s), raiders rotate.
- **Faster renovation**: stage times ~35% shorter (wall base 1.4s, hang 1.7s, paint 1.7s, varnish 1.4s, mop 1.9s, putty 0.3s).
- Onboarding / how-to / tutorial explain the loop: WORK → RAID! → STUN · DUNK → WORK.
- **Models v5**: new "organic" Blender pipeline (`Part(voxel=…)`): each moving part is voxel-remeshed into ONE sculpted
  surface, colours transferred from the source shapes, paint volumes (`with part.paint():`) for stripes / bibs / panels,
  `with part.crisp():` for sharp details. Cat, pigeon, mouse, leather work-glove hands and 10 tools rebuilt.
  Look-dev renders: `blender -b --python Tools/Blender/preview_models.py -- out.png Pests/Cat_LowPoly.fbx …`.

## v9 feedback scope (2026-12-05): diagnostics + tone pass
- **Tone** (`Docs/Tone_Principle.md`): soup pot → `LaundryBasket`, toilet → `LinenCloset`, boot → mop-stick slap shot,
  no nausea tint / hiccups, pests taunt + smirk on return, the cat steals the roller once per shift (`PestCharacter`).
- **Diagnostics** (`Tools > 60s of Fun > Diagnostics`): Ignore-Pests Bot (D1) → `Docs/Playtest/D1_IgnoreBot_Results.md`;
  Playtest Report (D2 + D3) aggregates `persistentDataPath/Playtest/*.csv`; Capture Tone Test Shots (D4) → `Temp/ToneTest`.
  Settings: **PLAYTEST SURVEY** ("ANOTHER SHIFT?" after each shift) and **GREYBOX** (no fun points) toggles;
  command line `-playtest` / `-greybox`. Playtest guide: `Docs/Playtest/README.md`.
