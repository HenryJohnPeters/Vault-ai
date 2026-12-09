using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Every tunable number in one place. Defaults live here; a JSON file at
    /// Resources/Config/balance.json (same member names) is overlaid at boot, so balancing does
    /// not need a recompile. See docs/ECONOMY.md.
    /// </summary>
    public sealed class Balance
    {
        public static Balance Cur = new Balance();

        // ---- time & offline
        public float offlineCapHours = 10f;          // production catch-up cap (extended by DAVE modules / research)
        public float offlineStepSec = 60f;           // integration step for catch-up
        public float maxJumpDays = 60f;              // absolute clamp on a single clock jump
        public float rollbackToleranceSec = 120f;    // backwards clock changes smaller than this are ignored silently
        public int maxOfflineIncidents = 2;
        public float offlineIncidentEveryMin = 120f;
        public float onlineIncidentEveryMin = 12f;    // average while actively playing
        public int maxPendingIncidents = 6;

        // ---- early-game acceleration (multiplies durations; < 1 is faster)
        public float tutorialTimeScale = 0.12f;      // while the tutorial is running
        public float earlyTimeScale = 0.5f;          // until Command Centre level 2
        public float globalTimeScale = 1f;           // master dial for all timers

        // ---- upkeep (per unit per minute)
        public float humanFood = 0.30f;
        public float humanWater = 0.30f;
        public float alienBiomass = 0.25f;
        public float robotPower = 2f;

        // ---- base storage
        public float baseCapBasic = 400f;            // food, water
        public float baseCapBuild = 500f;            // scrap, materials
        public float baseCapScience = 250f;          // data, dna, biomass
        public float baseCapAdvanced = 150f;         // circuits, medicine, ammo
        public float baseCapVouchers = 2000f;

        // ---- rooms
        public int maxRoomLevel = 5;
        public float upgradeCostGrowth = 1.85f;
        public float upgradeTimeGrowth = 2.3f;
        public float levelProdBonus = 0.55f;         // +55% of base per level above 1
        public float crateEveryMin = 6f;             // a staffed producer makes one bonus crate this often
        public float crateValueMin = 3.5f;           // a crate is worth this many minutes of production
        public int crateCap = 3;
        public float understaffedFloor = 0.15f;      // production with no staff at all
        public float essentialFloor = 0.40f;         // …for food, water and power, so an empty post never starves anyone
        public float adjacencyBonus = 0.10f;
        public float adjacencyPenalty = 0.10f;
        public float digBaseSec = 20f;
        public float digDepthGrowth = 1.45f;
        public float digBaseCost = 15f;
        public float demolishRefund = 0.5f;

        // ---- people
        public int humanMaxLevel = 40;
        public int alienMaxLevel = 40;
        public int robotMaxLevel = 30;
        public float xpBase = 90f;                   // xp to reach level 2
        public float xpPower = 1.4f;                 // xp for level L→L+1 = xpBase × L^xpPower
        public float workXpPerMin = 0.15f;
        public int classLevel = 3;                   // level at which a human picks a specialisation
        public float moraleBase = 58f;
        public float moraleDriftPerMin = 0.6f;
        public float injuryHealMult = 1f;

        // ---- genetics
        public float mutateBaseSec = 900f;
        public float mutateInstabilityGain = 9f;
        public float sideEffectBase = 0.10f;         // + instability/200
        public float rareGeneBase = 0.07f;
        public float breedBaseSec = 900f;
        public float breedMutationChance = 0.06f;
        public float stabiliseMaxReduce = 0.7f;      // perfect mini-game removes 70% of the instability gain
        public float breachPressurePerMin = 0.35f;
        public float instabilityDecayPerMin = 0.01f;

        // ---- expeditions
        public float expXpPerMinute = 0.9f;
        public float expLootScale = 1f;
        public float expEnemyScale = 1f;
        public int expMaxActive = 2;
        public int squadMax = 4;

        // ---- combat
        public float critChance = 0.08f;
        public float critMult = 1.6f;
        public float elementStrong = 1.4f;
        public float elementWeak = 0.72f;
        public int maxRounds = 40;
        public float levelStatGrowth = 0.085f;       // +8.5% of base per level

        // ---- extinction events
        public int extinctionEvery = 7;
        public float extinctionScalePerEvent = 0.34f;
        public float extinctionLossPct = 0.25f;      // share of basic resources lost on defeat
        public int defenceSquadMax = 5;

        // ---- monetisation guard rails
        public int interstitialMinSessions = 3;      // none during the first sessions
        public float interstitialCooldownMin = 12f;
        public int interstitialDailyCap = 4;
        public int rewardedDailyCap = 8;
        public float adSkipFraction = 0.25f;         // a rewarded ad trims this share of a timer…
        public float adSkipMaxMin = 30f;             // …but never more than this

        // ---- population
        public int startPopCap = 4;
        public float recruitEveryMin = 720f;

        // ---- pacing
        public int roomCapBase = 6;                  // rooms allowed = base + perCommand × Command Centre level
        public int roomCapPerCommand = 8;
        public float[] researchTierTime = { 5f, 10f, 10f, 8f, 5f, 4f };   // per-tier multiplier on the durations in the research table
        public float researchCostScale = 3f;         // multiplies the Research Data cost of tier 2+ projects
        public float overflowCap = 2f;               // rewards may overfill storage up to this multiple of capacity
    }
}
