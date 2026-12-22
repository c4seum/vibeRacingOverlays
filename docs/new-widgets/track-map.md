# Track map

## Changelog
- **New widget: Track map.** Every car on the track with its class colour and number, your own car bigger and white, the cars in the pits, the start / finish line and the sectors. The map is made from your own first clean lap on a track and kept for next time; until then (or by choice) the lap is a straight line.

## README
**Track map** shows where everyone is on the track. Your own car is the big white one. The others have their class colour, and a shape per class (from the fastest class: round, square, square with a bar below, square with two bars; without a number: round, square, diamond, triangle). Cars in the pits are open rings next to the track. The thick white line is start / finish, the arrow shows the driving direction and the thin lines are the sectors.

iRacing doesn't provide a map, so the app draws it from your own driving: drive **one clean lap**, from line to line without leaving the track, spinning, stopping or visiting the pits, and the map is there. It is kept per track for all later sessions. Until then you see a straight line from start to finish; you can also choose that with *Display*.

*Orientation* and *Rotation* turn the map. *Car numbers* shows them for all cars, your class or only you. Where cars are close together there isn't room for every number: you, the two cars ahead and behind, and your class go first, the others become a dot. *Cars in the pits* and *Sectors* can be switched off.

## To test in iRacing
- After the first clean lap the map appears, in the right shape and **not mirrored**, north up. The module works out itself which way `YawNorth` counts (from the steering); if the map is a mirror image, that is the place to look (`TrackMapModule`, `leftGrows`).
- The sign of `VelocityY` (assumed + = left, used for the drift angle): a wrong sign gives slightly wrong corners and a bigger closing error (`Error` in the file; below 0.01 is good).
- `PlayerTrackSurface` stays "on track" for a whole normal lap (also past the pit entry and exit); otherwise no lap ever counts.
- A lap with an off, a spin or a pit visit gives no map.
- The map is there right away in the next session on the same track (file `measured\trackmap <track>.json` in the settings folder; delete it, with the app closed, to measure again). Another layout of the same track has its own map.
- An oval, a very short and a very long track (Nordschleife), and a track that crosses itself (Suzuka).
- Cars are where they should be, also around the line; the cars in the pits (rings are always on the inside of the lap, not on the real pit side).
- FPS with the widget on and off in a full multiclass field.
