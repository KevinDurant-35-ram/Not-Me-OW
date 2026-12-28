using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Every number of the Cats mode. Asset: Assets/Data/Cats/CatsConfig.asset (round length and work speed live in CatsBalance).</summary>
    [CreateAssetMenu(menuName = "60s of Fun/Cats Config")]
    public class CatsConfig : ScriptableObject
    {
        [Header("Cat: running")]
        public float runSpeed = 6.6f;
        public float accel = 46f, airAccel = 18f, driftAccel = 17f;
        public float jumpHeight = 1.25f, gravity = 22f;
        public float zoomMultiplier = 1.28f, zoomSeconds = 2.5f;
        [Header("Cat: paws")]
        [Tooltip("Damaged area = metres run along the wall x this width.")]
        public float clawSwath = 0.62f;
        [Tooltip("Standing still damages like running at this speed (m/s).")]
        public float standingScratchSpeed = 2.6f;
        [Tooltip("Walls: every torn metre of wallpaper counts this many times towards the shared bar.")]
        public float wallScratchMultiplier = 2f;
        [Tooltip("A cat playing alone tears walls this much faster on top of that: nobody else distracts the painter.")]
        public float soloScratchMultiplier = 1.5f;
        public float floorScratchMultiplier = 0.6f;
        [Tooltip("Zoomies come from pranks, thefts, rescues and escapes, and make the claws this much stronger.")]
        public float zoomClaws = 1.6f;
        [Tooltip("Paper comes off only this far from the paw, metres along the wall or the floor. When it is gone, the cat has to walk on.")]
        public float clawReach = 0.9f;
        [Tooltip("A press for a thing counts this long before the thing is in reach, seconds; and things are caught this much further away than their own reach, metres.")]
        public float useEarly = 0.25f, useWider = 0.18f;
        public float rescueSeconds = 1.5f;
        public float meowCooldown = 1.1f;
        public float dirtyPawSeconds = 5f;
        public float lootMaxSeconds = 12f;
        public float throwRange = 9f;
        [Header("Painter: body")]
        public float walkSpeed = 4.3f;
        public float chaseSpeed = 5.7f, angerSpeedBonus = 0.5f, carrySpeed = 4.4f, darkSpeed = 2.1f;
        public float grabRange = 1.05f, grabHitRange = 1.35f, grabWindup = 0.45f;
        [Tooltip("Claws in the wall hold the cat in place: the painter's reach grows by this factor while it scratches.")]
        public float clawsStuckReach = 1.7f;
        public float reachUpSeconds = 1.1f, reachHeight = 1.5f;
        public float sprayRange = 4.6f, sprayCooldown = 4f;
        [Tooltip("While he hums he only notices crimes this close.")]
        public float hummingSight = 3f;
        [Tooltip("A cat safely locked up cheers him up: he works this much faster for a while.")]
        public float secondWind = 1.8f, secondWindSeconds = 6f;
        [Tooltip("He admires every n-th finished surface.")]
        public int admireEvery = 2;
        public float admireSeconds = 1.3f;
        public float maxChaseSeconds = 11f, maxCarrySeconds = 3f;
        [Header("Painter: senses")]
        public float sightRange = 8f;
        public float sightAngle = 115f, darkSightRange = 1.8f, detectSeconds = 0.3f, loseSightSeconds = 1.8f;
        public float hearScratch = 6.5f, hearKnock = 9f, hearMeow = 9.5f, hearDoor = 20f, wallMuffle = 0.65f;
        [Tooltip("After a false alarm he waves noises away for this long.")]
        public float falseAlarmCalm = 3.5f;
        public float blameRadius = 4.5f, guiltSeconds = 5f;
        [Header("Painter: humiliated")]
        public float glueSeconds = 2.6f;
        public float slipSeconds = 2.2f, bucketSeconds = 3.8f, bonkSeconds = 2.1f, gagImmunity = 7f;
        [Header("Painter: temper")]
        [Tooltip("Every ruined square metre leaves this much anger that never cools down this shift (1 = visibly angry).")]
        public float grudgePerMetre = 0.03f;
        [Tooltip("Seconds between looks over the shoulder while he works.")]
        public float glanceEvery = 7f;
        public float hurlCooldown = 6f, hurlSpeed = 9f, diveCooldown = 8f;
        [Header("Round")]
        public int startCleanZones = 5;
        public float blackoutSeconds = 14f;
        public int pranksPerShift = 3;
        [Header("Debatable ideas (switch off to compare)")]
        public bool blameNearest = true;
        public bool zoomies = true, dirtyPaws = true, rollerTheft = true;
        [Tooltip("Small things on shelves can be knocked over, and knock each other over (ToyProp). Read when a shift starts.")]
        public bool chains = false;
        [Header("Stage 1: the angry painter (mischief off = the game as it was)")]
        [Tooltip("Rage window after a prank, four steps of anger, his memory, the cat on the paper, the doorbell, the pink paint.")]
        public bool mischief = true;
        [Tooltip("After a successful prank everybody's claws are this strong, for so long. Never multiplied with zoomies. The paw reaches this much further, metres (all in all under 1.5).")]
        public float rageClaws = 3f, rageSeconds = 5f, rageReach = 0.25f;
        [Tooltip("With mischief on he sticks to glue and walks under a bucket this long the first time, half of it the second time.")]
        public float rageGlueSeconds = 6f, rageBucketSeconds = 6f;
        [Tooltip("Honest eyes do not work this close to a hole this fresh; and after being fooled he is deaf for so long.")]
        public float freshHoleMetres = 3f, freshHoleSeconds = 8f, fooledDeaf = 1.5f;
        [Tooltip("The cat on the wallpaper: how near his work, how long since its last crime, how long he pets it.")]
        public float loafMetres = 1.35f, loafCleanSeconds = 3f, loafSeconds = 6f;
        [Tooltip("The doorbell: his speed on the way to the door, and where it hangs (level coordinates).")]
        public float bellRun = 5.4f; public Vector3 bellAt = new Vector3(-8.2f, 0f, -2.38f);
        [Tooltip("The pink paint: seconds of scrubbing, square metres the wall loses.")]
        public float pinkSeconds = 6f, pinkRuin = 2.2f;
        public float breakSeconds = 8f;
        [Tooltip("Pranks keep him busy for most of a shift: in between he works this much faster.")]
        public float mischiefWork = 1.3f;
        [Header("Stage 4: the big three (needs mischief)")]
        [Tooltip("Mum on the phone, the fan and his sheets, the ladder on wheels. With the house on: from this shift on (0 = the first).")]
        public bool big = true; public int bigFrom = 3;
        [Tooltip("How long mum talks; how long the sheets keep him; how fast one cat rolls the ladder, m/s; how long he stays up waiting for that, and seconds between his climbs; height of the step he stands on.")]
        public float phoneSeconds = 9f, fanSeconds = 10f, ladderSpeed = 1.3f, ladderWait = 9f, ladderEvery = 24f, ladderFirst = 12f, ladderStep = 0.86f;
        [Tooltip("Level coordinates: the fan, his stack of sheets, both ends of the ladder's way.")]
        public Vector3 fanAt = new Vector3(-4.25f, 0.002f, 0.75f), stackAt = new Vector3(-5.6f, 0.002f, 1.55f), ladderFrom = new Vector3(7.3f, 0.002f, -1.40f), ladderTo = new Vector3(-3.4f, 0.002f, -1.40f);
        [Header("Stage 8: the small ways to drive him mad (needs mischief)")]
        [Tooltip("Thirteen teases and the rope of his nerves. From which shift of the story each of them is there, in the order of the enum Micro (0 = the first).")]
        public bool micro = true; public int[] microFrom = { 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 3, 3, 3 };
        [Tooltip("Threads in the rope; seconds in which another tease makes a series, in which he forgets the last one, in which a thread grows back; the window of strong claws when it bursts.")]
        public int microThreads = 5; public float microChain = 9f, microForget = 22f, microHeal = 15f, microRage = 3.5f;
        [Tooltip("How long he admires a wall, so that there is time for one scratch; how long he carries a cat on his hat; its seat over the head bone; seconds between his pictures.")]
        public float microAdmire = 2f, riderSeconds = 6f, riderHeight = 0.42f, photoEvery = 40f;
        [Tooltip("Further away than this many metres of path he does not walk to the tea, the radio or the bubble wrap: the shift is short.")]
        public float microFar = 13f;
        [Tooltip("The teases take time from him: in between he works this much faster.")]
        public float microWork = 1.25f;
        [Tooltip("Wishes for his tea, his radio, the box and the bubble wrap (level coordinates; the nearest free floor is taken). Where the rope hangs on the screen.")]
        public Vector3 teaAt = new Vector3(4.0f, 0.002f, 3.3f), radioAt = new Vector3(-3.6f, 0.002f, 2.9f), cartonAt = new Vector3(6.2f, 0.002f, 0.6f), wrapAt = new Vector3(-0.4f, 0.002f, 1.0f); public Vector2 ropeAt = new Vector2(330f, -40f);
        [Header("Stage 3: revenge and paw prints (needs mischief)")]
        [Tooltip("Once a shift, boiling, with a cat in his hands: the bathroom behind plastic film, or socks. With the house on: from this shift on (0 = the first). Twelve wet paws are a prank of their own.")]
        public bool revenge = true; public int revengeFrom = 2;
        [Tooltip("The bathroom doorway (floor level, middle); further away than this many metres of path it is socks instead.")]
        public Vector3 filmAt = new Vector3(4.4f, 3.052f, -2.4f); public float revengeFar = 12f;
        [Tooltip("Seconds of clawing from inside, for a friend from outside, and when the film gives up by itself. Seconds of running that shake all four socks off. Prints that make a trail.")]
        public float stareSeconds = 2.6f, stareMetres = 9f, filmAlone = 3f, filmFriend = 1.5f, filmLasts = 8f, sockSeconds = 5f; public int trailSteps = 12;
        [Tooltip("Where a stolen roller can be tied with elastic (x, y, z of the point on the railing; w = which way the floor lies, degrees).")]
        public Vector4[] elasticAt = { new Vector4(0.80f, 3.50f, 0.58f, 180f), new Vector4(-0.50f, 0.62f, -2.30f, 0f) };
        [Header("Stage 5: the story (needs the house)")]
        [Tooltip("The intro at the first start, notes on the door, evenings with the van, his first revenge, the finale and the last screen. Off = the simple evening of stage 2.")]
        public bool story = true;
        [Tooltip("Seconds between two remarks of his while he works.")]
        public Vector2 storyTalk = new Vector2(15f, 24f);
        [Header("Stage 6: polish")]
        [Tooltip("The angrier he is, the louder the hunt plays under the tune. Off = the music only knows calm, searching and chasing.")]
        public bool angerMusic = true;
        [Tooltip("How loud the hunt is on his four steps of anger, 0..1. A chase and a search go over it.")]
        public float[] angerHunt = { 0f, 0.25f, 0.45f, 0.65f };
        [Tooltip("The first shift teaches the game itself and there is no separate lesson (Coach/CatsGuide). Off = the practice round as before.")]
        public bool shiftLesson = true;
        [Tooltip("The lesson ends with a look at the attic: what the stolen things are for.")]
        public bool lessonAttic = true;
        [Header("Stage 2: the cats' house (house off = single shifts as before)")]
        [Tooltip("Five shifts, a thing of the painter's in each; carried to the attic it becomes a part of the cats' house.")]
        public bool house = true;
        [Tooltip("Length of the shifts one to five, and of a shift after the story. The first has no clock until the roll is home.")]
        public float[] houseSeconds = { 90f, 90f, 90f, 90f, 120f, 90f };
        [Tooltip("First shift: his rate of work; seconds left once the roll is home; and when the clock starts by itself.")]
        public float houseFirst = 0.7f, houseBell = 30f, houseLate = 150f;
        [Tooltip("A cat runs at this share of its speed with a roll, a hat, the roller, a bucket, a lamp.")]
        public float[] housePace = { 0.78f, 1f, 0.93f, 0.76f, 0.76f };
        [Tooltip("Without his hat, roller or bucket he works at this rate; without his lamp he sees cats only this near; for a new roll he is away so long.")]
        public float houseSlow = 0.6f, houseSight = 3.5f, houseErrand = 10f;
        [Tooltip("The house in the attic (level coordinates), how near counts as home, and how far the dragging is heard.")]
        public Vector3 houseAt = new Vector3(2.85f, 3.052f, 2.85f); public float houseYaw = 0f, houseReach = 1.15f, houseHeard = 4.5f;
        [Tooltip("Where the things stand at the start: roll, (hat), (roller), bucket, lamp.")]
        public Vector3[] houseThings = { new Vector3(-6.7f, 0.002f, 1.7f), Vector3.zero, Vector3.zero, new Vector3(4.6f, 0.002f, 1.9f), new Vector3(-1.5f, 0.002f, 1.9f) };

        static CatsConfig fallback;
        public static CatsConfig I => CatsRound.Instance != null && CatsRound.Instance.config != null ? CatsRound.Instance.config
                                    : fallback != null ? fallback : (fallback = CreateInstance<CatsConfig>());
    }
}
