using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Single source of truth for every tuning number. Inspector defaults == spec values; the builder
    /// writes Assets/Data/GameBalanceConfig.asset with exactly these defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "60s of Fun/Game Balance Config", fileName = "GameBalanceConfig")]
    public class GameBalanceConfig : ScriptableObject
    {
        [Header("Match")]
        public float roundDuration = 60f;
        [Range(0, 1)] public float passThreshold = 0.75f;
        public int roundsPerShift = 4;
        public int preRenovatedZones = 3;            // 3/15 = 20% fresh at 0:00
        public float draftSeconds = 12f;
        public float roundResultsSeconds = 4f;
        public float onboardingSeconds = 3f;

        [Header("Renovation")]
        public float zoneRenovateSeconds = 2.2f;
        public float spotFixMultiplier = 2.2f;
        public float tarFixTimeMultiplier = 1.5f;
        public float supplyChewSpeedMultiplier = 0.5f;
        public float supplyTapeHoldSeconds = 1.2f;
        public float turboRollerSpeedBonus = 0.45f;
        public float inTheZoneBonus = 0.25f;
        public float inTheZoneSeconds = 4f;
        public float bazookaShotProgress = 0.36f;    // overall zone fraction per blast (= 60% of a stage on 2-stage zones)
        public float bazookaRadius = 2.4f;
        public float bazookaKickback = 9f;
        public float bazookaCooldown = 0.55f;

        [Header("Multi-stage work (v3)")]
        public float wallpaperBaseSeconds = 1.4f;    // roll the base coat over a whole wall
        public float wallpaperHangSeconds = 1.7f;    // hang all wallpaper strips
        public float wallPaintSeconds = 1.7f;        // paint a whole wall (after the cracks)
        public float floorVarnishSeconds = 1.4f;     // varnish a floor section (after the nails)
        public float tileMopSeconds = 1.9f;          // mop a tile section
        public float puttySeconds = 0.3f;            // hold time per crack
        public int nailHits = 2;                     // hammer strikes per nail
        public float hammerCooldown = 0.16f;
        public float floorReach = 5.2f;              // floors can be worked from further away than walls
        [Header("Simple work (v6): one hold-LMB stage per surface, no nails / cracks")]
        public bool simpleWork = true;
        public float simpleWallSeconds = 2.6f;       // paint or wallpaper a whole wall
        public float simpleFloorSeconds = 2.3f;      // varnish / mop a floor section

        [Header("Raids (v5): telegraphed")]
        public float raidIntervalSeconds = 20f;      // legacy (v5 single-raid cadence); the chaos director uses the values below
        public float firstRaidDelay = 4f;
        public float raidWarningSeconds = 2.2f;      // "CAT RAID -> KITCHEN!" before it starts
        public float raidDurationSeconds = 9f;       // active raid time (paused while the raider is stunned / held)

        [Header("Chaos director (v6): escalating, varied, fair")]
        public float chaosIntervalStart = 11f;       // gap between raids at 0:00 (x difficulty: chill 1.2, nightmare 0.8)
        public float chaosIntervalEnd = 6f;          // ...shrinking to this by the bell
        public float chaosRushAfterSeconds = 22f;    // from here two raids may overlap
        public float finalRushAtRemaining = 18f;     // FINAL RUSH: up to all three pests
        public float chaosBreatherSeconds = 2.5f;    // repelling a raid pushes the next one back
        public bool chaosVariants = true;            // DOUBLE TROUBLE / SNEAK / TURBO / FRENZY
        public bool chaosRubberBand = true;          // ease off when the Painter is behind the 75% curve
        [Tooltip("Asset migration marker (builder upgrades older assets).")]
        public int configVersion;

        [Header("Punishment gadgets")]
        public float malletCooldown = 0.9f;
        public float malletStunSeconds = 3.5f;
        public float malletRange = 2.6f;
        public float hornCooldown = 7f;
        public float hornRadius = 7.5f;
        public float hornScareSeconds = 3f;
        public float netCooldown = 4.5f;
        public float netStickSeconds = 4.5f;
        public float netSpeed = 15f;
        public float laserBatterySeconds = 5f;
        public float laserRechargePerSecond = 0.6f;

        [Header("v7 Heavy Work Boot")]
        public float bootCooldown = 4.5f;
        public float bootRange = 2.6f;
        public float bootLaunchSpeedMin = 14f;
        public float bootLaunchSpeedMax = 18f;
        public float bootLift = 4.2f;
        public float bootStunSeconds = 5.5f;
        public int bootRicochets = 1;                // Pinball Chaos raises this
        public int pinballRicochets = 4;
        [Range(0, 1)] public float bootRestitution = 0.5f;
        public float springSoleCooldownMul = 0.7f;   // Spring-Loaded Sole: -30% cooldown
        public float springSoleLaunchMul = 1.15f;

        [Header("v7 Shake, nausea, dunk boost")]
        public float shakeSnatchSeconds = 0.14f;
        public float shakeSeconds = 0.95f;
        public float nauseaSeconds = 5.5f;
        public float dunkBoostSeconds = 3f;
        public float dunkBoostMultiplier = 1.25f;
        public float megaSquashBoostBonus = 0.15f;   // Mega-Squash: extra speed when dunking a bonked pest
        public float megaSquashRadius = 2.2f;        // Mega-Squash: mallet shockwave stuns neighbours
        public float dunkBoostFov = 5f;
        public float earRingerDizzyMultiplier = 1.7f;
        public float hornPanicLeap = 0.8f;
        public float malletPancakeSeconds = 0.25f;

        [Header("Pest Sabotage")]
        public float sabotageRateMin = 0.08f;
        public float sabotageRateMax = 0.10f;
        public float catSpeed = 5.2f;
        public float mouseSpeed = 4.4f;
        public float birdSpeed = 4.0f;
        public float parkourCatSpeedBonus = 0.35f;
        public float explosivePigeonRadiusMultiplier = 2.2f;
        public int decoyMiceCount = 2;

        [Header("Counter-Control")]
        public float waterWetStunSeconds = 4.5f;
        public float windowLatchSeconds = 0.35f;
        public float windowBlockSeconds = 5f;
        public float mousetrapClampSeconds = 5.5f;
        public int mousetrapCount = 3;
        public float swatStunSeconds = 4.5f;

        [Header("Grab & Disposal")]
        public float grabHoldMaxSeconds = 4f;
        public float scruffShakeSeconds = 0.7f;
        public float scruffKoSeconds = 8f;
        public float puntKoSeconds = 11f;
        public float applianceKoSeconds = 12f;
        public float chandelierKoSeconds = 10f;
        public float stuffSeconds = 0.45f;
        public float comboWindowSeconds = 9f;
        public float puntHitstopSeconds = 0.06f;

        [Header("Emergent Mess")]
        public float paintCoatSeconds = 5f;
        public float paintCoatAssist = 0.08f;
        public float gluePuddleLifetime = 12f;
        public float glueStickSeconds = 3.5f;
        public float gorillaGlueStickSeconds = 4.5f;
        public float gorillaGlueRadiusMultiplier = 1.6f;
        public float glueRadius = 0.75f;
        [Range(0, 1)] public float gluePainterSlow = 0.6f;

        [Header("Painter")]
        public float painterWalkSpeed = 5f;
        public float painterSprintSpeed = 7.6f;
        public float sprintFovKick = 6f;
        public float varnishSprintBonus = 0.3f;

        [Header("Blackout")]
        public float blackoutSeconds = 15f;
        public float blackoutTriggerAtRemaining = 35f;

        [Header("Difficulty (sabotage x, pest speed x, play rotation seconds)")]
        public Vector3 chill = new Vector3(0.75f, 0.85f, 9f);
        public Vector3 chaotic = new Vector3(1f, 1f, 7.5f);
        public Vector3 nightmare = new Vector3(1.3f, 1.12f, 6f);

        public Vector3 Difficulty(DifficultyPreset p) => p == DifficultyPreset.Chill ? chill : p == DifficultyPreset.Nightmare ? nightmare : chaotic;

        public float BaseRenovateRate => 1f / Mathf.Max(0.1f, zoneRenovateSeconds);

        static GameBalanceConfig _fallback;
        public static GameBalanceConfig Fallback
        {
            get
            {
                if (_fallback == null) { _fallback = CreateInstance<GameBalanceConfig>(); _fallback.name = "GameBalanceConfig (runtime defaults)"; }
                return _fallback;
            }
        }
    }
}
