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

    public override void ExposeData()
    {
        Scribe_Values.Look(ref deselectOnPickup, "brw.BetterRimworlds.LegacyHaulDeselect.deselectOnPickup", true);
    }

    public void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard listing_Standard = new Listing_Standard();
        listing_Standard.Begin(inRect);

        listing_Standard.CheckboxLabeled("Deselect items when picked up?", ref deselectOnPickup);

        listing_Standard.End();

        LegacyHaulDeselect.Settings.deselectOnPickup = deselectOnPickup;
    }
}
