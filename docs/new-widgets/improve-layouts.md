# Switching layouts automatically

## Changelog
- **Added:** layouts can switch by themselves (*Layout > Switch automatically...*): rules choose the layout by session type (practice, qualifying, race), in or out of the car, and the number of screens. Off by default.

## README
**Switch layouts automatically.** Open *Layout > Switch automatically...*, add rules and switch it on. A rule says: in this session, in or out of the car, with this many screens, use this layout. The first rule in the list that fits counts, so put the most specific one on top. When no rule fits, the layout stays as it is. A layout you choose yourself stays until another rule starts to fit. Nothing switches while *Edit layout* is on. The window shows the situation now and marks the rule that fits; the bottom bar of the app shows which rule is active, or that you chose the layout by hand.

Session type and in / out of the car only count with iRacing, not with the demo race. A rule with only a number of screens also works without iRacing (for example 3 screens at home, 1 on a laptop). Warmup and Offline Testing count as practice.

## To test in iRacing
- An event with practice, qualifying and race: one switch per session, also when iRacing closes and opens the sim in between (the last session counts for up to 2 minutes while iRacing is away).
- Getting in and out of the car with a rule for each: the switch comes about 2 seconds later; is that quick enough, and is the redraw not noticeable when leaving the pits?
- Triple screens waking up or switching off: the layout may only change when the number of screens stays different for 5 seconds. Three screens combined into one by the graphics driver count as 1 screen.

## Technical notes (DEVELOPMENT.md / CLAUDE.md)
- `Core/LayoutRules.cs`: `LayoutRules.Match` (pure function) and `LayoutSwitcher` (waiting times, and when to switch: only when another rule starts to fit). `OverlayManager.TickAutoLayout` asks it 4 times a second, and does nothing while the option is off. `UI/LayoutRulesWindow.cs` is the window.
- `AppSettings.AutoLayout` / `LayoutRules` are only in the settings file once used. The rules are tracked by undo, the switches aren't. `ApplyState` now also restores settings that are left out of the file while they have no value.
