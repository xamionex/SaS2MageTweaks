using System;
using System.IO;
using System.Reflection;
using System.Timers;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using HarmonyLib;
using ProjectMage;
using ProjectMage.gamestate.mage;
using ProjectMage.Monsters;
using System.Runtime.CompilerServices;

namespace SaS2EnemyTweaks;

[BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
// ReSharper disable once StringLiteralTypo
[BepInDependency("amione.SaS2ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
// The old version of this mod changes the same values, so both together would apply everything twice.
[BepInIncompatibility(OldGuid)]
// ReSharper disable once ClassNeverInstantiated.Global
public class Plugin : BasePlugin
{
    /// The mod was called SaS2MageTweaks before 1.5.0.
    private const string OldGuid = "amione.SaS2MageTweaks";

    internal static Plugin Instance;
    internal static MethodInfo GetPathNodeMethod;
    internal static MethodInfo SetPhaseMethod;
    internal static MethodInfo GetMaxHpMethod;
    internal static MethodInfo GetAddCharToArenaIdxMethod;
    internal static MethodInfo OnAddCharToArenaMethod;

    internal static ConfigEntry<bool> SkipNamedMages;
    internal static ConfigEntry<bool> SkipFatedMages;
    internal static ConfigEntry<bool> SkipNamelessMages;
    internal static ConfigEntry<bool> SkipGauntletMages;
    internal static ConfigEntry<bool> SkipNonHuntWanderingMages;
    internal static ConfigEntry<bool> SkipHuntWanderingMages;
    internal static ConfigEntry<bool> SpawnAtFinalLocation;
    internal static ConfigEntry<bool> DropLootRelativeAmount;
    internal static ConfigEntry<float> DropLootMultiplier;
    internal static ConfigEntry<bool> ReduceMageHp;
    internal static ConfigEntry<float> GlobalMageHpMultiplier;
    internal static ConfigEntry<float> GlobalMageHpMultiplierFinalArena;
    internal static ConfigEntry<float> NamedMageHpMultiplier;
    internal static ConfigEntry<float> FatedMageHpMultiplier;
    internal static ConfigEntry<float> NamelessMageHpMultiplier;
    internal static ConfigEntry<float> GauntletMageHpMultiplier;
    internal static ConfigEntry<float> NonHuntWanderingMageHpMultiplier;
    internal static ConfigEntry<float> HuntWanderingMageHpMultiplier;
    internal static ConfigEntry<float> MageDamageMultiplier;
    internal static ConfigEntry<float> MagePoiseMultiplier;
    internal static ConfigEntry<float> MagePoiseDamageMultiplier;
    internal static ConfigEntry<float> MageLootMultiplier;
    internal static ConfigEntry<float> HazeburntCountMultiplier;
    internal static ConfigEntry<float> WarpSummonCountMultiplier;
    internal static ConfigEntry<float> PhaseSummonCountMultiplier;
    internal static ConfigEntry<float> MinionHpMultiplier;
    internal static ConfigEntry<float> MinionHpMultiplierFinalArena;
    internal static ConfigEntry<float> MinionDamageMultiplier;
    internal static ConfigEntry<float> MinionPoiseMultiplier;
    internal static ConfigEntry<float> MinionPoiseDamageMultiplier;
    internal static ConfigEntry<float> MinionLootMultiplier;
    internal static ConfigEntry<float> RegularEnemyHpMultiplier;
    internal static ConfigEntry<float> RegularEnemyDamageMultiplier;
    internal static ConfigEntry<float> RegularEnemyPoiseMultiplier;
    internal static ConfigEntry<float> RegularEnemyPoiseDamageMultiplier;
    internal static ConfigEntry<float> RegularEnemyLootMultiplier;
    internal static ConfigEntry<float> HazeburntHpMultiplier;
    internal static ConfigEntry<float> HazeburntDamageMultiplier;
    internal static ConfigEntry<float> HazeburntPoiseMultiplier;
    internal static ConfigEntry<float> HazeburntPoiseDamageMultiplier;
    internal static ConfigEntry<float> HazeburntLootMultiplier;
    internal static ConfigEntry<bool> EnemyHpScalingPerPlayer;
    internal static ConfigEntry<float> HazeburntHpPerPlayer;
    internal static ConfigEntry<float> RegularEnemyHpPerPlayer;
    internal static ConfigEntry<float> MinionHpPerPlayer;
    internal static ConfigEntry<float> MageHpPerPlayer;
    internal static ConfigEntry<float> BossHpPerPlayer;
    internal static ConfigEntry<bool> DisableWarpAndSummonMinions;
    internal static ConfigEntry<bool> DisableWarpAndAggressiveAttack;
    internal static ConfigEntry<bool> MagesWontHitMages;
    internal static ConfigEntry<bool> MinionsWontHitMinions;
    internal static ConfigEntry<bool> MagesWontHitMinions;
    internal static ConfigEntry<bool> MinionsWontHitMages;
    internal static ConfigEntry<bool> MagesWontHitHazeburnt;
    internal static ConfigEntry<bool> MinionsWontHitHazeburnt;
    internal static ConfigEntry<bool> MagesWontHitMobs;
    internal static ConfigEntry<bool> MinionsWontHitMobs;
    internal static ConfigEntry<bool> MobsWontHitMinions;
    internal static ConfigEntry<bool> MobsWontHitMages;
    internal static ConfigEntry<bool> MobsWontHitHazeburnt;
    internal static ConfigEntry<bool> MagesTakeFullDamageDuringWarpIn;
    internal static ConfigEntry<bool> MinionsTakeFullDamageDuringWarpIn;
    internal static ConfigEntry<float> MageRunSpeedMultiplier;
    internal static ConfigEntry<float> MinionRunSpeedMultiplier;
    internal static ConfigEntry<float> RegularEnemyRunSpeedMultiplier;
    internal static ConfigEntry<float> HazeburntRunSpeedMultiplier;
    internal static ConfigEntry<float> MageHoverSpeedMultiplier;
    internal static ConfigEntry<float> MinionHoverSpeedMultiplier;
    internal static ConfigEntry<float> RegularEnemyHoverSpeedMultiplier;
    internal static ConfigEntry<float> HazeburntHoverSpeedMultiplier;
    internal static ConfigEntry<float> MageHoverAccelMultiplier;
    internal static ConfigEntry<float> MinionHoverAccelMultiplier;
    internal static ConfigEntry<float> RegularEnemyHoverAccelMultiplier;
    internal static ConfigEntry<float> HazeburntHoverAccelMultiplier;
    internal static ConfigEntry<float> EnemiesRunSpeedMultiplier;
    internal static ConfigEntry<float> EnemiesHoverSpeedMultiplier;
    internal static ConfigEntry<float> EnemiesHoverAccelMultiplier;
    internal static ConfigEntry<float> EnemiesLootMultiplier;
    internal static ConfigEntry<bool> EnemiesWontHitOtherEnemies;
    internal static ConfigEntry<bool> EnemiesTakeFullDamageDuringWarpIn;
    internal static ConfigEntry<bool> TrapsWontHitMages;
    internal static ConfigEntry<bool> TrapsWontHitMinions;
    internal static ConfigEntry<bool> TrapsWontHitRegularEnemies;
    internal static ConfigEntry<bool> TrapsWontHitHazeburnt;
    internal static ConfigEntry<bool> MagesWontCollideWithMinions;
    internal static ConfigEntry<bool> MagesWontCollideWithRegularEnemies;
    internal static ConfigEntry<bool> MagesWontCollideWithHazeburnt;
    internal static ConfigEntry<bool> MinionsWontCollideWithRegularEnemies;
    internal static ConfigEntry<bool> MinionsWontCollideWithHazeburnt;
    internal static ConfigEntry<bool> RegularEnemiesWontCollideWithHazeburnt;
    internal static ConfigEntry<bool> RegularEnemiesWontCollideWithEachOther;
    internal static ConfigEntry<bool> ApplyGlobalTweaksToMages;
    internal static ConfigEntry<bool> ApplyGlobalTweaksToMinions;
    internal static ConfigEntry<bool> ApplyGlobalTweaksToRegularEnemies;
    internal static ConfigEntry<bool> ApplyGlobalTweaksToHazeburnt;

    private FileSystemWatcher _configWatcher;
    private Timer _debounceTimer;

    /// Takes over the settings from before the mod was renamed. The old file is kept.
    private void ImportOldConfig()
    {
        var oldPath = Path.Combine(Paths.ConfigPath, OldGuid + ".cfg");
        if (File.Exists(Config.ConfigFilePath) || !File.Exists(oldPath)) return;

        try
        {
            File.Copy(oldPath, Config.ConfigFilePath);
            Config.Reload();
            Log.LogInfo($"Imported the settings of {OldGuid}.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Could not import the settings of {OldGuid}: {ex}");
        }
    }

    public override void Load()
    {
        Instance = this;
        ImportOldConfig();

        // Hunts
        SkipNamedMages          = Config.Bind("Hunts", "SkipNamedMages",          false,  "Skip hunt phases for named hunt mages (e.g. Arzhan-Tin, Celus Zend).");
        SkipFatedMages          = Config.Bind("Hunts", "SkipFatedMages",          false,  "Skip hunt phases for fated hunt mages (tiered mages shown with a tier number in mission select).");
        SkipNamelessMages       = Config.Bind("Hunts", "SkipNamelessMages",       false,  "Skip hunt phases for nameless hunt mages (repeatable hunts, reward token_nameless).");
        SkipGauntletMages       = Config.Bind("Hunts", "SkipGauntletMages",       false,  "Skip hunt phases for gauntlet mages (each one immediately starts a 'boss' fight).");
        // Migration for the renamed skip keys: binding the legacy keys in order adopts the most recent stored value, which becomes the default of the new key.
        var legacySkipWandering         = Config.Bind("Hunts", "SkipWanderingMages", false, "Renamed to SkipNonHuntWanderingMages.");
        var previousNonMissionWandering = Config.Bind("Hunts", "SkipNonMissionWanderingMages", legacySkipWandering.Value, "Renamed to SkipNonHuntWanderingMages.");
        SkipNonHuntWanderingMages = Config.Bind("Hunts", "SkipNonHuntWanderingMages", previousNonMissionWandering.Value, "Skip hunt phases for non-hunt wandering mages: the wandering mages roaming an area outside of any hunt.");
        var previousMissionWandering    = Config.Bind("Hunts", "SkipMissionWanderingMages", true, "Renamed to SkipHuntWanderingMages.");
        SkipHuntWanderingMages = Config.Bind("Hunts", "SkipHuntWanderingMages", previousMissionWandering.Value, "Skip hunt phases for hunt wandering mages: the other mages of an active hunt, such as companion and optional targets. The Named/Fated/Nameless toggles decide the primary hunt target independently.");
        Config.Remove(new ConfigDefinition("Hunts", "SkipWanderingMages"));
        Config.Remove(new ConfigDefinition("Hunts", "SkipNonMissionWanderingMages"));
        Config.Remove(new ConfigDefinition("Hunts", "SkipMissionWanderingMages"));
        SpawnAtFinalLocation    = Config.Bind("Hunts", "SpawnAtFinalLocation",    false,  "Teleport the primary target mage directly to its arena entrance when skipping. Off by default, mages spawn at zone 0 and walk to the arena naturally. Only affects the non-invisible target mage; companion mages in the same hunt should be unaffected.");
        ReduceMageHp            = Config.Bind("Hunts", "ReduceMageHP",            false,  "Start mage fight with reduced HP (simulates hunt damage).");
        DisableWarpAndSummonMinions = Config.Bind("Hunts", "DisableWarpAndSummonMinions", false, "Disable the ambush summon phase for mages that have it (they will not warp away and summon minions mid-hunt).");
        DisableWarpAndAggressiveAttack = Config.Bind("Hunts", "DisableWarpAndAggressiveAttack", false, "Disable the ambush rage phase for mages that have it (they will not warp to the player and enter an aggressive attack state mid-hunt).");
        MagesTakeFullDamageDuringWarpIn = Config.Bind("Hunts", "MagesTakeFullDamageDuringWarpIn", false, "Mages take full damage while warping in instead of being invulnerable during the warp-in animation.");
        WarpSummonCountMultiplier  = Config.Bind("Hunts", "WarpSummonCountMultiplier",  1.0f, "Scales how many minions a mage summons each time it warps away and summons mid-hunt. 1.0 = vanilla (2 per warp summon). 0 = mages never summon minions when they warp. Also scales the fight's total minion pool when higher than the phase multiplier.");
        PhaseSummonCountMultiplier = Config.Bind("Hunts", "PhaseSummonCountMultiplier", 1.0f, "Scales how many minions a mage summons each time it casts a summon during a hunt phase. 1.0 = vanilla (2 per phase summon). 0 = mages never summon minions during phases. Also scales the fight's total minion pool when higher than the warp multiplier.");
        MinionsTakeFullDamageDuringWarpIn = Config.Bind("Hunts", "MinionsTakeFullDamageDuringWarpIn", false, "Minions take full damage while warping in instead of being invulnerable during the warp-in animation.");
        DropLootRelativeAmount  = Config.Bind("Hunts",    "DropLootRelativeAmount",  false,  "Drop bonus loot on death to compensate for skipped hunt phases.");
        DropLootMultiplier      = Config.Bind("Hunts",    "DropLootMultiplier",      1.0f,   "Scales the bonus loot dropped per skipped phase. 1.0 = one extra phase-equivalent drop total.");

        // Mages
        // Migration for the renamed HP multipliers: binding a legacy key first adopts the value stored under it, which then becomes the default of the new key.
        // The legacy entries are dropped right after the new keys are bound, so the next config save no longer writes them.
        var legacyMageHp      = Config.Bind("Mages", "MageHpMultiplier",           1.0f, "Renamed to GlobalMageHpMultiplier.");
        var legacyMageHpFinal = Config.Bind("Mages", "MageHpMultiplierFinalArena", 1.0f, "Renamed to GlobalMageHpMultiplierFinalArena.");
        GlobalMageHpMultiplier           = Config.Bind("Mages", "GlobalMageHpMultiplier",           legacyMageHp.Value,      "Scales the HP of every mage outside the final arena. Stacks with the per-type mage HP multipliers. 1.0 = vanilla.");
        GlobalMageHpMultiplierFinalArena = Config.Bind("Mages", "GlobalMageHpMultiplierFinalArena", legacyMageHpFinal.Value, "Scales the HP of every mage in the final arena phase, when the mage becomes a boss. Stacks with the per-type mage HP multipliers. 1.0 = vanilla.");
        NamedMageHpMultiplier     = Config.Bind("Mages", "NamedMageHpMultiplier",     1.0f, "Scales the HP of named hunt mages (e.g. Arzhan-Tin, Celus Zend). Stacks with the global mage HP multipliers. 1.0 = vanilla.");
        FatedMageHpMultiplier     = Config.Bind("Mages", "FatedMageHpMultiplier",     1.0f, "Scales the HP of fated hunt mages (tiered mages shown with a tier number in mission select). Stacks with the global mage HP multipliers. 1.0 = vanilla.");
        NamelessMageHpMultiplier  = Config.Bind("Mages", "NamelessMageHpMultiplier",  1.0f, "Scales the HP of nameless hunt mages (repeatable hunts, reward token_nameless). Stacks with the global mage HP multipliers. 1.0 = vanilla.");
        GauntletMageHpMultiplier  = Config.Bind("Mages", "GauntletMageHpMultiplier",  1.0f, "Scales the HP of gauntlet mages. Stacks with the global mage HP multipliers. 1.0 = vanilla.");
        var legacyWanderingHp             = Config.Bind("Mages", "WanderingMageHpMultiplier", 1.0f, "Renamed to NonHuntWanderingMageHpMultiplier.");
        var previousNonMissionWanderingHp = Config.Bind("Mages", "NonMissionWanderingMageHpMultiplier", legacyWanderingHp.Value, "Renamed to NonHuntWanderingMageHpMultiplier.");
        NonHuntWanderingMageHpMultiplier = Config.Bind("Mages", "NonHuntWanderingMageHpMultiplier", previousNonMissionWanderingHp.Value, "Scales the HP of non-hunt wandering mages: the wandering mages roaming an area outside of any hunt. Stacks with the global mage HP multipliers. 1.0 = vanilla.");
        var previousMissionWanderingHp    = Config.Bind("Mages", "MissionWanderingMageHpMultiplier", 1.0f, "Renamed to HuntWanderingMageHpMultiplier.");
        HuntWanderingMageHpMultiplier = Config.Bind("Mages", "HuntWanderingMageHpMultiplier", previousMissionWanderingHp.Value, "Scales the HP of hunt wandering mages: the other mages of an active hunt, such as companion and optional targets. Also applies as an extra multiplier on named, fated and nameless primary targets while they are still roaming, before they reach their arena and become bosses. Stacks with the global mage HP multipliers. 1.0 = vanilla.");
        Config.Remove(new ConfigDefinition("Mages", "WanderingMageHpMultiplier"));
        Config.Remove(new ConfigDefinition("Mages", "NonMissionWanderingMageHpMultiplier"));
        Config.Remove(new ConfigDefinition("Mages", "MissionWanderingMageHpMultiplier"));
        Config.Remove(new ConfigDefinition("Mages", "MageHpMultiplier"));
        Config.Remove(new ConfigDefinition("Mages", "MageHpMultiplierFinalArena"));
        MageDamageMultiplier    = Config.Bind("Mages", "MageDamageMultiplier",     1.0f,   "Scales the damage dealt by mages. 1.0 = vanilla.");
        MagePoiseMultiplier     = Config.Bind("Mages", "MagePoiseMultiplier",      1.0f,   "Scales the poise (stagger resistance) of mages. 1.0 = vanilla.");
        MagePoiseDamageMultiplier = Config.Bind("Mages", "MagePoiseDamageMultiplier", 1.0f, "Scales the poise damage dealt by mages. 1.0 = vanilla.");
        MageLootMultiplier      = Config.Bind("Mages", "MageLootMultiplier",       1.0f,   "Scales the silver and material loot dropped by mages. 1.0 = vanilla.");
        MagesWontHitMages       = Config.Bind("Mages", "MagesWontHitMages",       false, "Mages will not damage or aggro other mages.");
        MagesWontHitMinions     = Config.Bind("Mages", "MagesWontHitMinions",     false, "Mages will not damage or aggro minions.");
        MagesWontHitHazeburnt   = Config.Bind("Mages", "MagesWontHitHazeburnt",   false, "Mages will not damage or aggro hazeburnt monsters.");
        MagesWontHitMobs        = Config.Bind("Mages", "MagesWontHitMobs",        false, "Mages will not damage or aggro regular enemies (mobs).");
        MageRunSpeedMultiplier = Config.Bind("Mages", "MageRunSpeedMultiplier", 1.0f, "Scales the run speed of mages. 1.0 = vanilla.");
        MageHoverSpeedMultiplier = Config.Bind("Mages", "MageHoverSpeedMultiplier", 1.0f, "Scales the hover speed of mages. 1.0 = vanilla.");
        MageHoverAccelMultiplier = Config.Bind("Mages", "MageHoverAccelMultiplier", 1.0f, "Scales the hover acceleration of mages. 1.0 = vanilla.");

        // Minions
        MinionHpMultiplier      = Config.Bind("Minions", "MinionHpMultiplier",      1.0f,   "Scales the HP of minions summoned by mages. 1.0 = vanilla.");
        MinionHpMultiplierFinalArena = Config.Bind("Minions", "MinionHpMultiplierFinalArena", 1.0f, "Multiply minion HP by this value only while their mage is in the final arena phase (boss fight). 1.0 = vanilla.");
        MinionDamageMultiplier  = Config.Bind("Minions", "MinionDamageMultiplier",  1.0f,   "Scales the damage dealt by minions summoned by mages. 1.0 = vanilla.");
        MinionPoiseMultiplier   = Config.Bind("Minions", "MinionPoiseMultiplier",   1.0f,   "Scales the poise (stagger resistance) of minions summoned by mages. 1.0 = vanilla.");
        MinionPoiseDamageMultiplier = Config.Bind("Minions", "MinionPoiseDamageMultiplier", 1.0f, "Scales the poise damage dealt by minions summoned by mages. 1.0 = vanilla.");
        MinionLootMultiplier    = Config.Bind("Minions", "MinionLootMultiplier",    1.0f,   "Scales the silver and material loot dropped by minions. 1.0 = vanilla.");
        MinionsWontHitMinions   = Config.Bind("Minions", "MinionsWontHitMinions", false, "Minions will not damage or aggro other minions.");
        MinionsWontHitMages     = Config.Bind("Minions", "MinionsWontHitMages",   false, "Minions will not damage or aggro mages.");
        MinionsWontHitHazeburnt = Config.Bind("Minions", "MinionsWontHitHazeburnt", false, "Minions will not damage or aggro hazeburnt monsters.");
        MinionsWontHitMobs      = Config.Bind("Minions", "MinionsWontHitMobs",    false, "Minions will not damage or aggro regular enemies (mobs).");
        MinionRunSpeedMultiplier = Config.Bind("Minions", "MinionRunSpeedMultiplier", 1.0f, "Scales the run speed of minions summoned by mages. 1.0 = vanilla.");
        MinionHoverSpeedMultiplier = Config.Bind("Minions", "MinionHoverSpeedMultiplier", 1.0f, "Scales the hover speed of minions summoned by mages. 1.0 = vanilla.");
        MinionHoverAccelMultiplier = Config.Bind("Minions", "MinionHoverAccelMultiplier", 1.0f, "Scales the hover acceleration of minions summoned by mages. 1.0 = vanilla.");

        // Regular Enemies
        RegularEnemyHpMultiplier = Config.Bind("Regular Enemies", "RegularEnemyHpMultiplier", 1.0f, "Scales the HP of regular enemies (mobs). 1.0 = vanilla.");
        RegularEnemyDamageMultiplier = Config.Bind("Regular Enemies", "RegularEnemyDamageMultiplier", 1.0f, "Scales the damage dealt by regular enemies (mobs). 1.0 = vanilla.");
        RegularEnemyPoiseMultiplier = Config.Bind("Regular Enemies", "RegularEnemyPoiseMultiplier", 1.0f, "Scales the poise (stagger resistance) of regular enemies (mobs). 1.0 = vanilla.");
        RegularEnemyPoiseDamageMultiplier = Config.Bind("Regular Enemies", "RegularEnemyPoiseDamageMultiplier", 1.0f, "Scales the poise damage dealt by regular enemies (mobs). 1.0 = vanilla.");
        RegularEnemyLootMultiplier = Config.Bind("Regular Enemies", "RegularEnemyLootMultiplier", 1.0f, "Scales the silver and material loot dropped by regular enemies (mobs). 1.0 = vanilla.");
        MobsWontHitMinions      = Config.Bind("Regular Enemies", "MobsWontHitMinions",    false, "Regular enemies (mobs) will not damage or aggro minions.");
        MobsWontHitMages        = Config.Bind("Regular Enemies", "MobsWontHitMages",      false, "Regular enemies (mobs) will not damage or aggro mages.");
        MobsWontHitHazeburnt   = Config.Bind("Regular Enemies", "MobsWontHitHazeburnt",  false, "Regular enemies (mobs) will not damage or aggro hazeburnt monsters.");
        RegularEnemyRunSpeedMultiplier = Config.Bind("Regular Enemies", "RegularEnemyRunSpeedMultiplier", 1.0f, "Scales the run speed of regular enemies (mobs). 1.0 = vanilla.");
        RegularEnemyHoverSpeedMultiplier = Config.Bind("Regular Enemies", "RegularEnemyHoverSpeedMultiplier", 1.0f, "Scales the hover speed of regular enemies (mobs). 1.0 = vanilla.");
        RegularEnemyHoverAccelMultiplier = Config.Bind("Regular Enemies", "RegularEnemyHoverAccelMultiplier", 1.0f, "Scales the hover acceleration of regular enemies (mobs). 1.0 = vanilla.");

        // Hazeburnt
        HazeburntCountMultiplier = Config.Bind("Hazeburnt", "HazeburntCountMultiplier", 1.0f,  "Scales how many hazeburnt monsters can be active at once during hunts, invasions and roaming. 1.0 = vanilla (2 during hunts, 16 during Blue Heart invasions). 0 = no hazeburnt spawn.");
        HazeburntHpMultiplier   = Config.Bind("Hazeburnt", "HazeburntHpMultiplier", 1.0f,   "Scales the HP of hazeburnt monsters. 1.0 = vanilla.");
        HazeburntDamageMultiplier = Config.Bind("Hazeburnt", "HazeburntDamageMultiplier", 1.0f, "Scales the damage dealt by hazeburnt monsters. 1.0 = vanilla.");
        HazeburntPoiseMultiplier = Config.Bind("Hazeburnt", "HazeburntPoiseMultiplier", 1.0f, "Scales the poise (stagger resistance) of hazeburnt monsters. 1.0 = vanilla.");
        HazeburntPoiseDamageMultiplier = Config.Bind("Hazeburnt", "HazeburntPoiseDamageMultiplier", 1.0f, "Scales the poise damage dealt by hazeburnt monsters. 1.0 = vanilla.");
        HazeburntLootMultiplier = Config.Bind("Hazeburnt", "HazeburntLootMultiplier", 1.0f, "Scales the silver and material loot dropped by hazeburnt monsters. 1.0 = vanilla.");
        HazeburntRunSpeedMultiplier = Config.Bind("Hazeburnt", "HazeburntRunSpeedMultiplier", 1.0f, "Scales the run speed of hazeburnt monsters. 1.0 = vanilla.");
        HazeburntHoverSpeedMultiplier = Config.Bind("Hazeburnt", "HazeburntHoverSpeedMultiplier", 1.0f, "Scales the hover speed of hazeburnt monsters. 1.0 = vanilla.");
        HazeburntHoverAccelMultiplier = Config.Bind("Hazeburnt", "HazeburntHoverAccelMultiplier", 1.0f, "Scales the hover acceleration of hazeburnt monsters. 1.0 = vanilla.");

        // Enemy HP Scaling
        EnemyHpScalingPerPlayer = Config.Bind("Enemy HP Scaling", "EnemyHpScalingPerPlayer", false, "Scale enemy HP based on the number of players in the session. Off = vanilla scaling only.");
        HazeburntHpPerPlayer    = Config.Bind("Enemy HP Scaling", "HazeburntHpPerPlayer",    0.75f,  "Extra HP percent per additional player for hazeburnt monsters. 0.75 = +75% HP per extra player.");
        RegularEnemyHpPerPlayer = Config.Bind("Enemy HP Scaling", "RegularEnemyHpPerPlayer", 0.75f,  "Extra HP percent per additional player for regular enemies (mobs). 0.75 = +75% HP per extra player.");
        MinionHpPerPlayer       = Config.Bind("Enemy HP Scaling", "MinionHpPerPlayer",       0.75f,  "Extra HP percent per additional player for mage minions. 0.75 = +75% HP per extra player.");
        MageHpPerPlayer         = Config.Bind("Enemy HP Scaling", "MageHpPerPlayer",         1.0f,   "Extra HP percent per additional player for mages. 1.0 = +100% HP per extra player.");
        BossHpPerPlayer         = Config.Bind("Enemy HP Scaling", "BossHpPerPlayer",         1.0f,   "Extra HP percent per additional player for bosses (final arena mages, gauntlet mages, map bosses). 1.0 = +100% HP per extra player.");

        // Global Tweaks
        EnemiesRunSpeedMultiplier = Config.Bind("Global Tweaks", "EnemiesRunSpeedMultiplier", 1.0f, "Scales the run speed of every enemy type that has its Apply Settings toggle on. Stacks with the per-type run speed multipliers. 1.0 = vanilla.");
        EnemiesHoverSpeedMultiplier = Config.Bind("Global Tweaks", "EnemiesHoverSpeedMultiplier", 1.0f, "Scales the hover speed of every enemy type that has its Apply Settings toggle on. Stacks with the per-type hover speed multipliers. 1.0 = vanilla.");
        EnemiesHoverAccelMultiplier = Config.Bind("Global Tweaks", "EnemiesHoverAccelMultiplier", 1.0f, "Scales the hover acceleration of every enemy type that has its Apply Settings toggle on. Stacks with the per-type hover accel multipliers. 1.0 = vanilla.");
        EnemiesLootMultiplier = Config.Bind("Global Tweaks", "EnemiesLootMultiplier", 1.0f, "Scales the loot of every enemy type that has its Apply Settings toggle on. Stacks with the per-type loot multipliers. 1.0 = vanilla.");
        EnemiesWontHitOtherEnemies = Config.Bind("Global Tweaks", "EnemiesWontHitOtherEnemies", false, "Enemies will not damage or aggro other enemies.");
        EnemiesTakeFullDamageDuringWarpIn = Config.Bind("Global Tweaks", "EnemiesTakeFullDamageDuringWarpIn", false, "Enemies take full damage while warping in instead of being invulnerable during the warp-in animation.");
        ApplyGlobalTweaksToMages = Config.Bind("Global Tweaks", "ApplyGlobalTweaksToMages", true, "Apply the Global Tweaks settings to mages.");
        ApplyGlobalTweaksToMinions = Config.Bind("Global Tweaks", "ApplyGlobalTweaksToMinions", true, "Apply the Global Tweaks settings to minions.");
        ApplyGlobalTweaksToRegularEnemies = Config.Bind("Global Tweaks", "ApplyGlobalTweaksToRegularEnemies", true, "Apply the Global Tweaks settings to regular enemies (mobs).");
        ApplyGlobalTweaksToHazeburnt = Config.Bind("Global Tweaks", "ApplyGlobalTweaksToHazeburnt", true, "Apply the Global Tweaks settings to hazeburnt monsters.");

        // Collision: traps
        TrapsWontHitMages = Config.Bind("Collision", "TrapsWontHitMages", false, "Traps will not damage or aggro mages.");
        TrapsWontHitMinions = Config.Bind("Collision", "TrapsWontHitMinions", false, "Traps will not damage or aggro minions.");
        TrapsWontHitRegularEnemies = Config.Bind("Collision", "TrapsWontHitRegularEnemies", false, "Traps will not damage or aggro regular enemies (mobs).");
        TrapsWontHitHazeburnt = Config.Bind("Collision", "TrapsWontHitHazeburnt", false, "Traps will not damage or aggro hazeburnt monsters.");

        // Collision: enemy pass-through. Each pair stops pushing the two enemy types apart, so they can overlap and walk through each other.
        MagesWontCollideWithMinions = Config.Bind("Collision", "MagesWontCollideWithMinions", false, "Mages and minions pass through each other instead of pushing each other apart.");
        MagesWontCollideWithRegularEnemies = Config.Bind("Collision", "MagesWontCollideWithRegularEnemies", false, "Mages and regular enemies (mobs) pass through each other instead of pushing each other apart.");
        MagesWontCollideWithHazeburnt = Config.Bind("Collision", "MagesWontCollideWithHazeburnt", false, "Mages and hazeburnt monsters pass through each other instead of pushing each other apart.");
        MinionsWontCollideWithRegularEnemies = Config.Bind("Collision", "MinionsWontCollideWithRegularEnemies", false, "Minions and regular enemies (mobs) pass through each other instead of pushing each other apart.");
        MinionsWontCollideWithHazeburnt = Config.Bind("Collision", "MinionsWontCollideWithHazeburnt", false, "Minions and hazeburnt monsters pass through each other instead of pushing each other apart.");
        RegularEnemiesWontCollideWithHazeburnt = Config.Bind("Collision", "RegularEnemiesWontCollideWithHazeburnt", false, "Regular enemies (mobs) and hazeburnt monsters pass through each other instead of pushing each other apart.");
        RegularEnemiesWontCollideWithEachOther = Config.Bind("Collision", "RegularEnemiesWontCollideWithEachOther", false, "Regular enemies (mobs) pass through other regular enemies instead of pushing each other apart.");

        var modOptionsType = Type.GetType("SaS2ModOptions.SaS2ModOptions, amione.SaS2ModOptions");
        if (modOptionsType != null)
        {
            TryRegisterModOptions();
            Instance.Log.LogInfo("Successfully registered configs with SaS2ModOptions.");
        }
        else
        {
            Instance.Log.LogInfo("Mod Options not installed; config file only.");
        }

        GetPathNodeMethod = AccessTools.Method(typeof(Mage), "GetPathNode");
        if (GetPathNodeMethod == null)
            Instance.Log.LogWarning("GetPathNode not found, SpawnAtFinalLocation will be disabled.");

        SetPhaseMethod = AccessTools.Method(typeof(Mage), "SetPhase");
        if (SetPhaseMethod == null)
            Instance.Log.LogWarning("SetPhase not found, hunt phase skipping may not work correctly.");

        GetMaxHpMethod = AccessTools.Method(typeof(GameMonster), "GetMaxHP");
        if (GetMaxHpMethod == null)
            Instance.Log.LogWarning("GetMaxHP not found, HP capping on boss promotion will be skipped.");

        GetAddCharToArenaIdxMethod = AccessTools.Method(
            typeof(ProjectMage.map.arena.MapArenas), "GetAddCharToArenaIdx");
        if (GetAddCharToArenaIdxMethod == null)
            Instance.Log.LogWarning("GetAddCharToArenaIdx not found, boss promotion may require one extra warp.");

        OnAddCharToArenaMethod = AccessTools.Method(typeof(NetworkEvents), "OnAddCharToArena");
        if (OnAddCharToArenaMethod == null)
            Instance.Log.LogWarning("OnAddCharToArena not found, boss promotion may require one extra warp.");

        var configDirectory = Path.GetDirectoryName(Config.ConfigFilePath);
        var configFileName  = Path.GetFileName(Config.ConfigFilePath);
        if (!string.IsNullOrEmpty(configDirectory))
        {
            _configWatcher = new FileSystemWatcher(configDirectory, configFileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _debounceTimer = new Timer(1000) { AutoReset = false };
            _debounceTimer.Elapsed += (_, _) =>
            {
                Config.Reload();
                Instance.Log.LogInfo("Configuration reloaded.");
            };
            _configWatcher.Changed += (_, _) => { _debounceTimer.Stop(); _debounceTimer.Start(); };
        }
        else
        {
            Instance.Log.LogWarning("Could not determine config directory, live reload disabled.");
        }

        var harmony = new Harmony(PluginInfo.PluginGuid);
        harmony.PatchAll();
        Instance.Log.LogInfo($"{PluginInfo.PluginName} v{PluginInfo.PluginVersion} loaded.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void TryRegisterModOptions()
    {
        // ReSharper disable RedundantAssignment
        var order = 0;
        const string mod = "Enemy Tweaks";
        string cat;

        // Hunts
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(SkipNamedMages,         			mod, cat = "Hunts", "Skip Named Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(SkipFatedMages,         			mod, cat, "Skip Fated Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(SkipNamelessMages,					mod, cat, "Skip Nameless Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(SkipGauntletMages,					mod, cat, "Skip Gauntlet Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(SkipNonHuntWanderingMages,	mod, cat, "Skip Non-Hunt Wandering Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(SkipHuntWanderingMages,		mod, cat, "Skip Hunt Wandering Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(SpawnAtFinalLocation,   			mod, cat, "Spawn At Final Location", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(DisableWarpAndSummonMinions,    	mod, cat, "Disable Warp And Summon Minions", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(DisableWarpAndAggressiveAttack,  	mod, cat, "Disable Warp And Aggressive Attack", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(ReduceMageHp,           			mod, cat, "Reduce Mage HP", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesTakeFullDamageDuringWarpIn, 	mod, cat, "Mages Take Full Damage During Warp-In", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(WarpSummonCountMultiplier,  		mod, cat, "Warp Summon Count Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(PhaseSummonCountMultiplier, 		mod, cat, "Phase Summon Count Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionsTakeFullDamageDuringWarpIn, 	mod, cat, "Minions Take Full Damage During Warp-In", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(DropLootRelativeAmount, 			mod, cat, "Extra Loot Based on Skipped Phases", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(DropLootMultiplier,     			mod, cat, "Hunt Loot Multiplier", order += 1);

        // Mages
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(GlobalMageHpMultiplier,       			mod, cat = "Mages", "Global Mage HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(GlobalMageHpMultiplierFinalArena, 		mod, cat, "Global Mage HP Multiplier (Final Arena)", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(NamedMageHpMultiplier,                     mod, cat, "Named Mage HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(FatedMageHpMultiplier,                     mod, cat, "Fated Mage HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(NamelessMageHpMultiplier,                  mod, cat, "Nameless Mage HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(GauntletMageHpMultiplier,                  mod, cat, "Gauntlet Mage HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(NonHuntWanderingMageHpMultiplier,       mod, cat, "Non-Hunt Wandering Mage HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HuntWanderingMageHpMultiplier,          mod, cat, "Hunt Wandering Mage HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MageDamageMultiplier,    			mod, cat, "Mage Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagePoiseMultiplier,     			mod, cat, "Mage Poise Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagePoiseDamageMultiplier, 		mod, cat, "Mage Poise Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MageLootMultiplier,       			mod, cat, "Mage Loot Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MageRunSpeedMultiplier,     		mod, cat, "Mage Run Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MageHoverSpeedMultiplier,   		mod, cat, "Mage Hover Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MageHoverAccelMultiplier,   		mod, cat, "Mage Hover Accel Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesWontHitMages,            		mod, cat, "Mages Won't Hit Other Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesWontHitMinions,          		mod, cat, "Mages Won't Hit Minions", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesWontHitHazeburnt,        		mod, cat, "Mages Won't Hit Hazeburnt", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesWontHitMobs,             		mod, cat, "Mages Won't Hit Regular Enemies", order += 1);

        // Minions
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionHpMultiplier,           		mod, cat = "Minions", "Minion HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionHpMultiplierFinalArena, 		mod, cat, "Minion HP Multiplier (Final Arena)", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionDamageMultiplier,       		mod, cat, "Minion Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionPoiseMultiplier,        		mod, cat, "Minion Poise Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionPoiseDamageMultiplier,  		mod, cat, "Minion Poise Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionLootMultiplier,         		mod, cat, "Minion Loot Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionRunSpeedMultiplier,   		mod, cat, "Minion Run Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionHoverSpeedMultiplier, 		mod, cat, "Minion Hover Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionHoverAccelMultiplier, 		mod, cat, "Minion Hover Accel Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionsWontHitMinions,        		mod, cat, "Minions Won't Hit Other Minions", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionsWontHitMages,          		mod, cat, "Minions Won't Hit Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionsWontHitHazeburnt,      		mod, cat, "Minions Won't Hit Hazeburnt", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionsWontHitMobs,           		mod, cat, "Minions Won't Hit Regular Enemies", order += 1);

        // Regular Enemies
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyHpMultiplier,     		mod, cat = "Regular Enemies", "Regular Enemy HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyDamageMultiplier, 		mod, cat, "Regular Enemy Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyPoiseMultiplier,  		mod, cat, "Regular Enemy Poise Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyPoiseDamageMultiplier, 	mod, cat, "Regular Enemy Poise Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyLootMultiplier,   		mod, cat, "Regular Enemy Loot Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyRunSpeedMultiplier, 	mod, cat, "Regular Enemy Run Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyHoverSpeedMultiplier, 	mod, cat, "Regular Enemy Hover Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyHoverAccelMultiplier, 	mod, cat, "Regular Enemy Hover Accel Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MobsWontHitMinions,           		mod, cat, "Regular Enemies Won't Hit Minions", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MobsWontHitMages,             		mod, cat, "Regular Enemies Won't Hit Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MobsWontHitHazeburnt,         		mod, cat, "Regular Enemies Won't Hit Hazeburnt", order += 1);

        // Hazeburnt
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntCountMultiplier, 			mod, cat = "Hazeburnt", "Hazeburnt Count Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntHpMultiplier,         		mod, cat, "Hazeburnt HP Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntDamageMultiplier,   		mod, cat, "Hazeburnt Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntPoiseMultiplier,     		mod, cat, "Hazeburnt Poise Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntPoiseDamageMultiplier,		mod, cat, "Hazeburnt Poise Damage Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntLootMultiplier,      		mod, cat, "Hazeburnt Loot Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntRunSpeedMultiplier, 		mod, cat, "Hazeburnt Run Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntHoverSpeedMultiplier, 	mod, cat, "Hazeburnt Hover Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntHoverAccelMultiplier, 	mod, cat, "Hazeburnt Hover Accel Multiplier", order += 1);

        // Enemy HP Scaling
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(EnemyHpScalingPerPlayer,      		mod, cat = "Enemy HP Scaling", "Enemy HP Scaling Per Player", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(HazeburntHpPerPlayer,         		mod, cat, "Hazeburnt Bonus HP Per Player", order += 1, showAsPercent: true);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemyHpPerPlayer,      		mod, cat, "Regular Enemy Bonus HP Per Player", order += 1, showAsPercent: true);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionHpPerPlayer,            		mod, cat, "Mage Minion Bonus HP Per Player", order += 1, showAsPercent: true);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MageHpPerPlayer,              		mod, cat, "Mage Bonus HP Per Player", order += 1, showAsPercent: true);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(BossHpPerPlayer,              		mod, cat, "Boss Bonus HP Per Player", order += 1, showAsPercent: true);

        // Global Tweaks
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(EnemiesRunSpeedMultiplier,   		mod, cat = "Global Tweaks", "Enemies Run Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(EnemiesHoverSpeedMultiplier, 		mod, cat, "Enemies Hover Speed Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(EnemiesHoverAccelMultiplier, 		mod, cat, "Enemies Hover Accel Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(EnemiesLootMultiplier,         		mod, cat, "Enemies Loot Multiplier", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(EnemiesWontHitOtherEnemies,  		mod, cat, "Enemies Won't Hit Other Enemies", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(EnemiesTakeFullDamageDuringWarpIn, 	mod, cat, "Enemies Take Full Damage During Warp-In", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(ApplyGlobalTweaksToMages,   		mod, cat, "Apply Settings To Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(ApplyGlobalTweaksToMinions,  		mod, cat, "Apply Settings To Minions", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(ApplyGlobalTweaksToRegularEnemies, 	mod, cat, "Apply Settings To Regular Enemies", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(ApplyGlobalTweaksToHazeburnt, 		mod, cat, "Apply Settings To Hazeburnt", order += 1);

        // Collision
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(TrapsWontHitMages,              		mod, cat = "Collision", "Traps Won't Hit Mages", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(TrapsWontHitMinions,            		mod, cat, "Traps Won't Hit Minions", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(TrapsWontHitRegularEnemies,     		mod, cat, "Traps Won't Hit Regular Enemies", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(TrapsWontHitHazeburnt,          		mod, cat, "Traps Won't Hit Hazeburnt", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesWontCollideWithMinions,    		mod, cat, "Mages Won't Collide With Minions", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesWontCollideWithRegularEnemies, 	mod, cat, "Mages Won't Collide With Regular Enemies", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MagesWontCollideWithHazeburnt,  		mod, cat, "Mages Won't Collide With Hazeburnt", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionsWontCollideWithRegularEnemies, 	mod, cat, "Minions Won't Collide With Regular Enemies", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(MinionsWontCollideWithHazeburnt, 		mod, cat, "Minions Won't Collide With Hazeburnt", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemiesWontCollideWithHazeburnt, mod, cat, "Regular Enemies Won't Collide With Hazeburnt", order += 1);
        SaS2ModOptions.SaS2ModOptions.RegisterConfig(RegularEnemiesWontCollideWithEachOther, mod, cat, "Regular Enemies Won't Collide With Each Other", order += 1);
        // ReSharper restore RedundantAssignment
    }

    public override bool Unload()
    {
        _configWatcher?.Dispose();
        _debounceTimer?.Dispose();
        return base.Unload();
    }
}
