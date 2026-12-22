# Open items

Ideas, suggestions and checks that are still open (state of 2026-12-22, after v1.5.0). Strike or remove an item once it is done or dropped; new ideas go here too.

## Ideas (parked or not chosen yet)
- **Feedback button in the app**: feedback sent through a small relay (Cloudflare Worker) that creates a GitHub issue. Design agreed, deliberately parked.
- **Autostart / start minimized**, with Windows or together with iRacing.
- **FPS / load indicator**, for example in the footer, to measure the impact during a race.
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

## To test in iRacing: the 17 new widgets and the improvements of 2026-12-22
Only tested with the demo, simulated laps and (Tires) recordings so far. Also: the FPS impact with many of these widgets on at the same time.

### Inputs
- Throttle, brake and clutch go to 0 and 100 in the right direction (clutch: 100 = pedal pressed; iRacing's own value is the other way round).
- Steering left shows "L" and goes up in the trace.
- `BrakeABSactive`: the yellow part shows up when ABS works, in a car with ABS. In a car without ABS nothing yellow should appear.
- Gear "R" and "N"; speed equal to the car's own dash.
- The trace is empty after getting out of the car and starts again when you get back in; no jump after a reset or in the next session.
- FPS with the widget on and off, at 20 and 60 Hz, also with a wide trace.

### Delta
- `--dump` on track: `LapDeltaToBestLap`, `LapDeltaToSessionBestLap`, `LapDeltaToOptimalLap`, each with `_DD` and `_OK`, and `LapBestLapTime` exist.
- The number matches iRacing's own delta bar with the same reference (sign and size). Is *Best ever* the best lap of earlier sessions too, and *Optimal lap* the optimal lap of all time or of the session?
- "-" on the out lap, in the pits, in the garage and after a reset or tow (does `_OK` go off there?).
- The arrow: calm enough on straights, quick enough in corners (limits in `Panels/DeltaTrend.cs`: on at 0.02 s per second, off at 0.01, evened out over 0.4 s), and no wrong flash when crossing the line.
- *Predicted lap time* at the end of a lap against the real lap time; right after a new best lap it may be off for a moment if iRacing changes the reference and `LapBestLapTime` at different times. Also: does `LapBestLapTime` start empty in each new session?

### Sectors
- `--dump`: `SplitTimeInfo` > `Sectors` has `SectorStartPct` for each sector, also on an oval (1 or 2 sectors) and the Nordschleife.
- The lap total against iRacing's own lap time: the same to a few thousandths? The sector times against iRacing's own sector display.
- The colours: the first timed lap has none, a faster sector gets purple.
- An off track (1x): sector and lap turn grey. The incident may be counted a moment after leaving the track; right before a sector limit it then counts for the next sector.
- Out lap, pit stop, reset to the pits (practice) and tow (race): no wrong times, no purple.
- Rolling start: the pace lap doesn't count, lap 1 does. This uses `SessionState` = racing; check that it is that in practice and offline testing too, otherwise nothing counts there.
- Practice to qualifying to race: the times start empty.
- Watching a replay during a session: no strange times.

### Corner speed
- `Speed`, `Brake`, `LapDistPct` and `PlayerTrackSurface` while driving: the result appears just after the slowest point, and the speeds match the car's own dash.
- Corner count on a known track: which corners are missed (fast kinks) or merged. The limits are `Drop` (9 km/h) and `MergeM` (80 m) in `CornerSpeedModule`.
- *Drive one clean lap* goes away at the line after the first whole lap, also in a race (lap 1 after a rolling start) and in qualifying.
- An off-track, a 1x and a full course caution keep a lap out of the reference. An incident iRacing only counts after the line is not seen for the lap before.
- The next session of the same event, and a restart of the app: corners and best lap are there right away.
- An oval: which speed drops it takes as corners; flat out it says *No corners found*.

### Track map
- After the first clean lap the map appears, in the right shape and **not mirrored**, north up. The module works out itself which way `YawNorth` counts (from the steering); if the map is a mirror image, that is the place to look (`TrackMapModule`, `leftGrows`).
- The sign of `VelocityY` (assumed + = left, used for the drift angle): a wrong sign gives slightly wrong corners and a bigger closing error (`Error` in the file; below 0.01 is good).
- `PlayerTrackSurface` stays "on track" for a whole normal lap (also past the pit entry and exit); otherwise no lap ever counts.
- A lap with an off, a spin or a pit visit gives no map.
- The map is there right away in the next session on the same track (file `measured\trackmap <track>.json` in the settings folder; delete it, with the app closed, to measure again). Another layout of the same track has its own map.
- An oval, a very short and a very long track (Nordschleife), and a track that crosses itself (Suzuka).
- Cars are where they should be, also around the line; the cars in the pits (rings are always on the inside of the lap, not on the real pit side).
- FPS with the widget on and off in a full multiclass field.

### Radar
- `CarLeftRight` has the expected values (0 off, 1 clear, 2 left, 3 right, 4 both, 5 two left, 6 two right), also with iRacing's own spotter voice switched off.
- At what overlap iRacing switches left / right on and off, and whether the bar then starts near the end of your own car mark (the app assumes a car of 4.8 m; `RadarModule.CarLength`).
- The bar's place through corners and side by side (`CarIdxLapDistPct` of other cars can lag a little), and whether it moves calmly (steps of 0.25 m).
- The right car gets the bar when one car is replaced by another, and with cars on both sides.
- Pit lane and pit box: cars on the track next to the pit lane don't show, and nothing shows in your own box.
- The widget appears in time and doesn't blink (it stays half a second after the last car).
- Two widgets (Left and Right) on the side monitors: visible from the corner of your eye? FPS with a car alongside.

### Faster class
- Multiclass race: the gap is the same as in the Relative, and *Here in* counts down believably. Different classes gain time in different parts of the lap; if the countdown jumps around, the window of 8 seconds (`Window` in `FasterClassModule`) has to be longer.
- At the start/finish line (you and the other car): no short warning for a car that isn't closing in, and no jump in *Here in*.
- Being lapped by your own class: *Laps you* appears, and doesn't for a car on your lap.
- The start of a race, a car leaving the pits right behind you, your own pit stop, and a tow.
- A replay or spectating: iRacing's class lap times are missing there, then the laps driven decide which class is faster.

### Flags
- Which bits iRacing really sets, against its own flag display: local yellow (`Yellow` / `YellowWaving`), full course caution, blue, debris, white, checkered, and the player's black, furled black and repair flags (session flags and `CarIdxSessionFlags`).
- Green at a standing and a rolling start, after a caution, and that it doesn't come back at odd moments (it follows `Green` and `GreenHeld` coming on, or a yellow or red going away while they are on).
- White on the last lap: does it stay on the whole lap or only at the line?
- The checkered flag going away 10 s after the finish, in a race and in practice / qualifying.
- A strip as long as the screen: compare the FPS with and without it while a flag is out.

### Track rejoin
- The telemetry names come from the SDK documentation: `PlayerTrackSurface` (0 = off track), `Speed`, `VelocityX` / `VelocityY` (along / across the car), `CarIdxEstTime`, `CarIdxLapDistPct`.
- Spin and stop beside the track in a practice session with traffic: does the number reach *now* when the car passes? Also just before and after the start/finish line, and with a car of another class.
- When does `PlayerTrackSurface` say off track: with two wheels on the grass, on asphalt run-off, in a gravel trap? The widget waits 1.5 s (0.5 s below 54 km/h); see `OffTime` in `TrackRejoinModule`.
- It must not appear: over kerbs, in the slowest hairpin, on the grid, when stalling at the green, in the pit lane and pit box, after a reset or tow.
- Standing on the track, facing backwards, and driving backwards.
- Under caution (everybody slow): the seconds are on the early side, but believable.
- A car whose connection drops for a moment must keep counting down (2 s), and a car that spun itself drops out after 3 s of standing still.
- Does iRacing report the position of every car, or only of the nearest ones (setting Max cars)?

### Duel
- Race: the gap is the same as the interval in the Standings (a tenth of difference now and then is possible), and the lap times are the same as iRacing's, also for a car far away from you (iRacing may not send its last lap; then the widget's own timing over the line is used).
- The trend and the *Catch* lap in a real fight: does the prediction come often enough, and is it right? The limits are in `DuelModule.Predict`.
- The lap numbers (L14...) are the same as iRacing's, also after a rolling start and after a tow.
- A pit stop of you and of the opponent, with a pit box before and after the line: *PIT* at the right laps, and no trend until 3 clean laps later.
- An opponent who leaves, a short connection loss, and *Closest* with a car right ahead and right behind: it shouldn't go back and forth.
- The finish: the gap at the line stays there during the cooldown lap.

