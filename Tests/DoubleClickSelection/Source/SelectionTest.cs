using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using HaulMod = BetterRimworlds.BetterHaulSelects.BetterHaulSelects;

namespace BetterRimworlds.BetterHaulSelects.SelectionTest;

public sealed class SelectionTest : GameComponent
{
    private const int Side = 15;
    private const string Tag = "[Better Haul Selects Selection Test]";
    private static readonly MethodInfo HandleMapClicks = AccessTools.Method(typeof(Selector), "HandleMapClicks");
    private static Vector2 testMousePosition;
    private readonly List<Thing> targets = new();
    private Thing nonMatchingThing;
    private int framesToWait = 5;
    private bool waitingForMouse;
    private int mouseFrames;
    private bool finished;

    public SelectionTest(Game game) { }

    public override void GameComponentUpdate()
    {
        if (finished || !GenCommandLine.CommandLineArgPassed("quicktest") ||
            !GenCommandLine.CommandLineArgPassed("better-haul-selects-test") || Find.CurrentMap == null)
            return;

        try
        {
            if (targets.Count == 0)
            {
                PrepareMap(Find.CurrentMap);
                return;
            }

            if (framesToWait-- > 0)
                return;

            if (GenCommandLine.CommandLineArgPassed("better-haul-selects-mouse"))
            {
                if (!waitingForMouse)
                {
                    waitingForMouse = true;
                    HaulMod.Settings.unlimitedDoubleClickSelection = true;
                    Vector2 point = targets[targets.Count / 2].DrawPos.MapToUIPosition();
                    Log.Message($"{Tag} Double-click at {point.x:F0}, {point.y:F0}.");
                }
                if (Find.Selector.NumSelected != targets.Count && mouseFrames++ < 1800)
                    return;

                Require(targets.All(t => Find.Selector.IsSelected(t)) && Find.Selector.NumSelected == targets.Count,
                    $"Physical double-click: expected {targets.Count}, got {Find.Selector.NumSelected}.");
            }
            else
            {
                RunAssertions();
            }
            Log.Message($"{Tag} PASS");
        }
        catch (Exception ex)
        {
            Log.Error($"{Tag} FAIL: {ex}");
        }

        finished = true;
        Application.Quit();
    }

    private void PrepareMap(Map map)
    {
        Find.TickManager.Pause();
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 20f);
        ThingDef gold = DefDatabase<ThingDef>.GetNamed("Gold");
        for (int z = 0; z < Side; z++)
        for (int x = 0; x < Side; x++)
        {
            IntVec3 cell = map.Center + new IntVec3(x - Side / 2, 0, z - Side / 2);
            map.fogGrid.Unfog(cell);
            targets.Add(GenSpawn.Spawn(gold, cell, map));
        }

