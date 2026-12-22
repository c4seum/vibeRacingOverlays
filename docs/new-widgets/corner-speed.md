# Corner speed

## Changelog

- New widget **Corner speed**: the lowest speed and the speed at braking of the corner you just drove, with the difference with your best lap. Optional list of the last corners, in km/h or mph. It learns the corners of a track from your own laps.

## README

**Corner speed** shows how you drove the last corner, right after you accelerate out of it:

- **Corner**: its number, counted from the start line. This is the widget's own count, so it can differ from the official turn numbers. Two low points within 80 m (a tight chicane) count as one corner, and a bend where you lose less than about 9 km/h doesn't count.
- **Lowest**: your lowest speed in the corner, and **Lowest +/-**: the difference with your best lap. Green with a + is faster, red with a - is slower.
- **Braking**: your speed when you put the brake down for this corner, with its own difference. A corner without braking shows *-*.

On a new track or with another car it first says *Drive one clean lap*: that lap shows where the corners are, and from the next lap on you see the differences. Corners and your best lap are kept per car and track, so next time they are there right away. The numbers stay the same during a session. If the first lap had an extra slow moment (traffic, a mistake), the corners are corrected once, at the start of a next session, when you have driven at least three clean laps.

*Best lap* is your fastest clean lap with this car on this track while the app was running, also from earlier sessions. Clean means: a whole lap without pits, off-track, incident or full course caution.

Settings: *Speed unit*, *Show corner list* with *Corners in the list*, and the order and on / off of the big values and the columns of the list. To start over for a track, close the app and delete the file `corners <car>@<track>.json` in the folder `measured` next to the app's settings (`%APPDATA%\vibeRacingOverlays`).

## To test in iRacing

- `Speed`, `Brake`, `LapDistPct` and `PlayerTrackSurface` while driving: the result appears just after the slowest point, and the speeds match the car's own dash.
- Corner count on a known track: which corners are missed (fast kinks) or merged. The limits are `Drop` (9 km/h) and `MergeM` (80 m) in `CornerSpeedModule`.
- *Drive one clean lap* goes away at the line after the first whole lap, also in a race (lap 1 after a rolling start) and in qualifying.
- An off-track, a 1x and a full course caution keep a lap out of the reference. An incident iRacing only counts after the line is not seen for the lap before.
- The next session of the same event, and a restart of the app: corners and best lap are there right away.
- An oval: which speed drops it takes as corners; flat out it says *No corners found*.
