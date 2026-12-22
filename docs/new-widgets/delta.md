## Changelog

- New widget **Delta**: your live difference to your best lap ever, your best lap of this session or your optimal lap, as a number and a bar from the middle, with an arrow that says whether you are winning or losing time right now. Optional: the lap time you are heading for.

## README

**Delta** shows whether you are faster or slower than your own reference lap.

- The number is the difference in seconds: `-0.24` (green) is faster, `+0.24` (red) is slower.
- The bar starts in the middle: to the left you are faster, to the right slower. *Bar range* (0.5, 1 or 2 s) is the difference at which it is full; with a bigger difference its end gets a triangle.
- The arrow is about this moment: ▲ you are winning time, ▼ you are losing time, no arrow means about the same.
- *Compare with*: **Best ever** (also from earlier sessions), **Session best** or **Optimal lap** (your best sectors put together).
- *Predicted lap time*: your best lap of this session plus your difference to it now. It always counts from your session best, whatever you compare with, because iRacing gives no lap time for the other two.
- "-" and no bar: iRacing has nothing to compare with yet, for example before your first timed lap.

## To test in iRacing

- `--dump` on track: `LapDeltaToBestLap`, `LapDeltaToSessionBestLap`, `LapDeltaToOptimalLap`, each with `_DD` and `_OK`, and `LapBestLapTime` exist.
- The number matches iRacing's own delta bar with the same reference (sign and size). Is *Best ever* the best lap of earlier sessions too, and *Optimal lap* the optimal lap of all time or of the session?
- "-" on the out lap, in the pits, in the garage and after a reset or tow (does `_OK` go off there?).
- The arrow: calm enough on straights, quick enough in corners (limits in `Panels/DeltaTrend.cs`: on at 0.02 s per second, off at 0.01, evened out over 0.4 s), and no wrong flash when crossing the line.
- *Predicted lap time* at the end of a lap against the real lap time; right after a new best lap it may be off for a moment if iRacing changes the reference and `LapBestLapTime` at different times. Also: does `LapBestLapTime` start empty in each new session?
