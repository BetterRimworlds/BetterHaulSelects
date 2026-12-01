/*
 * This file is part of BetterRimworlds.LegacyHaulDeselect, a Better Rimworlds Project.
 *
 * This file is licensed under the MIT License.
 */

using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BetterRimworlds.LegacyHaulDeselect;

internal static class UnlimitedThingSelection
{
    [ThreadStatic]
    internal static Selector ActiveSelector;

    internal static bool Enabled => LegacyHaulDeselect.Settings?.unlimitedDoubleClickSelection == true;

    internal static void SelectSpawnedThing(Selector selector, Thing thing)
    {
        var previous = ActiveSelector;
        if (Enabled)
            ActiveSelector = selector;
        try
        {
            selector.Select(thing, playSound: false, forceDesignatorDeselect: false);
        }
        finally
        {
            ActiveSelector = previous;
        }
    }
}

[HarmonyPatch(typeof(Selector), "SelectAllMatchingObjectUnderMouseOnScreen")]
internal static class Patch_Selector_SelectAllMatchingObjectUnderMouseOnScreen
{
    private static void Prefix(Selector __instance, out Selector __state)
    {
        __state = UnlimitedThingSelection.ActiveSelector;
        if (UnlimitedThingSelection.Enabled)
            UnlimitedThingSelection.ActiveSelector = __instance;
    }

    private static void Finalizer(Selector __state)
    {
        UnlimitedThingSelection.ActiveSelector = __state;
    }
}

[HarmonyPatch]
internal static class Patch_Selector_SelectInternal
{
    private const int VanillaLimit = 200;

    private static MethodBase TargetMethod()
    {
        // RimWorld 1.3 has an extra clearShelfOnAdd argument.
        return AccessTools.Method(typeof(Selector), "SelectInternal", new[] { typeof(object), typeof(bool), typeof(bool) })
            ?? AccessTools.Method(typeof(Selector), "SelectInternal", new[] { typeof(object), typeof(bool), typeof(bool), typeof(bool) });
    }

    private static int SelectionLimit(Selector selector, object obj)
    {
        return obj is Thing && ReferenceEquals(UnlimitedThingSelection.ActiveSelector, selector)
            ? int.MaxValue
            : VanillaLimit;
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = new List<CodeInstruction>(instructions);
        int limitIndex = code.FindIndex(instruction => instruction.LoadsConstant(VanillaLimit));
        if (limitIndex < 0 || code.FindLastIndex(instruction => instruction.LoadsConstant(VanillaLimit)) != limitIndex)
            throw new InvalidOperationException("Could not identify the 200-object cap in Selector.SelectInternal.");

        // Keep any branch labels on the first replacement instruction.
        code[limitIndex].opcode = OpCodes.Ldarg_0;
        code[limitIndex].operand = null;
        code.Insert(limitIndex + 1, new CodeInstruction(OpCodes.Ldarg_1));
        code.Insert(limitIndex + 2, CodeInstruction.Call(typeof(Patch_Selector_SelectInternal), nameof(SelectionLimit)));
        return code;
    }
}
