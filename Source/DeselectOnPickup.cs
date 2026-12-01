/*
 * This file is part of BetterRimworlds.LegacyHaulDeselect, a Better Rimworlds Project.
 *
 * Copyright © 2026 Theodore R. Smith
 * Author: Theodore R. Smith <hopeseekr@gmail.com>
 *   GPG Fingerprint: D8EA 6E4D 5952 159D 7759  2BB4 EEB6 CE72 F441 EC41
 *   https://github.com/BetterRimworlds/BetterRimworlds.LegacyHaulDeselect
 *
 * This file is licensed under the MIT License.
 */

using System;
using HarmonyLib;
using Verse;

namespace BetterRimworlds.LegacyHaulDeselect;

internal static class DeselectOnPickupSetting
{
    public static bool Enabled => LegacyHaulDeselect.Settings == null || LegacyHaulDeselect.Settings.deselectOnPickup;
}

[HarmonyPatch(typeof(Pawn_CarryTracker), nameof(Pawn_CarryTracker.TryStartCarry),
    new[] { typeof(Thing), typeof(int), typeof(bool) })]
public static class Patch_TryStartCarry
{
    public static void Postfix(Pawn_CarryTracker __instance, int __result)
    {
        if (!DeselectOnPickupSetting.Enabled)
            return;

        // Only deselect what was picked up, not the original stack left on the map after a split.
        if (__result > 0 && __instance.CarriedThing != null && Find.Selector.IsSelected(__instance.CarriedThing))
        {
            Find.Selector.Deselect(__instance.CarriedThing);
        }
    }
}

// Ensures that when carried items are placed down, merged, or dropped, they do not
// carry over any old selection brackets from when they were in transit.
[HarmonyPatch(typeof(Pawn_CarryTracker), nameof(Pawn_CarryTracker.TryDropCarriedThing),
    new[] { typeof(IntVec3), typeof(ThingPlaceMode), typeof(Thing), typeof(Action<Thing, int>) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
public static class Patch_TryDropCarriedThing
{
    public static void Postfix(bool __result, ref Thing resultingThing)
    {
        // A dropped stack may have just joined a matching selection, or merged
        // into a stack already selected on the ground. Neither is in transit.
        if (!DeselectOnPickupSetting.Enabled || AutoSelectNewInstancesSetting.Enabled)
            return;

        if (__result && resultingThing != null && Find.Selector.IsSelected(resultingThing))
        {
            Find.Selector.Deselect(resultingThing);
        }
    }
}
