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

using UnityEngine;
using Verse;

namespace BetterRimworlds.LegacyHaulDeselect;

public class Settings : ModSettings
{
    public bool deselectOnPickup = true;
    public bool unlimitedDoubleClickSelection;
    public bool autoSelectNewInstances;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref deselectOnPickup, "brw.BetterRimworlds.LegacyHaulDeselect.deselectOnPickup", true);
        Scribe_Values.Look(ref unlimitedDoubleClickSelection, "brw.BetterRimworlds.LegacyHaulDeselect.unlimitedDoubleClickSelection", false);
        Scribe_Values.Look(ref autoSelectNewInstances, "brw.BetterRimworlds.LegacyHaulDeselect.autoSelectNewInstances", false);
    }

    public void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard listing_Standard = new Listing_Standard();
        listing_Standard.Begin(inRect);

        listing_Standard.CheckboxLabeled("Deselect items when picked up?", ref deselectOnPickup);
        listing_Standard.CheckboxLabeled("Select more than 200 matching things on double-click?", ref unlimitedDoubleClickSelection,
            "Double-click selects matching things on screen, not across the entire map. The normal limit still applies to manual selection.");
        listing_Standard.CheckboxLabeled("Automatically select newly spawned copies of selected things?", ref autoSelectNewInstances,
            "Adds matching things that spawn on the current map while at least one match is still selected.");

        listing_Standard.End();

        LegacyHaulDeselect.Settings.deselectOnPickup = deselectOnPickup;
    }
}
