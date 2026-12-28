# 60s of Fun - Sound Effects Licensing Manifest

Generated 2026-12-05 by `Tools/Audio/make_manifest.py` from `Tools/Audio/sfx_recipes.py`.

**Every sound effect in the game is a real recording released under CC0 1.0 Universal (public domain).**
No attribution is legally required; credits are given below as a courtesy. No AI-generated audio and no
synthesized placeholder effects are shipped: `SfxLibrary` only plays clips from `Assets/Resources/Sfx/<Sfx>/`.

| Source | License | Proof |
|---|---|---|
| BigSoundBank.com - Joseph SARDIN (field / Foley recordings, 48 kHz 24-bit) | CC0 1.0 | https://bigsoundbank.com/licenses.html (each page also states "CC0 (public domain)") |
| Kenney - Music Jingles | CC0 1.0 | https://kenney.nl/assets/music-jingles (License.txt in the pack) |
| Kenney - Impact Sounds, Interface Sounds, UI Audio, RPG Audio | CC0 1.0 | https://kenney.nl (Tools/Audio/kenney_cache/LICENSE_Kenney_CC0.txt) |

Suggested credit line: *Additional sounds: Joseph SARDIN - BigSoundBank.com; Kenney (kenney.nl).*

## Processing
All clips are edited by `Tools/Audio/sfx_forge.py` (runs in Blender's Python: audaspace + numpy): mono 44.1 kHz,
event extraction, tape-speed pitch / glide / reverse / layering where noted in the recipes, onset trim (<= 1 ms pre-roll),
tail trim + fade, per-category loudness matching and a -2.2 dBFS soft-knee ceiling (Vorbis-safe). Originals are not
shipped; they live in `~/Downloads/sfx_sources/` and can be re-fetched from the URLs below.

## Sources (199 files)

| Source | Used by |
|---|---|
| BigSoundBank #0005 "Nail and Hammer #1" (CC0) - https://bigsoundbank.com/x-s0005.html | HammerTonk, NailHome |
| BigSoundBank #0006 "Nail and hammer #2" (CC0) - https://bigsoundbank.com/x-s0006.html | HammerTonk |
| BigSoundBank #0013 "Cloth" (CC0) - https://bigsoundbank.com/x-s0013.html | ClothRustle |
| BigSoundBank #0018 "Torn Paper #1" (CC0) - https://bigsoundbank.com/x-s0018.html | Scratch |
| BigSoundBank #0028 "Bell bike #1" (CC0) - https://bigsoundbank.com/x-s0028.html | RaidAlert, ReadyPing |
| BigSoundBank #0033 "Flush #1" (CC0) - https://bigsoundbank.com/x-s0033.html | ToiletFlush |
| BigSoundBank #0039 "Window" (CC0) - https://bigsoundbank.com/x-s0039.html | LatchClank |
| BigSoundBank #0044 "Short spray" (CC0) - https://bigsoundbank.com/x-s0044.html | SprayPssht |
| BigSoundBank #0103 "Door Slamming #1" (CC0) - https://bigsoundbank.com/x-s0103.html | ClosetSlam, ClosetThump |
| BigSoundBank #0105 "Punch #1" (CC0) - https://bigsoundbank.com/x-s0105.html | BootWhack |
| BigSoundBank #0141 "Flush #2" (CC0) - https://bigsoundbank.com/x-s0141.html | ToiletFlush |
| BigSoundBank #0150 "Water bubbles" (CC0) - https://bigsoundbank.com/x-s0150.html | Bubbles |
| BigSoundBank #0165 "Man Footsteps on the Wooden Floor" (CC0) - https://bigsoundbank.com/x-s0165.html | Step |
| BigSoundBank #0185 "Rat nibbling" (CC0) - https://bigsoundbank.com/x-s0185.html | Chew |
| BigSoundBank #0223 "Door Slamming #2" (CC0) - https://bigsoundbank.com/x-s0223.html | ClosetSlam, ClosetThump, DoorSlam |
| BigSoundBank #0275 "Bell Bike #2" (CC0) - https://bigsoundbank.com/x-s0275.html | ReadyPing, SpeedBoost |
| BigSoundBank #0292 "Small Bell #1" (CC0) - https://bigsoundbank.com/x-s0292.html | BannerDing |
| BigSoundBank #0297 "Adhesive tape #1" (CC0) - https://bigsoundbank.com/x-s0297.html | Tape |
| BigSoundBank #0298 "Adhesive tape #2" (CC0) - https://bigsoundbank.com/x-s0298.html | Tape |
| BigSoundBank #0299 "Adhesive tape #3" (CC0) - https://bigsoundbank.com/x-s0299.html | Tape |
| BigSoundBank #0321 "Switch #5" (CC0) - https://bigsoundbank.com/x-s0321.html | HornPress |
| BigSoundBank #0325 "Water gun #2" (CC0) - https://bigsoundbank.com/x-s0325.html | SprayPssht |
| BigSoundBank #0371 "Rattle (toy)" (CC0) - https://bigsoundbank.com/x-s0371.html | ShakePump |
| BigSoundBank #0373 "feet (slipper on floor)" (CC0) - https://bigsoundbank.com/x-s0373.html | CatPaws |
| BigSoundBank #0379 "Aluminum lid 20 cm" (CC0) - https://bigsoundbank.com/x-s0379.html | LidSlam |
| BigSoundBank #0423 "Washing machine" (CC0) - https://bigsoundbank.com/x-s0423.html | WasherSpin |
| BigSoundBank #0444 "Punch #2" (CC0) - https://bigsoundbank.com/x-s0444.html | BootThwack, BootWhack |
| BigSoundBank #0446 "Freezer closure" (CC0) - https://bigsoundbank.com/x-s0446.html | FridgePop |
| BigSoundBank #0459 "Mouse screams" (CC0) - https://bigsoundbank.com/x-s0459.html | MouseSqueak |
| BigSoundBank #0462 "Bubble wrap: Breakouts" (CC0) - https://bigsoundbank.com/x-s0462.html | Pop |
| BigSoundBank #0476 "Flight of a pigeon" (CC0) - https://bigsoundbank.com/x-s0476.html | WingFlap |
| BigSoundBank #0491 "Big broth in a pot" (CC0) - https://bigsoundbank.com/x-s0491.html | Bubbles |
| BigSoundBank #0494 "Little Meow of a Cat #1" (CC0) - https://bigsoundbank.com/x-s0494.html | CatYowl |
| BigSoundBank #0495 "Steps in the Mud" (CC0) - https://bigsoundbank.com/x-s0495.html | GlueSquelch, PaintSplat, Splat |
| BigSoundBank #0528 "Paintball: Shots" (CC0) - https://bigsoundbank.com/x-s0528.html | BazookaThump, NetLaunch |
| BigSoundBank #0582 "Four dice on wooden table" (CC0) - https://bigsoundbank.com/x-s0582.html | MouseScurry |
| BigSoundBank #0597 "Slaps" (CC0) - https://bigsoundbank.com/x-s0597.html | BootWhack, StickSlap, WallpaperSlap |
| BigSoundBank #0613 "Pen click" (CC0) - https://bigsoundbank.com/x-s0613.html | MouseScurry, SprayClick, UiClick, UiHover |
| BigSoundBank #0623 "Stir concrete with a trowel" (CC0) - https://bigsoundbank.com/x-s0623.html | PuttySmear |
| BigSoundBank #0629 "Velcro tape" (CC0) - https://bigsoundbank.com/x-s0629.html | Scratch |
| BigSoundBank #0633 "Metal Slinky" (CC0) - https://bigsoundbank.com/x-s0633.html | BootWindup |
| BigSoundBank #0658 "Cat complaining" (CC0) - https://bigsoundbank.com/x-s0658.html | CatHiss |
| BigSoundBank #0778 "Sponge and foam" (CC0) - https://bigsoundbank.com/x-s0778.html | GlueSquelch, MopSlosh, RollerSquelch |
| BigSoundBank #0806 "Punch #3" (CC0) - https://bigsoundbank.com/x-s0806.html | BootThwack, Stamp |
| BigSoundBank #0809 "Door of a washing machine clothes" (CC0) - https://bigsoundbank.com/x-s0809.html | WasherDoor |
| BigSoundBank #0817 "Two Cats Fighting" (CC0) - https://bigsoundbank.com/x-s0817.html | CatHiss, ShakeWarble |
| BigSoundBank #0840 "Flight of a Pigeon" (CC0) - https://bigsoundbank.com/x-s0840.html | WingFlap |
| BigSoundBank #0841 "Pigeons fighting" (CC0) - https://bigsoundbank.com/x-s0841.html | PigeonCoo, PigeonSquawk |
| BigSoundBank #0879 "Squeaker toy #2" (CC0) - https://bigsoundbank.com/x-s0879.html | MalletSqueak |
| BigSoundBank #0903 "Meow" (CC0) - https://bigsoundbank.com/x-s0903.html | ShakeWarble |
| BigSoundBank #0995 "Wooden stick on bars" (CC0) - https://bigsoundbank.com/x-s0995.html | StickSlap |
| BigSoundBank #1017 "Plastic Whistle #1" (CC0) - https://bigsoundbank.com/x-s1017.html | SlideWhistle |
| BigSoundBank #1074 "Bubbles Burst" (CC0) - https://bigsoundbank.com/x-s1074.html | Bubbles, ChimeComplete, Pop |
| BigSoundBank #1084 "Shot of shovel" (CC0) - https://bigsoundbank.com/x-s1084.html | BazookaThump |
| BigSoundBank #1092 "Electric circuit breaker" (CC0) - https://bigsoundbank.com/x-s1092.html | FuseDown |
| BigSoundBank #1102 "Bell Bike #5" (CC0) - https://bigsoundbank.com/x-s1102.html | RaidAlert |
| BigSoundBank #1104 "Synthetic Coat Rubbed" (CC0) - https://bigsoundbank.com/x-s1104.html | Grab, ShakePump |
| BigSoundBank #1106 "Brush on wood" (CC0) - https://bigsoundbank.com/x-s1106.html | BrushSweep |
| BigSoundBank #1157 "Fridge" (CC0) - https://bigsoundbank.com/x-s1157.html | FridgeHum, LaserHum |
| BigSoundBank #1158 "Fridge door" (CC0) - https://bigsoundbank.com/x-s1158.html | FridgePop |
| BigSoundBank #1173 "Whistling in the mouth" (CC0) - https://bigsoundbank.com/x-s1173.html | NauseaWarble, SlideWhistle |
| BigSoundBank #1234 "Trap" (CC0) - https://bigsoundbank.com/x-s1234.html | TrapSnap |
| BigSoundBank #1235 "Rat swatter #1" (CC0) - https://bigsoundbank.com/x-s1235.html | TrapSnap |
| BigSoundBank #1236 "Rat swatter #2" (CC0) - https://bigsoundbank.com/x-s1236.html | TrapSnap |
| BigSoundBank #1351 "Whistling kettle #1" (CC0) - https://bigsoundbank.com/x-s1351.html | SteamWhistle |
| BigSoundBank #1372 "Tic Tac mechanical alarm clock #1" (CC0) - https://bigsoundbank.com/x-s1372.html | ClockTick |
| BigSoundBank #1373 "Mechanical alarm clock, short ring" (CC0) - https://bigsoundbank.com/x-s1373.html | AlarmRing |
| BigSoundBank #1374 "Mechanical alarm clock, long ring #1" (CC0) - https://bigsoundbank.com/x-s1374.html | AlarmRing |
| BigSoundBank #1398 "Idea #1" (CC0) - https://bigsoundbank.com/x-s1398.html | ChimeComplete, SpeedBoost |
| BigSoundBank #1399 "Idea #2" (CC0) - https://bigsoundbank.com/x-s1399.html | ChimeComplete |
| BigSoundBank #1430 "Eating potato chips #1" (CC0) - https://bigsoundbank.com/x-s1430.html | Chew |
| BigSoundBank #1481 "Little meow of a cat #11" (CC0) - https://bigsoundbank.com/x-s1481.html | CatYowl |
| BigSoundBank #1488 "Drumsticks #1" (CC0) - https://bigsoundbank.com/x-s1488.html | StickSlap |
| BigSoundBank #1517 "Steps on a wooden floor #3" (CC0) - https://bigsoundbank.com/x-s1517.html | Step |
| BigSoundBank #1519 "Splash, Big #1" (CC0) - https://bigsoundbank.com/x-s1519.html | Splash |
| BigSoundBank #1521 "Splash, Big #3" (CC0) - https://bigsoundbank.com/x-s1521.html | Splash |
| BigSoundBank #1529 "Splash, Small #1" (CC0) - https://bigsoundbank.com/x-s1529.html | Splash |
| BigSoundBank #1531 "Splash, small #3" (CC0) - https://bigsoundbank.com/x-s1531.html | PaintSplat, Splat |
| BigSoundBank #1533 "Splash, small #5" (CC0) - https://bigsoundbank.com/x-s1533.html | PaintSplat, Splash, Splat |
| BigSoundBank #1534 "Splash, small #6" (CC0) - https://bigsoundbank.com/x-s1534.html | PaintSplat, Splat |
| BigSoundBank #1539 "Barn lock, unlocking" (CC0) - https://bigsoundbank.com/x-s1539.html | UnlockLatch |
| BigSoundBank #1579 "Mop and bucket Set" (CC0) - https://bigsoundbank.com/x-s1579.html | MopSlosh |
| BigSoundBank #1631 "Microwave Bell" (CC0) - https://bigsoundbank.com/x-s1631.html | WasherDing |
| BigSoundBank #1674 "Winder #1" (CC0) - https://bigsoundbank.com/x-s1674.html | ShiftStart |
| BigSoundBank #1707 "Burp #1" (CC0) - https://bigsoundbank.com/x-s1707.html | Hiccup |
| BigSoundBank #1708 "Burp #2" (CC0) - https://bigsoundbank.com/x-s1708.html | Hiccup |
| BigSoundBank #1710 "Burp #4" (CC0) - https://bigsoundbank.com/x-s1710.html | Hiccup |
| BigSoundBank #1795 "Whoosh #3" (CC0) - https://bigsoundbank.com/x-s1795.html | SpeedBoost, Whoosh |
| BigSoundBank #1796 "Whoosh #4" (CC0) - https://bigsoundbank.com/x-s1796.html | BootWindup, RaidRepelled |
| BigSoundBank #1797 "Whoosh #5" (CC0) - https://bigsoundbank.com/x-s1797.html | MalletSwing, NetLaunch, StickSwish, Whoosh |
| BigSoundBank #1798 "Whoosh #10" (CC0) - https://bigsoundbank.com/x-s1798.html | MalletSwing |
| BigSoundBank #1799 "Whoosh #6" (CC0) - https://bigsoundbank.com/x-s1799.html | StickSwish, Whoosh |
| BigSoundBank #1800 "Whoosh #7" (CC0) - https://bigsoundbank.com/x-s1800.html | MalletSwing |
| BigSoundBank #1801 "Whoosh #8" (CC0) - https://bigsoundbank.com/x-s1801.html | BootWindup, RaidRepelled, SpeedBoost, StickSwish, Whoosh |
| BigSoundBank #1802 "Whoosh #9" (CC0) - https://bigsoundbank.com/x-s1802.html | Whoosh |
| BigSoundBank #1824 "Ratchet tensioner" (CC0) - https://bigsoundbank.com/x-s1824.html | BootWindup |
| BigSoundBank #1830 "Pneumatic horn, double #1" (CC0) - https://bigsoundbank.com/x-s1830.html | HornBlast |
| BigSoundBank #1831 "Pneumatic horn, double #2" (CC0) - https://bigsoundbank.com/x-s1831.html | HornBlast |
| BigSoundBank #1832 "Pneumatic Horn, Double #3" (CC0) - https://bigsoundbank.com/x-s1832.html | HornBlast |
| BigSoundBank #1881 "Cat roar #1" (CC0) - https://bigsoundbank.com/x-s1881.html | CatHiss |
| BigSoundBank #1883 "Cat roar #3" (CC0) - https://bigsoundbank.com/x-s1883.html | CatHiss |
| BigSoundBank #1889 "Meow cat #1" (CC0) - https://bigsoundbank.com/x-s1889.html | CatYowl |
| BigSoundBank #1890 "Meow Cat #2" (CC0) - https://bigsoundbank.com/x-s1890.html | CatYowl |
| BigSoundBank #1891 "Meow cat #3" (CC0) - https://bigsoundbank.com/x-s1891.html | CatYowl |
| BigSoundBank #1892 "Meow cat #4" (CC0) - https://bigsoundbank.com/x-s1892.html | CatYowl |
| BigSoundBank #1895 "Meow cat #7" (CC0) - https://bigsoundbank.com/x-s1895.html | CatYowl |
| BigSoundBank #1898 "Meow Cat #10" (CC0) - https://bigsoundbank.com/x-s1898.html | CatYowl |
| BigSoundBank #1901 "Meow Cat #13" (CC0) - https://bigsoundbank.com/x-s1901.html | ShakeWarble |
| BigSoundBank #1961 "Brush" (CC0) - https://bigsoundbank.com/x-s1961.html | BrushSweep |
| BigSoundBank #1970 "Drumsticks #4" (CC0) - https://bigsoundbank.com/x-s1970.html | StickSlap |
| BigSoundBank #2054 "Ghost on the Flute #1" (CC0) - https://bigsoundbank.com/x-s2054.html | NauseaWarble |
| BigSoundBank #2079 "Chimes "Dream" #1" (CC0) - https://bigsoundbank.com/x-s2079.html | ChandelierJingle, StarTwinkle |
| BigSoundBank #2086 "Chimes "Dream" #8" (CC0) - https://bigsoundbank.com/x-s2086.html | BannerDing, ChandelierJingle, StarTwinkle |
| BigSoundBank #2123 "Ice cubes in a glass #1" (CC0) - https://bigsoundbank.com/x-s2123.html | ProgressTick |
| BigSoundBank #2124 "Ice cubes in a glass #2" (CC0) - https://bigsoundbank.com/x-s2124.html | ProgressTick |
| BigSoundBank #2125 "Ice cubes in a glass #3" (CC0) - https://bigsoundbank.com/x-s2125.html | FrostChime |
| BigSoundBank #2126 "Ice cubes in a glass #4" (CC0) - https://bigsoundbank.com/x-s2126.html | ProgressTick |
| BigSoundBank #2127 "Ice cubes in a glass #5" (CC0) - https://bigsoundbank.com/x-s2127.html | FrostChime |
| BigSoundBank #2128 "Ice cubes in a glass #6" (CC0) - https://bigsoundbank.com/x-s2128.html | FrostChime |
| BigSoundBank #2211 "Pages that turn #4" (CC0) - https://bigsoundbank.com/x-s2211.html | CardFlip |
| BigSoundBank #2212 "Pages that Turn #5" (CC0) - https://bigsoundbank.com/x-s2212.html | CardFlip, Stamp, WallpaperSlap |
| BigSoundBank #2213 "Pages that turn #6" (CC0) - https://bigsoundbank.com/x-s2213.html | CardFlip, Stamp, WallpaperSlap |
| BigSoundBank #2214 "Pages that turn #7" (CC0) - https://bigsoundbank.com/x-s2214.html | CardFlip, Stamp, WallpaperSlap |
| BigSoundBank #2268 "Block #1" (CC0) - https://bigsoundbank.com/x-s2268.html | Bonk, BootWhack, ToiletLid |
| BigSoundBank #2270 "Cartoon "block" #1" (CC0) - https://bigsoundbank.com/x-s2270.html | Bonk, BootWhack, ToiletLid |
| BigSoundBank #2278 "Boing Cartoon #2" (CC0) - https://bigsoundbank.com/x-s2278.html | Boing |
| BigSoundBank #2279 "Boing cartoon #3" (CC0) - https://bigsoundbank.com/x-s2279.html | Boing |
| BigSoundBank #2280 "Boing cartoon #4" (CC0) - https://bigsoundbank.com/x-s2280.html | Boing, PanicBoing |
| BigSoundBank #2282 "Boing cartoon #6" (CC0) - https://bigsoundbank.com/x-s2282.html | Boing |
| BigSoundBank #2283 "Boing cartoon #7" (CC0) - https://bigsoundbank.com/x-s2283.html | PanicBoing |
| BigSoundBank #2284 "Boing Cartoon #8" (CC0) - https://bigsoundbank.com/x-s2284.html | Boing, PanicBoing |
| BigSoundBank #2414 "Keys and lock #1" (CC0) - https://bigsoundbank.com/x-s2414.html | LatchClank |
| BigSoundBank #2416 "Keys and lock #3" (CC0) - https://bigsoundbank.com/x-s2416.html | LatchClank, UnlockLatch |
| BigSoundBank #2452 "Body Fall #1" (CC0) - https://bigsoundbank.com/x-s2452.html | Thud |
| BigSoundBank #2453 "Body Fall #2" (CC0) - https://bigsoundbank.com/x-s2453.html | Splat, Thud |
| BigSoundBank #2454 "Body fall #3" (CC0) - https://bigsoundbank.com/x-s2454.html | Thud |
| BigSoundBank #2455 "Body fall #4" (CC0) - https://bigsoundbank.com/x-s2455.html | Thud |
| BigSoundBank #2460 "Punch #5" (CC0) - https://bigsoundbank.com/x-s2460.html | BootWhack |
| BigSoundBank #2463 "Punch #8" (CC0) - https://bigsoundbank.com/x-s2463.html | BootThwack |
| BigSoundBank #2531 "Counter Bell #3" (CC0) - https://bigsoundbank.com/x-s2531.html | ChimeComplete, RaidRepelled, StageDone, WasherDing |
| BigSoundBank #2533 "Counter Bell #5" (CC0) - https://bigsoundbank.com/x-s2533.html | RaidRepelled, StageDone |
| BigSoundBank #2541 "Oogah horn #2" (CC0) - https://bigsoundbank.com/x-s2541.html | Honk |
| BigSoundBank #2542 "Oogah horn #3" (CC0) - https://bigsoundbank.com/x-s2542.html | Honk |
| BigSoundBank #2656 "Tic Tac Mechanical Alarm Clock #3" (CC0) - https://bigsoundbank.com/x-s2656.html | ClockTick, Tick |
| BigSoundBank #2695 "Carpet vacuum cleaner" (CC0) - https://bigsoundbank.com/x-s2695.html | VacuumHum |
| BigSoundBank #2842 "Typewriter, Key" (CC0) - https://bigsoundbank.com/x-s2842.html | UiClick, UiHover |
| BigSoundBank #2843 "Typewriter, space" (CC0) - https://bigsoundbank.com/x-s2843.html | UiBack |
| BigSoundBank #2844 "Typewriter, Bell #1" (CC0) - https://bigsoundbank.com/x-s2844.html | UiConfirm |
| BigSoundBank #2891 "Flight Bird #1" (CC0) - https://bigsoundbank.com/x-s2891.html | WingFlap |
| BigSoundBank #2956 "Casserole #1" (CC0) - https://bigsoundbank.com/x-s2956.html | LidSlam |
| BigSoundBank #2957 "Casserole #2" (CC0) - https://bigsoundbank.com/x-s2957.html | PotRattle |
| BigSoundBank #2958 "Casserole #3" (CC0) - https://bigsoundbank.com/x-s2958.html | PotRattle |
| BigSoundBank #3061 "Industrial switch #1" (CC0) - https://bigsoundbank.com/x-s3061.html | BreakerClunk, FuseDown |
| BigSoundBank #3062 "Industrial switch #2" (CC0) - https://bigsoundbank.com/x-s3062.html | BreakerClunk, ToiletLid |
| BigSoundBank #3063 "Industrial Switch #3" (CC0) - https://bigsoundbank.com/x-s3063.html | BreakerClunk |
| BigSoundBank #3069 "Shaving foam #1" (CC0) - https://bigsoundbank.com/x-s3069.html | RollerSquelch |
| BigSoundBank #3071 "Shaving foam #3" (CC0) - https://bigsoundbank.com/x-s3071.html | RollerSquelch |
| BigSoundBank #3073 "Shaving foam #5" (CC0) - https://bigsoundbank.com/x-s3073.html | RollerSquelch |
| BigSoundBank #3074 "Shaving foam #6" (CC0) - https://bigsoundbank.com/x-s3074.html | RollerSquelch |
| BigSoundBank #3251 "Burp #7" (CC0) - https://bigsoundbank.com/x-s3251.html | Hiccup |
| BigSoundBank #3331 "Couinement jouet #1 (squeaky toy)" (CC0) - https://bigsoundbank.com/x-s3331.html | MalletSqueak |
| BigSoundBank #3332 "Couinement jouet #2 (squeaky toy)" (CC0) - https://bigsoundbank.com/x-s3332.html | Bonk |
| BigSoundBank #3334 "Couinement jouet #4 (squeaky toy)" (CC0) - https://bigsoundbank.com/x-s3334.html | MalletSqueak |
| BigSoundBank #3335 "Couinement jouet #5 (squeaky toy)" (CC0) - https://bigsoundbank.com/x-s3335.html | Bonk |
| BigSoundBank #3337 "Couinement jouet #7 (squeaky toy)" (CC0) - https://bigsoundbank.com/x-s3337.html | Bonk |
| BigSoundBank #3338 "Couinement jouet #8 (squeaky toy)" (CC0) - https://bigsoundbank.com/x-s3338.html | MalletSqueak |
| BigSoundBank #3442 "Electric strike #1" (CC0) - https://bigsoundbank.com/x-s3442.html | Zap |
| Kenney Music Jingles - Pizzicato jingles/jingles_PIZZI01.ogg (CC0) - https://kenney.nl/assets/music-jingles | Buzzer |
| Kenney Music Jingles - Pizzicato jingles/jingles_PIZZI02.ogg (CC0) - https://kenney.nl/assets/music-jingles | Fanfare, Sting |
| Kenney Music Jingles - Pizzicato jingles/jingles_PIZZI10.ogg (CC0) - https://kenney.nl/assets/music-jingles | ShiftStart |
| Kenney Music Jingles - Pizzicato jingles/jingles_PIZZI14.ogg (CC0) - https://kenney.nl/assets/music-jingles | Buzzer |
| Kenney Music Jingles - Sax jingles/jingles_SAX01.ogg (CC0) - https://kenney.nl/assets/music-jingles | Buzzer |
| Kenney Music Jingles - Sax jingles/jingles_SAX02.ogg (CC0) - https://kenney.nl/assets/music-jingles | Fanfare |
| Kenney Music Jingles - Sax jingles/jingles_SAX10.ogg (CC0) - https://kenney.nl/assets/music-jingles | Sting |
| Kenney Music Jingles - Sax jingles/jingles_SAX14.ogg (CC0) - https://kenney.nl/assets/music-jingles | Buzzer |
| Kenney Music Jingles - Steel jingles/jingles_STEEL02.ogg (CC0) - https://kenney.nl/assets/music-jingles | Fanfare, Sting |
| Kenney Music Jingles - Steel jingles/jingles_STEEL10.ogg (CC0) - https://kenney.nl/assets/music-jingles | ShiftStart, Sting |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Bonk/impactSoft_heavy_000.ogg (CC0) - https://kenney.nl | Bonk |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Bonk/impactSoft_heavy_001.ogg (CC0) - https://kenney.nl | Bonk |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Bonk/impactSoft_heavy_002.ogg (CC0) - https://kenney.nl | Bonk |
| Kenney audio (Impact / Interface / UI / RPG Audio) - ChandelierJingle/impactGlass_light_000.ogg (CC0) - https://kenney.nl | ChandelierJingle |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Grab/cloth1.ogg (CC0) - https://kenney.nl | Grab |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Grab/cloth2.ogg (CC0) - https://kenney.nl | Grab |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NailHome/impactPlank_medium_000.ogg (CC0) - https://kenney.nl | NailHome |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NailHome/impactPlank_medium_001.ogg (CC0) - https://kenney.nl | NailHome |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NailHome/impactPlank_medium_002.ogg (CC0) - https://kenney.nl | NailHome |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NailPop/impactTin_medium_000.ogg (CC0) - https://kenney.nl | NailPop |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NailPop/impactTin_medium_001.ogg (CC0) - https://kenney.nl | NailPop |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NailPop/impactTin_medium_002.ogg (CC0) - https://kenney.nl | NailPop |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NetSnag/cloth3.ogg (CC0) - https://kenney.nl | NetSnag |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NetSnag/clothBelt.ogg (CC0) - https://kenney.nl | NetSnag |
| Kenney audio (Impact / Interface / UI / RPG Audio) - NetSnag/clothBelt2.ogg (CC0) - https://kenney.nl | NetSnag |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Peck/impactWood_light_000.ogg (CC0) - https://kenney.nl | Peck |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Peck/impactWood_light_001.ogg (CC0) - https://kenney.nl | Peck |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Peck/impactWood_light_002.ogg (CC0) - https://kenney.nl | Peck |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Peck/impactWood_light_003.ogg (CC0) - https://kenney.nl | Peck |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Stamp/impactWood_heavy_000.ogg (CC0) - https://kenney.nl | Stamp |
| Kenney audio (Impact / Interface / UI / RPG Audio) - Stamp/impactWood_heavy_001.ogg (CC0) - https://kenney.nl | Stamp |
| Kenney audio (Impact / Interface / UI / RPG Audio) - WallpaperSlap/impactPunch_medium_000.ogg (CC0) - https://kenney.nl | WallpaperSlap |

## Sound -> sources (99 sounds)

- **AlarmRing** (2 takes): bsb:1373, bsb:1374
- **BannerDing** (2 takes): bsb:0292, bsb:2086
- **BazookaThump** (2 takes): bsb:0528, bsb:1084
- **Boing** (5 takes): bsb:2278, bsb:2279, bsb:2280, bsb:2282, bsb:2284
- **Bonk** (3 takes): bsb:2268, bsb:2270, bsb:3332, bsb:3335, bsb:3337, kold:Bonk/impactSoft_heavy_000, kold:Bonk/impactSoft_heavy_001, kold:Bonk/impactSoft_heavy_002
- **BootThwack** (3 takes): bsb:0444, bsb:0806, bsb:2463
- **BootWhack** (3 takes): bsb:0105, bsb:0444, bsb:0597, bsb:2268, bsb:2270, bsb:2460
- **BootWindup** (2 takes): bsb:0633, bsb:1796, bsb:1801, bsb:1824
- **BreakerClunk** (3 takes): bsb:3061, bsb:3062, bsb:3063
- **BrushSweep** (5 takes): bsb:1106, bsb:1961
- **Bubbles** (3 takes): bsb:0150, bsb:0491, bsb:1074
- **Buzzer** (2 takes): kjingle:Pizzicato jingles/jingles_PIZZI01, kjingle:Pizzicato jingles/jingles_PIZZI14, kjingle:Sax jingles/jingles_SAX01, kjingle:Sax jingles/jingles_SAX14
- **CardFlip** (4 takes): bsb:2211, bsb:2212, bsb:2213, bsb:2214
- **CatHiss** (4 takes): bsb:0658, bsb:0817, bsb:1881, bsb:1883
- **CatPaws** (5 takes): bsb:0373
- **CatYowl** (8 takes): bsb:0494, bsb:1481, bsb:1889, bsb:1890, bsb:1891, bsb:1892, bsb:1895, bsb:1898
- **ChandelierJingle** (3 takes): bsb:2079, bsb:2086, kold:ChandelierJingle/impactGlass_light_000
- **Chew** (4 takes): bsb:0185, bsb:1430
- **ChimeComplete** (2 takes): bsb:1074, bsb:1398, bsb:1399, bsb:2531
- **ClockTick** (3 takes): bsb:1372, bsb:2656
- **ClosetSlam** (2 takes): bsb:0103, bsb:0223
- **ClosetThump** (3 takes): bsb:0103, bsb:0223
- **ClothRustle** (3 takes): bsb:0013
- **DoorSlam** (3 takes): bsb:0223
- **Fanfare** (2 takes): kjingle:Pizzicato jingles/jingles_PIZZI02, kjingle:Sax jingles/jingles_SAX02, kjingle:Steel jingles/jingles_STEEL02
- **FridgeHum** (1 takes): bsb:1157
- **FridgePop** (4 takes): bsb:0446, bsb:1158
- **FrostChime** (3 takes): bsb:2125, bsb:2127, bsb:2128
- **FuseDown** (1 takes): bsb:1092, bsb:3061
- **GlueSquelch** (3 takes): bsb:0495, bsb:0778
- **Grab** (3 takes): bsb:1104, kold:Grab/cloth1, kold:Grab/cloth2
- **HammerTonk** (4 takes): bsb:0005, bsb:0006
- **Hiccup** (4 takes): bsb:1707, bsb:1708, bsb:1710, bsb:3251
- **Honk** (2 takes): bsb:2541, bsb:2542
- **HornBlast** (3 takes): bsb:1830, bsb:1831, bsb:1832
- **HornPress** (2 takes): bsb:0321
- **LaserHum** (1 takes): bsb:1157
- **LatchClank** (4 takes): bsb:0039, bsb:2414, bsb:2416
- **LidSlam** (4 takes): bsb:0379, bsb:2956
- **MalletSqueak** (4 takes): bsb:0879, bsb:3331, bsb:3334, bsb:3338
- **MalletSwing** (3 takes): bsb:1797, bsb:1798, bsb:1800
- **MopSlosh** (4 takes): bsb:0778, bsb:1579
- **MouseScurry** (4 takes): bsb:0582, bsb:0613
- **MouseSqueak** (5 takes): bsb:0459
- **NailHome** (3 takes): bsb:0005, kold:NailHome/impactPlank_medium_000, kold:NailHome/impactPlank_medium_001, kold:NailHome/impactPlank_medium_002
- **NailPop** (3 takes): kold:NailPop/impactTin_medium_000, kold:NailPop/impactTin_medium_001, kold:NailPop/impactTin_medium_002
- **NauseaWarble** (3 takes): bsb:1173, bsb:2054
- **NetLaunch** (1 takes): bsb:0528, bsb:1797
- **NetSnag** (3 takes): kold:NetSnag/cloth3, kold:NetSnag/clothBelt, kold:NetSnag/clothBelt2
- **PaintSplat** (4 takes): bsb:0495, bsb:1531, bsb:1533, bsb:1534
- **PanicBoing** (3 takes): bsb:2280, bsb:2283, bsb:2284
- **Peck** (4 takes): kold:Peck/impactWood_light_000, kold:Peck/impactWood_light_001, kold:Peck/impactWood_light_002, kold:Peck/impactWood_light_003
- **PigeonCoo** (3 takes): bsb:0841
- **PigeonSquawk** (4 takes): bsb:0841
- **Pop** (4 takes): bsb:0462, bsb:1074
- **PotRattle** (2 takes): bsb:2957, bsb:2958
- **ProgressTick** (3 takes): bsb:2123, bsb:2124, bsb:2126
- **PuttySmear** (3 takes): bsb:0623
- **RaidAlert** (2 takes): bsb:0028, bsb:1102
- **RaidRepelled** (2 takes): bsb:1796, bsb:1801, bsb:2531, bsb:2533
- **ReadyPing** (2 takes): bsb:0028, bsb:0275
- **RollerSquelch** (5 takes): bsb:0778, bsb:3069, bsb:3071, bsb:3073, bsb:3074
- **Scratch** (5 takes): bsb:0018, bsb:0629
- **ShakePump** (3 takes): bsb:0371, bsb:1104
- **ShakeWarble** (3 takes): bsb:0817, bsb:0903, bsb:1901
- **ShiftStart** (2 takes): bsb:1674, kjingle:Pizzicato jingles/jingles_PIZZI10, kjingle:Steel jingles/jingles_STEEL10
- **SlideWhistle** (3 takes): bsb:1017, bsb:1173
- **SpeedBoost** (2 takes): bsb:0275, bsb:1398, bsb:1795, bsb:1801
- **Splash** (4 takes): bsb:1519, bsb:1521, bsb:1529, bsb:1533
- **Splat** (3 takes): bsb:0495, bsb:1531, bsb:1533, bsb:1534, bsb:2453
- **SprayClick** (2 takes): bsb:0613
- **SprayPssht** (4 takes): bsb:0044, bsb:0325
- **StageDone** (2 takes): bsb:2531, bsb:2533
- **Stamp** (3 takes): bsb:0806, bsb:2212, bsb:2213, bsb:2214, kold:Stamp/impactWood_heavy_000, kold:Stamp/impactWood_heavy_001
- **StarTwinkle** (2 takes): bsb:2079, bsb:2086
- **SteamWhistle** (2 takes): bsb:1351
- **Step** (6 takes): bsb:0165, bsb:1517
- **StickSlap** (3 takes): bsb:0597, bsb:0995, bsb:1488, bsb:1970
- **StickSwish** (3 takes): bsb:1797, bsb:1799, bsb:1801
- **Sting** (2 takes): kjingle:Pizzicato jingles/jingles_PIZZI02, kjingle:Sax jingles/jingles_SAX10, kjingle:Steel jingles/jingles_STEEL02, kjingle:Steel jingles/jingles_STEEL10
- **Tape** (3 takes): bsb:0297, bsb:0298, bsb:0299
- **Thud** (4 takes): bsb:2452, bsb:2453, bsb:2454, bsb:2455
- **Tick** (2 takes): bsb:2656
- **ToiletFlush** (2 takes): bsb:0033, bsb:0141
- **ToiletLid** (2 takes): bsb:2268, bsb:2270, bsb:3062
- **TrapSnap** (3 takes): bsb:1234, bsb:1235, bsb:1236
- **UiBack** (2 takes): bsb:2843
- **UiClick** (3 takes): bsb:0613, bsb:2842
- **UiConfirm** (2 takes): bsb:2844
- **UiHover** (3 takes): bsb:0613, bsb:2842
- **UnlockLatch** (2 takes): bsb:1539, bsb:2416
- **VacuumHum** (1 takes): bsb:2695
- **WallpaperSlap** (3 takes): bsb:0597, bsb:2212, bsb:2213, bsb:2214, kold:WallpaperSlap/impactPunch_medium_000
- **WasherDing** (2 takes): bsb:1631, bsb:2531
- **WasherDoor** (3 takes): bsb:0809
- **WasherSpin** (1 takes): bsb:0423
- **Whoosh** (5 takes): bsb:1795, bsb:1797, bsb:1799, bsb:1801, bsb:1802
- **WingFlap** (4 takes): bsb:0476, bsb:0840, bsb:2891
- **Zap** (1 takes): bsb:3442

Non-CC0 sources: none
