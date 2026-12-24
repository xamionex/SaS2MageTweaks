using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Bestiary.monsters;
using Chronicler.missions;
using HarmonyLib;
using ProjectMage;
using ProjectMage.character;
using ProjectMage.gamestate;
using ProjectMage.gamestate.mage;
using ProjectMage.hit;
using ProjectMage.Monsters;
using ProjectMage.particles;

namespace SaS2EnemyTweaks;

/// <summary>
/// Per-category scaling for HP, damage, poise, poise damage and loot.
/// Categories: mages, mage minions, regular enemies (mobs) and hazeburnt monsters.
/// Bosses (final arena mages, gauntlet mages, map bosses) get their own per-player HP scaling and mages get the global final-arena HP multiplier plus a per-hunt-type HP multiplier.
/// All multipliers default to 1.0 (vanilla).
/// Per-player HP scaling is off by default.
/// </summary>
[HarmonyPatch]
internal static class EnemyScalingPatch
{
    private enum Category
    {
        None,
        Mage,
        Minion,
        Mob,
        Hazeburnt
    }

    /// <summary>
    /// Classifies a monster character by its monster def flags.
    /// Hazeburnt wins over mob because hazeburnt monsters are mobs with the hazeburnt flag.
    /// Type 6 monsters (wretches, the hazeburnt mage variants) are classified as hazeburnt.
    /// </summary>
    private static Category GetCategory(Character character)
    {
        if (character == null || character.monsterIdx < 0 || character.monsterIdx >= MonsterCatalog.monsterDef.Count)
            return Category.None;

        var def = MonsterCatalog.monsterDef[character.monsterIdx];
        if (def.type != 1 && def.type != 6) return Category.None;

        var gm = def.gameMonster;
        if (gm.mage) return Category.Mage;
        if (gm.minion) return Category.Minion;
        if (gm.hazeBurnt) return Category.Hazeburnt;
        if (gm.mob) return Category.Mob;
        return Category.None;
    }

    /// <summary>
    /// Returns the configured HP multiplier for a character.
    /// A mage gets the global HP multiplier for its current phase (final arena when it is a boss) stacked with its per-hunt-type mage HP multiplier.
    /// </summary>
    private static float GetHpMultiplier(Character character)
    {
        var def = MonsterCatalog.monsterDef[character.monsterIdx];
        var gm = def.gameMonster;

        var mult = 1f;
        if (gm.minion)
            mult = Plugin.MinionHpMultiplier.Value * GetMinionFinalArenaMultiplier(character);
        else if (gm.hazeBurnt)
            mult = Plugin.HazeburntHpMultiplier.Value;
        else if (gm.mob)
            mult = Plugin.RegularEnemyHpMultiplier.Value;

        if (gm.mage)
        {
            mult *= character.boss ? Plugin.GlobalMageHpMultiplierFinalArena.Value : Plugin.GlobalMageHpMultiplier.Value;
            mult *= GetMageTypeHpMultiplier(character);
        }

        return mult;
    }

    /// <summary>
    /// Returns the per-category HP multiplier for a mage: named, fated, nameless, gauntlet, hunt wandering or non-hunt wandering.
    /// The wandering mages of an area (the targets of its world mission) are non-hunt wandering.
    /// Named, fated and nameless primary targets also get the hunt wandering multiplier while they are still roaming (never promoted to boss).
    /// Stacks on top of the global mage HP multipliers.
    /// Outside a game session there is no hunt type, so the multiplier is 1.0.
    /// </summary>
    private static float GetMageTypeHpMultiplier(Character character)
    {
        if (GameSessionMgr.gameSession == null) return 1f;

        var mage = MageSkipHelper.ResolveMage(character);
        var kind = MageSkipHelper.GetMageKind(character, mage);

        var mult = kind switch
        {
            MageKind.Named => Plugin.NamedMageHpMultiplier.Value,
            MageKind.Fated => Plugin.FatedMageHpMultiplier.Value,
            MageKind.Nameless => Plugin.NamelessMageHpMultiplier.Value,
            MageKind.Gauntlet => Plugin.GauntletMageHpMultiplier.Value,
            MageKind.HuntWandering => Plugin.HuntWanderingMageHpMultiplier.Value,
            MageKind.NonHuntWandering => Plugin.NonHuntWanderingMageHpMultiplier.Value,
            _ => 1f
        };

        // A mission target still out in the field (never promoted to boss) additionally gets the hunt wandering multiplier.
        // The CreateMages window covers the very first GetMaxHP, which sets spawn HP before SetMissionTarget designates.
        if (!character.boss && kind is MageKind.Named or MageKind.Fated or MageKind.Nameless &&
            (MageSkipHelper.CreateMagesDepth > 0 || (mage != null && MageSkipHelper.IsMissionMage(mage))))
            mult *= Plugin.HuntWanderingMageHpMultiplier.Value;

        LogMageHpClassification(character, mage, kind, mult);
        return mult;
    }

