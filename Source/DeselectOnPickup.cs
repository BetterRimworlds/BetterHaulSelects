/*
 * This file is part of BetterRimworlds.BetterHaulSelects, a Better Rimworlds Project.
 *
 * Copyright © 2026 Theodore R. Smith
 * Author: Theodore R. Smith <hopeseekr@gmail.com>
 *   GPG Fingerprint: D8EA 6E4D 5952 159D 7759  2BB4 EEB6 CE72 F441 EC41
 *   https://github.com/BetterRimworlds/BetterRimworlds.BetterHaulSelects
 *
 * This file is licensed under the MIT License.
 */

using System;
using HarmonyLib;
using Verse;

namespace BetterRimworlds.BetterHaulSelects;

internal static class DeselectOnPickupSetting
{
    public static bool Enabled => BetterHaulSelects.Settings == null || BetterHaulSelects.Settings.deselectOnPickup;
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
//
// Vanilla uses both overloads: the count one for hauling, the other for gizmos
// and mods. They are independent implementations, so patch both.
internal static class CarriedDropSelection
{
    public static void Begin() => AutoSelectSuppression.BeginDrop();

    public static void End() => AutoSelectSuppression.EndDrop();

    public static void AfterDrop(bool result, Thing resultingThing)
    {
        if (!DeselectOnPickupSetting.Enabled)
            return;

        if (result && resultingThing != null && Find.Selector.IsSelected(resultingThing))
        {
            Find.Selector.Deselect(resultingThing);
        }
    }
}

[HarmonyPatch(typeof(Pawn_CarryTracker), nameof(Pawn_CarryTracker.TryDropCarriedThing),
    new[] { typeof(IntVec3), typeof(ThingPlaceMode), typeof(Thing), typeof(Action<Thing, int>) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
public static class Patch_TryDropCarriedThing_WholeStack
{
    public static void Prefix() => CarriedDropSelection.Begin();

    public static void Finalizer() => CarriedDropSelection.End();

    public static void Postfix(bool __result, ref Thing resultingThing) =>
        CarriedDropSelection.AfterDrop(__result, resultingThing);
}

[HarmonyPatch(typeof(Pawn_CarryTracker), nameof(Pawn_CarryTracker.TryDropCarriedThing),
    new[] { typeof(IntVec3), typeof(int), typeof(ThingPlaceMode), typeof(Thing), typeof(Action<Thing, int>) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
public static class Patch_TryDropCarriedThing_PartialStack
{
    public static void Prefix() => CarriedDropSelection.Begin();

    public static void Finalizer() => CarriedDropSelection.End();

    public static void Postfix(bool __result, ref Thing resultingThing) =>
        CarriedDropSelection.AfterDrop(__result, resultingThing);
}