### Pit assist
- The pit entry: does the widget appear early enough? It follows iRacing's "approaching pits" surface, which can start late (or on the racing line) on some tracks. And does it go away after the exit, without coming back on the way out?
- The countdown: 0 m when the car stands right in its box? The distance is measured along the track (`DriverPitTrkPct`), so it can differ a little from the pit lane, most where the lane runs through a corner. Try a track where the box is past the start/finish line.
- *OK* appears when standing in the box (`PlayerCarInPitStall`), also a little too far forward or back; does iRacing set it only in your own box?
- The limit: the same number as iRacing shows, also at a track with a limit in mph; no *TOO FAST* while driving on the limiter, and a warning before iRacing gives a penalty (`Tolerance` in `PitAssistModule`, 1 km/h).
- The limiter: *ON* / *OFF* follows the button (`EngineWarnings` 0x10), a car without a limiter keeps *-*, and the next session still knows the car has one.
- Clutch: 100% = pressed.
- A drive-through, a tow to the box, getting out and back in, and starting a practice session in the box.

### Pit rejoin
- Your own stop: after it, once you are up to speed, *Pit lane* shows *measured* with a believable value (a drive past the pits against a stop, minus standing still). It takes one clean lap before the stop.
- The gaps and names around you after a stop against what the widget said just before the pit entry, also in multiclass.
- Stops of others: does *from others* appear after three stops in your class? It needs `CarIdxLapDistPct`, `CarIdxOnPitRoad` and `CarIdxTrackSurface` for cars far away.
- A stop with repairs, a drive-through and a tow must not change the measured value.
- A track where the pit lane is much shorter or longer than the track next to it: does the distance (`LapDistPct`) keep running in the pit lane?
- The defaults of 2.5 L/s and 20 s for tires are guesses: check them with a common car, and which cars change tires while refuelling.
- After a tow in a race, standing in the box, and a driver change.

