# Radar

## Changelog
- **New widget: Radar.** Shows which side a car is on and how far it overlaps yours, as bars left and right (also as two separate widgets, for the edges of a triple screen) or as a compact radar with the cars ahead and behind. It disappears when nobody is around.

## README
**Radar**: is there somebody next to me?

- *Side bars*: a lane on the left and on the right of your own car. A bar appears when a car is next to you and moves with the overlap: level with your own car mark = side by side. Yellow: it overlaps up to half a car; red: more than that. Two cars on the same side give two bars and a "2".
- *Radar*: the same around your own car, plus the cars ahead and behind as lines across the full width.
- *Side* (side bars): Both, Left or Right. For a bar at each edge of your screen or on your side monitors, add the widget twice: one with Left, one with Right.
- *Distance ahead* and *Distance behind*: how much track the widget covers.
- The widget is only on screen when there is a car to show (in Edit layout always).
- iRacing only tells left or right, not how far to the side. When it isn't certain which car is on that side (two cars arriving at the same moment), the whole lane lights up with a frame: somebody is there, the place is unknown.

## To test in iRacing
- `CarLeftRight` has the expected values (0 off, 1 clear, 2 left, 3 right, 4 both, 5 two left, 6 two right), also with iRacing's own spotter voice switched off.
- At what overlap iRacing switches left / right on and off, and whether the bar then starts near the end of your own car mark (the app assumes a car of 4.8 m; `RadarModule.CarLength`).
- The bar's place through corners and side by side (`CarIdxLapDistPct` of other cars can lag a little), and whether it moves calmly (steps of 0.25 m).
- The right car gets the bar when one car is replaced by another, and with cars on both sides.
- Pit lane and pit box: cars on the track next to the pit lane don't show, and nothing shows in your own box.
- The widget appears in time and doesn't blink (it stays half a second after the last car).
- Two widgets (Left and Right) on the side monitors: visible from the corner of your eye? FPS with a car alongside.