        IntVec3 silverCell = map.Center + new IntVec3(Side / 2 + 1, 0, 0);
        map.fogGrid.Unfog(silverCell);
        nonMatchingThing = GenSpawn.Spawn(ThingDefOf.Silver, silverCell, map);
    }

    private void RunAssertions()
    {
        var visible = ThingSelectionUtility.MultiSelectableThingsInScreenRectDistinct(
            new Rect(0, 0, UI.screenWidth, UI.screenHeight)).ToHashSet();
        Require(targets.All(visible.Contains) && visible.Contains(nonMatchingThing),
            "Test fixture is not fully on screen.");

        var selector = Find.Selector;
        var settings = HaulMod.Settings;
        var mouseGetter = AccessTools.PropertyGetter(typeof(UI), nameof(UI.MousePositionOnUI));
        var harmony = new Harmony("BetterRimworlds.BetterHaulSelects.SelectionTest");
        bool originalSetting = settings.unlimitedDoubleClickSelection;
        bool originalAutoSelectSetting = settings.autoSelectNewInstances;

        try
        {
            Require(!originalSetting, "The setting should default to Off in a fresh profile.");
            harmony.Patch(mouseGetter, prefix: new HarmonyMethod(typeof(SelectionTest), nameof(TestMousePosition)));

            CheckDoubleClick(selector, 200, "Off");

            settings.unlimitedDoubleClickSelection = true;
            CheckDoubleClick(selector, targets.Count, "On");
            settings.autoSelectNewInstances = true;
            Map map = Find.CurrentMap;
            IntVec3 overflowCell = CellOutsideFixture(map, 2);
            map.fogGrid.Unfog(overflowCell);
            Thing overflow = GenSpawn.Spawn(ThingDefOf.Gold, overflowCell, map);
            Require(selector.IsSelected(overflow), "Auto-select could not extend an unlimited selection.");
            overflow.Destroy();
            settings.autoSelectNewInstances = false;

            selector.ClearSelection();
            foreach (Thing target in targets)
                selector.Select(target, playSound: false);
            Require(selector.NumSelected == 200, $"Normal selection: expected 200, got {selector.NumSelected}.");
            Log.Message($"{Tag} Normal selection with option On: {selector.NumSelected}/{targets.Count}.");

            settings.unlimitedDoubleClickSelection = false;
            CheckDoubleClick(selector, 200, "Off again");

            CheckAutoSelect(Find.CurrentMap, selector, settings);
        }
        finally
        {
            harmony.Unpatch(mouseGetter, HarmonyPatchType.Prefix, harmony.Id);
            settings.unlimitedDoubleClickSelection = originalSetting;
            settings.autoSelectNewInstances = originalAutoSelectSetting;
            selector.ClearSelection();
        }
    }

    private void CheckAutoSelect(Map map, Selector selector, Settings settings)
    {
        Require(!settings.autoSelectNewInstances, "Auto-select should default to Off in a fresh profile.");
        selector.ClearSelection();

        IntVec3 emptySelectionCell = map.Center + new IntVec3(Side / 2 + 2, 0, 0);
        map.fogGrid.Unfog(emptySelectionCell);
        Thing whileNothingSelected = GenSpawn.Spawn(ThingDefOf.Gold, emptySelectionCell, map);
        Require(!selector.IsSelected(whileNothingSelected), "Auto-select selected a Thing with nothing selected.");

        settings.autoSelectNewInstances = true;
        selector.Select(targets[0], playSound: false);

        IntVec3 matchingCell = map.Center + new IntVec3(Side / 2 + 3, 0, 0);
        map.fogGrid.Unfog(matchingCell);
        Thing matching = GenSpawn.Spawn(ThingDefOf.Gold, matchingCell, map);
        Require(selector.IsSelected(matching), "Auto-select did not select a matching spawned Thing.");

        IntVec3 nonMatchingCell = map.Center + new IntVec3(Side / 2 + 4, 0, 0);
        map.fogGrid.Unfog(nonMatchingCell);
        Thing nonMatching = GenSpawn.Spawn(ThingDefOf.Silver, nonMatchingCell, map);
        Require(!selector.IsSelected(nonMatching), "Auto-select selected a nonmatching spawned Thing.");

        Pawn hauler = map.mapPawns.FreeColonistsSpawned.First();
        targets[0].stackCount = 2;
        Require(hauler.carryTracker.TryStartCarry(targets[0], 1, false) == 1,
            "Could not split and pick up a test stack.");
        Require(selector.IsSelected(targets[0]) && !selector.IsSelected(hauler.carryTracker.CarriedThing),
            "Pickup should keep the original stack selected, not the carried split.");
        IntVec3 dropCell = CellOutsideFixture(map, 6);
        map.fogGrid.Unfog(dropCell);
        Require(hauler.carryTracker.TryDropCarriedThing(dropCell, hauler.carryTracker.CarriedThing.stackCount,
                ThingPlaceMode.Direct, out Thing dropped),
            "Could not drop the test stack.");
        Require(!selector.IsSelected(dropped), "Dropping a carried stack should deselect it, not auto-select it.");
        Require(hauler.carryTracker.TryStartCarry(dropped, 1, false) == 1 &&
            hauler.carryTracker.TryDropCarriedThing(matchingCell, ThingPlaceMode.Direct, out Thing merged) &&
            merged == matching && !selector.IsSelected(merged),
            "Hauling into a selected stack should deselect it after the drop.");

        IntVec3 afterDropCell = CellOutsideFixture(map, 7);
        map.fogGrid.Unfog(afterDropCell);
        Thing afterDrop = GenSpawn.Spawn(ThingDefOf.Gold, afterDropCell, map);
        Require(selector.IsSelected(afterDrop), "Auto-select stayed suppressed after the drop completed.");
        afterDrop.Destroy();

        settings.autoSelectNewInstances = false;
        IntVec3 offCell = map.Center + new IntVec3(Side / 2 + 5, 0, 0);
        map.fogGrid.Unfog(offCell);
        Thing whileOff = GenSpawn.Spawn(ThingDefOf.Gold, offCell, map);
        Require(!selector.IsSelected(whileOff), "Auto-select selected a Thing while the setting was Off.");

        Log.Message($"{Tag} Auto-select: matching selected, nonmatching and Off ignored.");
    }

    private static IntVec3 CellOutsideFixture(Map map, int offset) =>
        map.Center + new IntVec3(Side / 2 + offset, 0, 0);

    private void CheckDoubleClick(Selector selector, int expected, string setting)
    {
        selector.ClearSelection();
        // Invert MapToUIPosition's Y flip: MousePositionOnUI uses screen coordinates.
        Vector2 ui = targets[targets.Count / 2].DrawPos.MapToUIPosition();
        testMousePosition = new Vector2(ui.x, UI.screenHeight - ui.y);
        Event previousEvent = Event.current;
        try
        {
            Event.current = new Event
            {
                type = EventType.MouseDown,
                rawType = EventType.MouseDown,
                button = 0,
                clickCount = 2,
            };
            HandleMapClicks.Invoke(selector, null);
        }
        finally
        {
            Event.current = previousEvent;
        }

        int selected = targets.Count(target => selector.IsSelected(target));
        Require(selected == expected && selector.NumSelected == expected,
            $"Double-click ({setting}): expected {expected}, got {selected} matching and {selector.NumSelected} total.");
        Require(!selector.IsSelected(nonMatchingThing), "Double-click selected a nonmatching Thing.");
        Log.Message($"{Tag} Double-click ({setting}): {selected}/{targets.Count}.");
    }

    private static bool TestMousePosition(ref Vector2 __result)
    {
        __result = testMousePosition;
        return false;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
