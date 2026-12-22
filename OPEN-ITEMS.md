# Open items

Ideas, suggestions and checks that are still open (state of 2026-12-22, after v1.5.0). Strike or remove an item once it is done or dropped; new ideas go here too.

## Ideas (parked or not chosen yet)
- **Feedback button in the app**: feedback sent through a small relay (Cloudflare Worker) that creates a GitHub issue. Design agreed, deliberately parked.
- **Autostart / start minimized**, with Windows or together with iRacing.
- **FPS / load indicator**, for example in the footer, to measure the impact during a race.
- **New widgets**: Inputs (throttle, brake, steering trace), Delta bar, Radar / spotter, Flags, Trackmap, Session info.
- **Brand logos** instead of the short brand text (LAM, BMW...).
- **Pit history** from before the app was started.
- **Names option / streamer mode** (full name, initials or car number only), because of iRacing's terms on showing drivers' names.

## Technical improvements (suggested)
- **Keep the practice / qualifying fuel laps on disk**, so the "Average (P/Q)" survives restarting the app between sessions (now they only live in memory).
- **Pace lap fuel**: use a lower consumption than a normal lap (now the remaining pace lap counts at the normal rate, a bit on the safe side).
- **Hide the Fuel calculator in replays** when it is set to Show: Always (Show: In car already hides it).
- **Settings maintenance**: a settings version number with numbered migration steps; test files of earlier releases that every build loads; insert new columns next to a logical neighbour instead of at the end.
- **GitHub Actions**: the release action still runs on Node 20 (only a warning for now); update when a newer major version exists.

## To test in iRacing / with the wheel
- **Klasse and Focus**: readable at a glance while driving, FPS with all three widgets, dragging edges and corners with the mouse, 125 % and 150 % Windows scale on a real screen.
- **Soft text** in the sim, on the triple screens.
- **Wheel buttons**: short press, hold and repeat on a real button.
- **`--zorder-log`** in iRacing's display modes (full screen, windowed, borderless): do the widgets stay on top?
- **Fuel (v1.5.0)**: the P/Q average on the grid; does lap 1 count at the start (also when the green comes late); Reset average in the middle of a lap; fuel at end shows 0.00 in red when short.
- **Standings, Hide others while I qualify**: does everyone come back right after the last lone-qualifying lap (assumes iRacing's lap limit doesn't count the out lap).
- **Show: In car / In pits** when getting in and out of the car.
- **Never checked in a real session (earlier versions)**: tow detection for other cars; dragging with snapping; stint reset after a pit stop; the last lap of a timed race; the Layout / Widget menu actions and the "update other widgets?" question.

## Housekeeping
- The DEV settings from before the reset of 2026-10-27 are kept as `%APPDATA%\vibeRacingOverlays-dev\settings.before-reset-2026-10-27.json` (delete when no longer needed).
- The DEV and release apps share the preset library `Documents\vibeRacingOverlays\presets`, so presets made in one also show up in the other.
