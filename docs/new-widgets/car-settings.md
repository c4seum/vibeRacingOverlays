## Changelog

- New widget **Car settings**: brake bias, TC, TC 2, ABS, anti-roll bars, engine map and fuel mixture, only what your car has. When you change one, it is shown big for a moment, with an arrow for up or down.

## README

**Car settings** shows what you can adjust from the seat, and confirms a change.

- Only what your car has is shown: brake bias, TC, TC 2, ABS, front and rear anti-roll bar (ARB), engine map, fuel mixture and throttle shape (off by default). You choose which ones, and their order.
- Change a setting and the widget shows only that one, big, with its new value and ▲ (up) or ▼ (down). The widget keeps its size and place. *Show a change for* sets how long (3 s by default).
- *Only show changes*: the widget is only on screen during those seconds.
- A setting you switched off in the list isn't shown when it changes either.
- Another car, or another setup loaded in the garage, doesn't count as a change.

## To test in iRacing

- `--dump` in a few cars (GT3, GTP, a car with cockpit anti-roll bars, a car without TC / ABS): which `dc...` values exist, and is a value missing (not 0) when the car doesn't have it? A 0 that means "not there" would show as 0.
- The numbers match iRacing's own black box, also the brake bias decimal (0.1, 0.25 or 0.5 steps) and cars where the bias is an offset instead of a percentage.
- Is `dcTractionControl` the knob drivers call TC (TC 1) in each car, and `dcTractionControl2` the other? The numbering may differ per car.
- TC or ABS switched off with an on / off button (`dcTractionControlToggle`, `dcABSToggle`, not read yet): does the value go to 0, or does the widget keep showing the old number?
- Getting in the car, a reset / tow, a pit stop, the next session and a driver swap show no change (values within 1 s after getting in are the starting point).
- Turning a knob quickly: the big value follows well enough at the default 5 Hz.
