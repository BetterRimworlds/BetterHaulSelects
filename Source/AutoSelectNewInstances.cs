/*
 * This file is part of BetterRimworlds.BetterHaulSelects, a Better Rimworlds Project.
 *
 * This file is licensed under the MIT License.
 */

using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BetterRimworlds.BetterHaulSelects;

internal static class AutoSelectNewInstancesSetting
{
    public static bool Enabled => BetterHaulSelects.Settings?.autoSelectNewInstances == true;
}

// A dropped stack is spawned through GenSpawn, but it is not a new instance:
// it was already selected (or deliberately not) before the pawn picked it up.
// Suppress auto-selection for the duration of the drop instead of trying to
// tell the two spawns apart after the fact.
internal static class AutoSelectSuppression
{
    [System.ThreadStatic]
    private static int dropDepth;

    internal static bool Active => dropDepth > 0;

    internal static void BeginDrop() => dropDepth++;

    internal static void EndDrop()
    {
        if (dropDepth > 0)
            dropDepth--;
    }
}

[HarmonyPatch]
internal static class Patch_GenSpawn_Spawn_AutoSelect
{
    private static MethodBase TargetMethod()
    {
        // The innermost overload sees the finished spawn, including derived SpawnSetup/comps.
        return AccessTools.Method(typeof(GenSpawn), nameof(GenSpawn.Spawn),
                   new[] { typeof(Thing), typeof(IntVec3), typeof(Map), typeof(Rot4), typeof(WipeMode), typeof(bool), typeof(bool) })
            ?? AccessTools.Method(typeof(GenSpawn), nameof(GenSpawn.Spawn),
                   new[] { typeof(Thing), typeof(IntVec3), typeof(Map), typeof(Rot4), typeof(WipeMode), typeof(bool) });
    }

    private static void Prefix(Thing newThing, out bool __state)
    {
        __state = AutoSelectNewInstancesSetting.Enabled && !AutoSelectSuppression.Active &&
                  newThing != null && !newThing.Spawned;
    }

    private static void Postfix(Thing __result, bool respawningAfterLoad, bool __state)
    {
        if (!__state || respawningAfterLoad || __result == null || !__result.Spawned ||
            __result.def.neverMultiSelect)
            return;

        Map currentMap = Find.CurrentMap;
        if (currentMap == null || __result.Map != currentMap)
            return;

        Selector selector = Find.Selector;
        if (selector == null)
            return;

        var selected = selector.SelectedObjectsListForReading;
        if (selected.Count == 0 || selector.IsSelected(__result) ||
            !ThingSelectionUtility.SelectableByMapClick(__result))
            return;

        Thing spawned = __result.GetInnerIfMinified();
        for (int i = 0; i < selected.Count; i++)
        {
            if (selected[i] is not Thing existing || !existing.Spawned || existing.Map != currentMap)
                continue;

            if (!SameSelectionGroup(existing.GetInnerIfMinified(), spawned))
                continue;

            UnlimitedThingSelection.SelectSpawnedThing(selector, __result);
            return;
        }
    }

    // Mirrors the matching rules used by Selector.SelectAllMatchingObjectUnderMouseOnScreen.
    private static bool SameSelectionGroup(Thing a, Thing b)
    {
        if (a == null || b == null || a.Faction != b.Faction)
            return false;

        if (a is Pawn selectedPawn && b is Pawn spawnedPawn)
        {
            if (selectedPawn.HostFaction != spawnedPawn.HostFaction)
                return false;

#if RIMWORLD13 || RIMWORLD14
            return a.def == b.def && selectedPawn.RaceProps == spawnedPawn.RaceProps;
#else
            return selectedPawn.mutant?.Def == spawnedPawn.mutant?.Def &&
                   (selectedPawn.RaceProps == spawnedPawn.RaceProps ||
                    (ModsConfig.AnomalyActive &&
                     ((a.def == ThingDefOf.Human && b.def == ThingDefOf.CreepJoiner) ||
                      (a.def == ThingDefOf.CreepJoiner && b.def == ThingDefOf.Human))));
#endif
        }

        return a.def == b.def;
    }
}