    /// Character IDs are reused after a map load, so the log maps are cleared there too.
    /// Keyed by character ID with the last logged "kind:mult" pair, so a line is written on first call and again only when the classification actually changes (designation, boss transition).
    private static readonly Dictionary<int, string> HpLoggedMages = new();

    /// Logs everything the HP classification decided, so a single repro tells which rule applied.
    private static void LogMageHpClassification(Character character, Mage mage, MageKind kind, float mult)
    {
        var key = $"{kind}:{mult}";
        if (HpLoggedMages.TryGetValue(character.ID, out var last) && last == key) return;
        HpLoggedMages[character.ID] = key;

        var activeMission = GameSessionMgr.gameSession.activeMission;
        var missionType   = activeMission >= 0 ? MissionCatalog.mission[activeMission].GetMissionType() : -1;
        var missionTarget = mage != null && MageSkipHelper.IsMissionMage(mage);
        var primaryTarget = mage != null && MageSkipHelper.IsPrimaryMissionTarget(mage);
        var name          = MonsterCatalog.monsterDef[character.monsterIdx].name;
        Plugin.Instance.Log.LogInfo($"mage HP: ID {character.ID} ({name}), registered: {mage != null}, missionTarget: {missionTarget}, primaryTarget: {primaryTarget}, createWindow: {MageSkipHelper.CreateMagesDepth > 0}, Mission: {activeMission}, Type: {missionType}, kind: {kind}, mult: {mult}");
    }

    /// Forgets the HP log state of one character ID, so a mage that reuses the ID of a dead one is logged again.
    internal static void ForgetCharacter(int charId)
    {
        HpLoggedMages.Remove(charId);
        MaxHpLogKeys.Remove(charId);
    }

    /// Clears the HP log maps on map load so reused character IDs get logged again.
    [HarmonyPatch(typeof(NetworkEvents), "OnMapLoading")]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void OnMapLoadingHpLogPatch()
    {
        HpLoggedMages.Clear();
        MaxHpLogKeys.Clear();
    }

    /// Keyed by character ID with the last logged "original -> scaled" pair. GetMaxHP runs every frame,
    /// so this keeps the transition log to one line per actual value change.
    private static readonly Dictionary<int, string> MaxHpLogKeys = new();

    /// Logs "original -> new" whenever a mage's scaled max HP changes, so the log shows directly whether and to what value the HP multipliers applied, including the unscaled case.
    private static void LogMageMaxHp(Character character, MonsterDef def, float orig, float scaled, float mult)
    {
        var key = $"{orig} -> {scaled}";
        if (MaxHpLogKeys.TryGetValue(character.ID, out var last) && last == key) return;
        MaxHpLogKeys[character.ID] = key;
        // The constructor's GetMaxHP call runs before the hp field is assigned, so a zero there means not set yet.
        var hp = character.hp > 0f ? $"current hp: {character.hp}" : "current hp: not set yet (spawn)";
        Plugin.Instance.Log.LogInfo($"Mage {character.ID} ({def.name}) max HP: {key} (mult: {mult}, {hp})");
    }

