# Pit assist

## Changelog

- New widget **Pit assist**: counts down the metres to your pit box, shows your speed against the pit limit and whether the limiter is on, and warns when you are too fast, forgot the limiter or drove past your box. It is only on screen from the pit entry until just after the exit.

## README

**Pit assist** appears when you turn into the pit entry and goes away 3 seconds after the pit exit.

- **Status line**: where you are (pit entry, pit lane, in the box, pit exit). A warning takes its place: *TOO FAST*, *LIMITER OFF*, *PAST THE BOX*, or *LIMITER ON* when it is still on after the exit.
- **To box**: the distance to your pit box, in bigger steps while it is far away and per metre from 50 m. It gets a colour from 50 m (*Countdown stands out from*). *Past box* counts how far you went too far, *OK* means you stand in your box. After your stop it shows *-*.
- **Limit 60**: your speed, with the limit of this track as its label. Yellow at the pit entry: still above the limit. Red in the pit lane: more than 1 km/h over it.
- **Limiter**: *ON*, *OFF*, or *-* when it isn't known whether your car has one. iRacing doesn't tell, so the app remembers it per car from the first time you use the limiter; before that there is no *LIMITER OFF* warning.
- **Throttle** and **Clutch** (off by default): the pedals, for driving away from the box.

Settings: *Status line*, *Speed unit* (km/h or mph), *Countdown stands out from (m)*, and the order and on / off of the values. In Edit layout the widget always shows.

## To test in iRacing

- The pit entry: does the widget appear early enough? It follows iRacing's "approaching pits" surface, which can start late (or on the racing line) on some tracks. And does it go away after the exit, without coming back on the way out?
- The countdown: 0 m when the car stands right in its box? The distance is measured along the track (`DriverPitTrkPct`), so it can differ a little from the pit lane, most where the lane runs through a corner. Try a track where the box is past the start/finish line.
- *OK* appears when standing in the box (`PlayerCarInPitStall`), also a little too far forward or back; does iRacing set it only in your own box?
- The limit: the same number as iRacing shows, also at a track with a limit in mph; no *TOO FAST* while driving on the limiter, and a warning before iRacing gives a penalty (`Tolerance` in `PitAssistModule`, 1 km/h).
- The limiter: *ON* / *OFF* follows the button (`EngineWarnings` 0x10), a car without a limiter keeps *-*, and the next session still knows the car has one.
- Clutch: 100% = pressed.
- A drive-through, a tow to the box, getting out and back in, and starting a practice session in the box.
