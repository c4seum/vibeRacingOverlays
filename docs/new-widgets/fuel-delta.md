## Changelog

- New widget **Fuel delta**: the fuel of this lap so far against a target (your average, what you may use to reach the finish, or your own number), as litres and a bar from the middle, with marks for the use that gives you one lap more or one lap less.

## README

**Fuel delta** shows during the lap whether you use more or less fuel than planned.

- The number is the difference up to this point of the lap: `-0.10` (green) is 0.10 L less than the target, `+0.10` (red) is more. White means on target (within 1%). It starts at 0 at every line crossing.
- *Target*: **Average** (your last 10 valid laps; in a race, until your first race lap is done, the average of practice and qualifying), **To finish** (what you may use per lap to reach the finish without another stop) or **Own value**.
- With *To finish*, **OK** means your average is already low enough, and **PIT** means a stop is needed: you would have to use more than 20% less than your average.
- The bar goes to the left when you use less and to the right when you use more. It is full at 10% of the target; beyond that its end gets a triangle, and the number still shows the real difference.
- The marks **+1 lap** and **-1 lap**: when the bar is past a mark at the end of the lap, that lap's use makes your fuel last a lap more, or a lap less. A mark only shows when it is within 10% of the target.
- *Projected lap*: what you used so far plus your average for the rest of the lap.
- *Safety margin*: litres that stay in the tank. Give it the same value as in your Fuel calculator.
- Fuel isn't used evenly over a lap. The app learns from your valid laps how much is normally gone at each place, and remembers that per car and track. Until the first valid lap it counts evenly, so the number can be off during that lap.
- "-" means there is nothing to compare: the lap to the first line crossing, the pit lane and the out lap, after a reset, before the green, or no average yet.

## To test in iRacing

- `FuelLevel` while driving: how steady is it? The module evens it out over 0.25 s and compares at every 1% of the lap. The number should not flicker between two values on a straight.
- The number stays near 0 during a normal lap once a few laps are driven, and does not jump at the line (`LapDistPct` goes from 1 to 0 there).
- At the end of a lap the difference matches *Last* minus the average in the Fuel calculator (within about 0.02 L).
- "-" in the pit lane, on the out lap and after a reset or tow, and values again from the next line crossing.
- Race start: lap 1 is measured, with a standing and a rolling start, against "vs P/Q avg".
- *To finish* in a timed race: the target is set at the line and stays the same for the lap. Does it agree with the Fuel calculator (same margin)?
- The file `fuel-profile <car>@<track>.json` is written after a valid lap and used again after restarting the app.