    /// <summary>
    /// Applies the minion final-arena multiplier when the minion's parent mage is a boss.
    /// </summary>
    private static float GetMinionFinalArenaMultiplier(Character character)
    {
        if (Math.Abs(Plugin.MinionHpMultiplierFinalArena.Value - 1f) < 0.001f) return 1f;
        if (character.minionParentIdx < 0 || character.minionParentIdx >= CharMgr.character.Length) return 1f;
        var parent = CharMgr.character[character.minionParentIdx];
        if (parent is not { exists: true } || !parent.boss) return 1f;
        return Plugin.MinionHpMultiplierFinalArena.Value;
    }

    /// <summary>
    /// Returns the per-player HP scaling factor: 1 + allyCount * percent, where allyCount is the number of additional players (0 solo, 1 with two players).
    /// Only applies when EnemyHpScalingPerPlayer is on.
    /// Bosses use the boss percent, everything else uses its category percent.
    /// </summary>
    private static float GetPerPlayerHpMultiplier(Character character)
    {
        if (!Plugin.EnemyHpScalingPerPlayer.Value) return 1f;

        var def = MonsterCatalog.monsterDef[character.monsterIdx];
        var gm = def.gameMonster;

        float percent;
        if (character.boss)
            percent = Plugin.BossHpPerPlayer.Value;
        else if (gm.mage)
            percent = Plugin.MageHpPerPlayer.Value;
        else if (gm.minion)
            percent = Plugin.MinionHpPerPlayer.Value;
        else if (gm.hazeBurnt)
            percent = Plugin.HazeburntHpPerPlayer.Value;
        else if (gm.mob)
            percent = Plugin.RegularEnemyHpPerPlayer.Value;
        else
            return 1f;

        if (percent <= 0f) return 1f;

        var allies = NetworkMgr.Instance?.GetAllyCount() ?? 0;
        if (allies < 0) allies = 0;
        return 1f + allies * percent;
    }

    /// <summary>
    /// Returns the configured damage multiplier for a character's category.
    /// </summary>
    private static float GetDamageMultiplier(Character character)
    {
        return GetCategory(character) switch
        {
            Category.Mage => Plugin.MageDamageMultiplier.Value,
            Category.Minion => Plugin.MinionDamageMultiplier.Value,
            Category.Mob => Plugin.RegularEnemyDamageMultiplier.Value,
            Category.Hazeburnt => Plugin.HazeburntDamageMultiplier.Value,
            _ => 1f
        };
    }

    /// <summary>
    /// Returns the configured poise multiplier for a character's category.
    /// </summary>
    private static float GetPoiseMultiplier(Character character)
    {
        return GetCategory(character) switch
        {
            Category.Mage => Plugin.MagePoiseMultiplier.Value,
            Category.Minion => Plugin.MinionPoiseMultiplier.Value,
            Category.Mob => Plugin.RegularEnemyPoiseMultiplier.Value,
            Category.Hazeburnt => Plugin.HazeburntPoiseMultiplier.Value,
            _ => 1f
        };
    }

    /// <summary>
    /// Returns the configured poise damage multiplier for a character's category.
    /// </summary>
    private static float GetPoiseDamageMultiplier(Character character)
    {
        return GetCategory(character) switch
        {
            Category.Mage => Plugin.MagePoiseDamageMultiplier.Value,
            Category.Minion => Plugin.MinionPoiseDamageMultiplier.Value,
            Category.Mob => Plugin.RegularEnemyPoiseDamageMultiplier.Value,
            Category.Hazeburnt => Plugin.HazeburntPoiseDamageMultiplier.Value,
            _ => 1f
        };
    }

    /// <summary>
    /// Returns the configured loot multiplier for a character's category.
    /// The per-type multiplier always applies to its own type; the global Enemies Loot
    /// multiplier stacks on top for every type that has its Apply Settings toggle on.
    /// </summary>
    private static float GetLootMultiplier(Character character)
    {
        var category = GetCategory(character);
        var mult = category switch
        {
            Category.Mage => Plugin.MageLootMultiplier.Value,
            Category.Minion => Plugin.MinionLootMultiplier.Value,
            Category.Mob => Plugin.RegularEnemyLootMultiplier.Value,
            Category.Hazeburnt => Plugin.HazeburntLootMultiplier.Value,
            _ => 1f
        };

        if (category != Category.None &&
            IsGlobalTweakApplied(MonsterCatalog.monsterDef[character.monsterIdx].gameMonster))
            mult *= Plugin.EnemiesLootMultiplier.Value;

        return mult;
    }

