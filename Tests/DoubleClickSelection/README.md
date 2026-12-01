# In-game double-click selection regression

This separate test mod runs in RimWorld 1.7 with Core, Harmony, and the installed
LegacyHaulDeselect build. It is not included in releases.

From the repository root, build and install the test mod:

```sh
game=/rimworld/1.7-steam
dotnet build Tests/DoubleClickSelection/Source/DoubleClickSelectionTest.csproj \
  -c Release -p:RimWorldInstall="$game"
install -Dm644 Tests/DoubleClickSelection/DoubleClickSelectionTest/About/About.xml \
  "$game/Mods/DoubleClickSelectionTest/About/About.xml"
```

In a **fresh, disposable** RimWorld profile, enable Harmony, Core,
LegacyHaulDeselect, and LegacyHaulDeselect Selection Test, in that order.
Run the game with `-savedatafolder=/absolute/path/to/profile -quicktest
-legacy-haul-selection-test`. The test generates a colony, spawns 225 visible
gold stacks and one silver stack, and sends a synthetic left double-click to
RimWorld's map click handler. It checks the real selection counts with the
option Off, On, and Off again. It also verifies the silver is excluded and
direct selection still stops at 200. It also checks that auto-select can extend
an unlimited selection, ignores nonmatching spawns, keeps a split remainder
selected during pickup, and handles both haul drops and merges.

The game exits after logging `[LegacyHaulDeselect Selection Test] PASS` or
`FAIL` with the assertion details.

To verify the native input path instead of the synthetic event, add
`-legacy-haul-selection-mouse` and double-click the center gold stack when the
test prints its screen coordinates.