### Tires
What iRacing's telemetry does was taken from recordings (`.ibt`) of GT3 and LMP3 races and practice of November and December 2026, and those were played through the widget's calculations. The live telemetry should be the same, but was not seen yet:

- A race stop with new tires: the values appear when the stop starts, PREV comes on per tire while the crew works, and Laps goes to 0.
- A stop without tires, or with two: no PREV on the tires that stay, their laps go on.
- Driving off before the crew is done: tires that weren't changed keep their laps. A tire counts as changed when its box in the pit menu goes off during the stop, so switching a box off yourself while the crew works would count too.
- A tow in a race: do the laps and PREV follow the tires that the crew changes?
- Practice: back to the pits and out again gives new tires (PREV, 0 laps). Not checked with Active Reset.
- Another kind of car (oval, open wheel) and changing between dry and wet tires.
- Hot above 110 °C, Cold below 50 °C and Low tread below 50 % as defaults: the recorded averages were 70 to 95 °C, with 64 % the lowest tread.

### Fuel delta
- `FuelLevel` while driving: how steady is it? The module evens it out over 0.25 s and compares at every 1% of the lap. The number should not flicker between two values on a straight.
- The number stays near 0 during a normal lap once a few laps are driven, and does not jump at the line (`LapDistPct` goes from 1 to 0 there).
- At the end of a lap the difference matches *Last* minus the average in the Fuel calculator (within about 0.02 L).
- "-" in the pit lane, on the out lap and after a reset or tow, and values again from the next line crossing.
- Race start: lap 1 is measured, with a standing and a rolling start, against "vs P/Q avg".
- *To finish* in a timed race: the target is set at the line and stays the same for the lap. Does it agree with the Fuel calculator (same margin)?
- The file `fuel-profile <car>@<track>.json` is written after a valid lap and used again after restarting the app.

### Car settings
- `--dump` in a few cars (GT3, GTP, a car with cockpit anti-roll bars, a car without TC / ABS): which `dc...` values exist, and is a value missing (not 0) when the car doesn't have it? A 0 that means "not there" would show as 0.
- The numbers match iRacing's own black box, also the brake bias decimal (0.1, 0.25 or 0.5 steps) and cars where the bias is an offset instead of a percentage.
- Is `dcTractionControl` the knob drivers call TC (TC 1) in each car, and `dcTractionControl2` the other? The numbering may differ per car.
- TC or ABS switched off with an on / off button (`dcTractionControlToggle`, `dcABSToggle`, not read yet): does the value go to 0, or does the widget keep showing the old number?
- Getting in the car, a reset / tow, a pit stop, the next session and a driver swap show no change (values within 1 s after getting in are the starting point).
- Turning a knob quickly: the big value follows well enough at the default 5 Hz.