    /// <summary>
    /// Scales the run speed of mages, minions, regular enemies and hazeburnt monsters.
    /// GameMonster.GetRunSpeed is the funnel for ground run speed and jump horizontal velocity.
    /// The per-type multiplier always applies to its own type; the global Enemies Run Speed
    /// multiplier stacks on top for every type that has its Apply Settings toggle on.
    /// Hazeburnt wins over mob because hazeburnt monsters are mobs with the hazeburnt flag.
    /// </summary>
    [HarmonyPatch(typeof(GameMonster), "GetRunSpeed")]
    [HarmonyPostfix]
    // ReSharper disable InconsistentNaming
    private static void GetRunSpeedPatch(GameMonster __instance, ref float __result)
    {
        // ReSharper restore InconsistentNaming
        float mult;
        if (__instance.mage)
            mult = Plugin.MageRunSpeedMultiplier.Value;
        else if (__instance.minion)
            mult = Plugin.MinionRunSpeedMultiplier.Value;
        else if (__instance.hazeBurnt)
            mult = Plugin.HazeburntRunSpeedMultiplier.Value;
        else if (__instance.mob)
            mult = Plugin.RegularEnemyRunSpeedMultiplier.Value;
        else
            return;

        if (IsGlobalTweakApplied(__instance))
            mult *= Plugin.EnemiesRunSpeedMultiplier.Value;

        if (Math.Abs(mult - 1f) < 0.001f) return;
        __result *= mult;
    }

    /// <summary>
    /// Returns true when the Global Tweaks settings apply to this monster's type.
    /// Hazeburnt wins over mob because hazeburnt monsters are mobs with the hazeburnt flag.
    /// </summary>
    private static bool IsGlobalTweakApplied(GameMonster gm)
    {
        if (gm.mage) return Plugin.ApplyGlobalTweaksToMages.Value;
        if (gm.minion) return Plugin.ApplyGlobalTweaksToMinions.Value;
        if (gm.hazeBurnt) return Plugin.ApplyGlobalTweaksToHazeburnt.Value;
        if (gm.mob) return Plugin.ApplyGlobalTweaksToRegularEnemies.Value;
        return false;
    }

    /// <summary>
    /// Returns the configured hover speed multiplier for a monster's category.
    /// The per-type multiplier always applies to its own type; the global Enemies Hover Speed
    /// multiplier stacks on top for every type that has its Apply Settings toggle on.
    /// </summary>
    private static float GetHoverSpeedMultiplier(GameMonster gm)
    {
        float mult;
        if (gm.mage)
            mult = Plugin.MageHoverSpeedMultiplier.Value;
        else if (gm.minion)
            mult = Plugin.MinionHoverSpeedMultiplier.Value;
        else if (gm.hazeBurnt)
            mult = Plugin.HazeburntHoverSpeedMultiplier.Value;
        else if (gm.mob)
            mult = Plugin.RegularEnemyHoverSpeedMultiplier.Value;
        else
            return 1f;

        if (IsGlobalTweakApplied(gm))
            mult *= Plugin.EnemiesHoverSpeedMultiplier.Value;

        return mult;
    }

    /// <summary>
    /// Returns the configured hover accel multiplier for a monster's category.
    /// The per-type multiplier always applies to its own type; the global Enemies Hover Accel
    /// multiplier stacks on top for every type that has its Apply Settings toggle on.
    /// </summary>
    private static float GetHoverAccelMultiplier(GameMonster gm)
    {
        float mult;
        if (gm.mage)
            mult = Plugin.MageHoverAccelMultiplier.Value;
        else if (gm.minion)
            mult = Plugin.MinionHoverAccelMultiplier.Value;
        else if (gm.hazeBurnt)
            mult = Plugin.HazeburntHoverAccelMultiplier.Value;
        else if (gm.mob)
            mult = Plugin.RegularEnemyHoverAccelMultiplier.Value;
        else
            return 1f;

        if (IsGlobalTweakApplied(gm))
            mult *= Plugin.EnemiesHoverAccelMultiplier.Value;

        return mult;
    }

