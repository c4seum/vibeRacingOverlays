# Track rejoin

## Changelog

- New widget **Track rejoin**: after a spin or a trip off the track it shows how many seconds away the next car is, in a word (*Wait*, *Look*, *Clear*) and in seconds, and when the next big enough gap comes. It is off the screen the rest of the time.

## README

**Track rejoin** appears when you are beside the track, spin, or stand still on the track, and goes away a few seconds after you are back up to speed. A short trip over a kerb doesn't count, and neither do the pits and the grid.

- **Rejoin**: *Wait*: the next car reaches you within 5 seconds. *Look*: within 10 seconds. *Clear*: no car within that time. Both limits are settings.
- **Next car**: seconds until the next car reaches you, at its own pace. Slow cars are counted a little early, because they can speed up. *none*: nobody is driving.
- **Gap in**: seconds until no car comes by for at least the look time. *-* once you drive on the track again.

The widget only tells you when cars arrive. It doesn't see where on the track they drive or what their drivers will do: keep looking yourself, the decision is yours. Cars in the pits don't count, and a car that stands still doesn't count until it drives again. *-* everywhere means there is no answer, for example because iRacing reports no other cars on the track; it does not mean the track is empty.

Settings: *Wait below*, *Look below* and *Time until a gap*. In Edit layout the widget always shows.

## To test in iRacing

- The telemetry names come from the SDK documentation: `PlayerTrackSurface` (0 = off track), `Speed`, `VelocityX` / `VelocityY` (along / across the car), `CarIdxEstTime`, `CarIdxLapDistPct`.
- Spin and stop beside the track in a practice session with traffic: does the number reach *now* when the car passes? Also just before and after the start/finish line, and with a car of another class.
- When does `PlayerTrackSurface` say off track: with two wheels on the grass, on asphalt run-off, in a gravel trap? The widget waits 1.5 s (0.5 s below 54 km/h); see `OffTime` in `TrackRejoinModule`.
- It must not appear: over kerbs, in the slowest hairpin, on the grid, when stalling at the green, in the pit lane and pit box, after a reset or tow.
- Standing on the track, facing backwards, and driving backwards.
- Under caution (everybody slow): the seconds are on the early side, but believable.
- A car whose connection drops for a moment must keep counting down (2 s), and a car that spun itself drops out after 3 s of standing still.
- Does iRacing report the position of every car, or only of the nearest ones (setting Max cars)?