### Weather
- `--dump` on track: `TrackTempCrew`, `AirTemp`, `RelativeHumidity`, `TrackWetness`, `Precipitation`, `WindVel`, `WindDir` and `YawNorth` exist and have sensible values, also in a dry session (`TrackWetness` = 1, not 0) and in the garage.
- `Precipitation` and `RelativeHumidity` are 0..1 (not 0..100).
- **Direction of the wind**: `WindDir` is taken as where the wind comes FROM, `YawNorth` as the heading, both in radians clockwise from north. Set a strong north wind in a test session and compare with iRacing's own weather screen: driving north must say Headwind with the arrow down. If it is reversed or mirrored, change it in `WeatherModule.Build`.
- The arrow through corners: calm enough at 2 Hz.
- Trends: is 0.3 °C, 2 % humidity and 3 % rain in 10 / 5 minutes a good dead zone, or does the crew's track temperature jump more than that by itself?
- Rain: the wetness words and the amber from Damp on fit what you see, and the 5 minute trend turns soon enough when a shower eases.

### Data blocks
- `--dump`: `dcBrakeBias` is a percentage (54.2) in most cars. Between 20 and 100 the block adds "%"; other values are shown without it. Check a few cars, also one without adjustable bias (must be "-").
- Lap: the number during the pace lap, on lap 1 and after the finish of a race on laps (stays at 12/12) and on time.
- Time left: 0:00 while the last lap of a timed race is on, and "-" in a session without a time limit.
- Fuel, position and incidents after getting out of the car (Show = Always): fuel "-", the rest keeps its last value.
- Incidents in a team race: the app reads your own count, while the limits may count for the team (the header bar does the same).

### Standings and Relative, new options
- Tires (`CarIdxTireCompound`): in a dry race the tire column of the Default preset stays away; when cars change to wets it appears and it leaves a minute after everyone has the same again. In multiclass: iRacing numbers the compounds per car, so check that classes on their normal dry tires count as "the same". If not, the column just stays visible.
- Class names: check that a class named after its car (for example a one-make class) stays readable in "Color + class name" (long names end in "...").
- License, iRating and gain: in the Relative, the gain should equal "iRating change (est.)" in Standings.
- Relative with columns that differ per session type: they switch when the event goes from qualifying to the race.

### Send refuel to iRacing
Everything below was only tested with a fake sender; no message was ever sent to iRacing.

- In the car, press the hotkey: does the amount appear in the pit menu (F-key black box) and does the widget say "Pit fuel set: .. L"? How long does "Sending" stay?
- Does it work while driving, in the pit lane and in the pit box, and are the tires, tear-off and fast repair unchanged?
- With iRacing set to gallons: is the confirmation still right? (In recorded races `PitSvFuel` is in litres: 45.00 set, 44.8 L added.)
- An amount bigger than the room left in the tank: does iRacing keep it or lower it?
- A car with a fuel limit (`DriverCarMaxFuelPct` below 1): is the maximum right?
- With *No refuel needed*, the pit menu must stay as it was.
- Out of the car, in the garage and in a replay: nothing may be sent.
- If iRacing runs as administrator and the app doesn't, Windows blocks the message: the widget must then say "Pit fuel NOT set".

### Fuel calculator: laps in race
Checked by replaying five recorded one-hour races (own car real, leader simulated); not yet seen live.

- On the grid and the pace lap of a timed race: the whole race plus the rest of the pace lap, about the same as Kapps. The first two or three laps may show a few laps too many (iRacing's own lap time estimate is fast), not too few.
- Compare with Kapps next to each other at the same line crossing: laps to go, average, refuel (ours includes the safety margin), fuel at the end.
- Multiclass and being lapped: only checked with calculated examples.

### Switch layouts automatically
- An event with practice, qualifying and race: one switch per session, also when iRacing closes and opens the sim in between (the last session counts for up to 2 minutes while iRacing is away).
- Getting in and out of the car with a rule for each: the switch comes about 2 seconds later; is that quick enough, and is the redraw not noticeable when leaving the pits?
- Triple screens waking up or switching off: the layout may only change when the number of screens stays different for 5 seconds. Three screens combined into one by the graphics driver count as 1 screen.

## Housekeeping
- The DEV settings from before the reset of 2026-10-27 are kept as `%APPDATA%\vibeRacingOverlays-dev\settings.before-reset-2026-10-27.json` (delete when no longer needed).
- The DEV and release apps share the preset library `Documents\vibeRacingOverlays\presets`, so presets made in one also show up in the other.