    /// <summary>
    /// Scales hover speed and hover accel for mages, minions, regular enemies and hazeburnt monsters.
    /// CharUpdateState.UpdateHoverCharacter reads the GameMonster.hoverSpeed and hoverAccel fields directly,
    /// so the prefix scales the fields and the postfix restores the exact original values.
    /// The per-type multipliers always apply to their own type; the global Enemies Hover multipliers
    /// stack on top for every type that has its Apply Settings toggle on. Hazeburnt wins over mob.
    /// </summary>
    private sealed class HoverFieldState
    {
        internal float Speed;
        internal float Accel;
    }

    [HarmonyPatch(typeof(CharUpdateState), "UpdateHoverCharacter")]
    [HarmonyPrefix]
    // ReSharper disable once InconsistentNaming
    private static void UpdateHoverCharacterPrefix(MonsterDef mDef, ref HoverFieldState __state)
    {
        __state = null;
        if (mDef == null || mDef.type != 1) return;
        var gm = mDef.gameMonster;
        var speedMult = GetHoverSpeedMultiplier(gm);
        var accelMult = GetHoverAccelMultiplier(gm);
        if (Math.Abs(speedMult - 1f) < 0.001f && Math.Abs(accelMult - 1f) < 0.001f) return;
        __state = new HoverFieldState { Speed = gm.hoverSpeed, Accel = gm.hoverAccel };
        gm.hoverSpeed *= speedMult;
        gm.hoverAccel *= accelMult;
    }

    [HarmonyPatch(typeof(CharUpdateState), "UpdateHoverCharacter")]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void UpdateHoverCharacterPostfix(MonsterDef mDef, HoverFieldState __state)
    {
        if (__state == null) return;
        if (mDef is not { type: 1 }) return;
        mDef.gameMonster.hoverSpeed = __state.Speed;
        mDef.gameMonster.hoverAccel = __state.Accel;
    }

    /// <summary>
    /// Scales max HP for every monster category.
    /// GameMonster.GetMaxHP is the single funnel for monster HP: spawns, mage cycle math, arena heals, checkpoint resets and the player-side HP clamp all read through it, so scaling here stays consistent everywhere.
    /// </summary>
    [HarmonyPatch(typeof(GameMonster), "GetMaxHP")]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void GetMaxHpPatch(Character character, ref float __result)
    {
        if (character == null || character.playerIdx > -1) return;
        if (character.monsterIdx < 0 || character.monsterIdx >= MonsterCatalog.monsterDef.Count) return;
        var def = MonsterCatalog.monsterDef[character.monsterIdx];
        if (def.type != 1 && def.type != 6) return;

        var orig = __result;
        var mult = GetHpMultiplier(character) * GetPerPlayerHpMultiplier(character);
        // Multipliers within 0.001 of 1 count as no scaling, so log and apply exactly the same value.
        var scaled = Math.Abs(mult - 1f) < 0.001f ? orig : orig * mult;
        if (def.gameMonster.mage) LogMageMaxHp(character, def, orig, scaled, mult);
        __result = scaled;
    }

    /// <summary>
    /// Scales max poise for every monster category.
    /// GetMaxPoise is the funnel for poise on spawn, poise regen clamps and poise refills after a stagger.
    /// </summary>
    [HarmonyPatch(typeof(GameMonster), "GetMaxPoise")]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void GetMaxPoisePatch(Character character, ref float __result)
    {
        if (character == null || character.playerIdx > -1) return;
        if (character.monsterIdx < 0 || character.monsterIdx >= MonsterCatalog.monsterDef.Count) return;
        var def = MonsterCatalog.monsterDef[character.monsterIdx];
        if (def.type != 1 && def.type != 6) return;

        var mult = GetPoiseMultiplier(character);
        if (Math.Abs(mult - 1f) < 0.001f) return;
        __result *= mult;
    }

    /// <summary>
    /// Scales the damage dealt by monsters.
    /// GameMonster.PopulateHVals is the funnel for monster attack values (melee, ranged and magic), so scaling there covers every attack type.
    /// </summary>
    [HarmonyPatch(typeof(GameMonster), "PopulateHVals")]
    [HarmonyPostfix]
    private static void PopulateHValsPatch(float[] hVals, Character character)
    {
        if (character == null || character.playerIdx > -1) return;
        var mult = GetDamageMultiplier(character);
        if (Math.Abs(mult - 1f) < 0.001f) return;

        for (var i = 0; i < hVals.Length; i++)
            hVals[i] *= mult;
    }

    /// <summary>
    /// Scales the poise damage dealt by monsters.
    /// HitManager.GetPoiseAtkVal is the funnel for poise attack values for both players and monsters.
    /// </summary>
    [HarmonyPatch(typeof(HitManager), "GetPoiseAtkVal")]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void GetPoiseAtkValPatch(Particle p, ref float __result)
    {
        if (p == null || p.owner < 0 || p.owner >= CharMgr.character.Length) return;
        var owner = CharMgr.character[p.owner];
        if (owner is not { exists: true } || owner.playerIdx > -1) return;

        var mult = GetPoiseDamageMultiplier(owner);
        if (Math.Abs(mult - 1f) < 0.001f) return;
        __result *= mult;
    }

    /// <summary>
    /// Scales the silver and material loot dropped by monsters.
    /// CharDeath.DropLoot is the funnel for all monster loot; the transpiler multiplies the silver amount (local 12, first store only, the other two stores are intermediate) and the material drop probability (local 17) by the category multiplier.
    /// Artifact and quest drops are left untouched.
    /// </summary>
    [HarmonyPatch(typeof(CharDeath), "DropLoot")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> DropLootTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        var characterField = AccessTools.Field(typeof(CharDeath), "character");
        var getLootMult = AccessTools.Method(typeof(EnemyScalingPatch), nameof(GetLootMultiplier));

        var list = new List<CodeInstruction>(instructions);
        var patched = 0;
        var silverPatched = false;
        var probPatched = false;
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].opcode != OpCodes.Stloc_S || list[i].operand is not LocalBuilder lb) continue;

            // Silver amount: the first stloc.s 12 after the base silver value is computed.
            // The two later stores of local 12 are intermediate (random roll, charm scaling), patching those would cube the multiplier.
            if (!silverPatched && lb.LocalIndex == 12)
            {
                // stack: [..., silverValue]
                list.Insert(i, new CodeInstruction(OpCodes.Ldarg_0));
                list.Insert(i + 1, new CodeInstruction(OpCodes.Ldfld, characterField));
                list.Insert(i + 2, new CodeInstruction(OpCodes.Call, getLootMult));
                list.Insert(i + 3, new CodeInstruction(OpCodes.Mul));
                i += 4; // the original stloc is now at i+4, skip past it
                silverPatched = true;
                patched++;
                continue;
            }

            // Material probability: the single stloc.s 17 after the probability is computed.
            if (!probPatched && lb.LocalIndex == 17)
            {
                // stack: [..., probability]
                list.Insert(i, new CodeInstruction(OpCodes.Ldarg_0));
                list.Insert(i + 1, new CodeInstruction(OpCodes.Ldfld, characterField));
                list.Insert(i + 2, new CodeInstruction(OpCodes.Call, getLootMult));
                list.Insert(i + 3, new CodeInstruction(OpCodes.Mul));
                i += 4; // the original stloc is now at i+4, skip past it
                probPatched = true;
                patched++;
                continue;
            }
        }

        if (patched != 2)
            Plugin.Instance.Log.LogWarning(
                $"[EnemyScalingPatch] Expected 2 loot stores in CharDeath.DropLoot, found {patched}; loot multipliers may be incomplete.");

        return list;
    }
}
