<p align="center"><img src="assets/logo.png" alt="vibeRacingOverlays logo" width="160"></p>

# vibeRacingOverlays

vibecoding easy to run iRacing overlays.

vibeRacingOverlays shows live race information on top of iRacing: standings, relative, a fuel calculator and 17 more widgets, from a track map to tires. Each overlay is a widget that you can place, size and style yourself. The app is built to cost as little FPS as possible. It works directly with iRacing, without SimHub or any other program.

## Features

- **Lightweight:** widgets only redraw when something changes, and you set how often each widget may update. When nothing changes, a widget costs nothing.
- **Widgets you arrange yourself:** drag them anywhere on any screen (triple screens work too), resize them by dragging an edge or with the mouse wheel, and choose the style, font, rows and columns per widget. What you switch on decides how small a widget can get; nothing ever disappears because of the size.
- **Single class and multiclass automatically:** the app recognizes the session type and adjusts the standings and relative on its own, with the official iRacing class colors.
- **Layouts:** save complete sets of widgets, for example "Sprint" and "Endurance", and switch between them, even while driving.
- **Presets:** save the settings of a widget and reuse them in every layout.
- **Live preview:** see the effect of each setting immediately, with live iRacing data or a built-in demo race (single class or multiclass). You can set everything up without iRacing running.
- **Reset buttons:** undo a change per setting, per section, or for a whole widget.
- **Dark and light theme** for the app itself.

## Widgets

### Standings
The classification of your session.
- Top of the field plus a window around your own position, so you always see yourself.
- In multiclass sessions: a block per class with class name, class color, fastest lap, strength of field and number of cars. You choose how many rows your own class and the other classes get.
- Columns you can turn on and off and reorder. Every column has a fixed width that fits its content (it follows the font size and the chosen format); in the Classic style only the driver name's width is yours to set, and "Column spacing" sets the space between the columns.
  - position and positions gained or lost since the start;
  - car number, driver name, car brand, license and safety rating, iRating;
  - estimated iRating change;
  - gap to the leader, interval to the car ahead, last lap (purple for fastest in class, green for a personal best), best lap;
  - pit status (in the pits, towed, out lap, number of stops), laps in the current stint, laps completed and tire compound.
- Many columns have a format of their own, for example lap times with 3, 2 or 1 decimals, iRating as 4567 or 4.5k, and license as A3.48, A3.4 or only the letter. Numbers always line up neatly in their column.
- Header bar with the items you choose, in your order: session type, class, laps (or an estimate for timed races), time, track and air temperature (°C and/or °F, with a road and a wind icon), humidity (with a drop icon), strength of field and number of cars, split into a left and a right group.
- **Separate settings for practice & qualifying and for the race:** rows, columns, header and formats can differ per session type (for example 3 decimals and best laps in qualifying, gaps with 1 decimal in the race). The widget switches automatically; colors and size are shared.
- **Hide others while I qualify** (Practice & qualifying > Content): in a qualifying session the widget shows only your own row while you are out on track, without your position, gap and interval, so the others don't distract you. Everyone is back the moment you set your last lap time (with 2 timed laps: when the second one is in; in a session without a lap limit: your first lap after the checkered), or as soon as you are in the pit lane or out of the car. Practice is not affected.

### Relative
The cars directly around you on track, with the time difference to each.
- You choose the number of cars ahead and behind.
- Columns that are also in the standings (driver name, license, iRating, last lap) have the same formats there.
- Header bar with the items you choose: laps, time, track and air temperature, humidity, the clock (real or sim time) and your incidents with the limits of the event (for example 5x/17x/25x: next penalty and disqualification).
- Colors show whether a car is a lap ahead of you or a lap down.
- In multiclass sessions, class color bars and car numbers in the class color.
- Pit and tow status per car.
- Cars in the pits are shown in grey, so you see at a glance who isn't racing you. With **Cars in the pits: Dim row** the whole row fades (car number, license and class color too); only the PIT badge stays bright.
- Optional columns: last lap and laps in the current stint.

In the Standings and the Relative:
- **Class**: in multiclass sessions the class shows as a colour bar, as a wider symbol (one piece for the fastest class, two for the next, up to four) or with the class name. Choose it at Columns > Class.
- **License, iRating and gain**: one column with the license, the iRating and, in a race, the estimated iRating gain or loss. Use it instead of the separate columns when you want a narrower widget.
- **Tire compound > Hide if all same**: the column is only there while cars on track have different tires (and a minute longer).
- **Columns per session type**: a table below the column list. Tick per column whether it shows in practice & qualifying and in the race. For Standings these are the same switches as in the column list of each session type; order and formats stay separate there.

### Fuel calculator
How much fuel you use and need.
- In the styles Klasse and Focus you choose and order the big values, the rows and the columns yourself, with a fuel bar if you like. In the Classic style there are two layouts (Content > Layout): **Table**, in the style of the Relative and Standings (header bar with the clock, fuel level and laps in race big, then a row per estimate with columns L/lap, laps, refuel, stops and fuel at the end), and **Classic**, the original free layout with big values. "Value font size" scales the whole widget. In Table the header bar can be turned off (Header bar > Show header bar); hotkey confirmations then show for 2 s in place of the fuel level and laps labels.
- Fuel level, laps left in the race and the time of day.
- Consumption per lap based on your average (last 10 laps), your last lap, the average of your last N laps (you choose N, 2 to 50), the average since your last pit stop, or a value you set yourself. You choose which of these rows show and in which order (Estimates: the list with the arrows).

- For each: how many laps your fuel lasts, how much you need to refuel to finish (with an adjustable safety margin), how many pit stops that takes with your tank size, and how much will be left at the finish (never below 0: when you are short it shows 0.00 in red, and what you are short of is the refuel amount). These values are updated once a lap, when you cross the line (and when you leave the pit lane), so they don't tick while you drive; fuel level and laps in race stay live.
- *Laps in Race* follows the iRacing rules for lap races, timed races and races with both a lap and a time limit (whichever comes first). The race ends when the overall leader finishes, also in multiclass; you finish the next time you cross the line after that. Lap times are based on your recent clean laps and those of the leader (pit, out and caution laps don't count).
- A PIT indicator that warns when you need to stop.
- Laps with a pit stop, refuel or caution are left out of the average.
- **Race: practice / qualifying average** (Estimates): on the grid, during the pace lap and lap 1, when the race has no lap of its own yet, the Average row ("Average (P/Q)") uses your average of practice and qualifying with the same car on the same track, also when iRacing restarts the sim between those sessions. That way you already see how much fuel the race needs while you grid. Before the start, *Laps in Race* includes the rest of the pace lap. The race average itself starts when you cross the line at the green: the pace lap is not in it, and lap 1 is its first lap.
- **Reset average** (a hotkey) sets the counter to 0 but keeps the start of the lap you are driving: that lap counts in full at the line, not just the part after the reset.

**Send the refuel amount to iRacing.** One press puts the calculated amount in iRacing's pit menu, so you don't have to type it. Two things are needed, both off by default:

1. *Send refuel to iRacing* in the settings of the Fuel calculator (Content).
2. A key or wheel button for *Send refuel to iRacing* in the Hotkeys menu (block Fuel calculator).

What is sent is the *Refuel* amount for your average, safety margin included, in whole litres: rounded up and at most a full tank. iRacing also ticks its own fuel box then. Nothing else in the pit menu changes, and nothing is ever sent without a press.

It only works in the car, with the Fuel calculator on screen, because that is where you see the outcome:

- **Pit fuel set: 47 L**: checked, the amount is in the pit menu.
- **Pit fuel already 47 L**: it was in the menu already, nothing was sent.
- **Set 40 L, not 47**: the pit menu changed, but to another amount.
- **Pit fuel NOT set** or **NOT confirmed**: check the pit menu yourself.
- **No refuel needed** / **No refuel amount**: nothing was sent, so an amount that was already in the pit menu stays there.
- **Would send 47 L**: the demo, nothing is sent.

### Inputs
**Inputs** shows what your feet and hands do. The trace runs from left (the past) to right (now): green is the throttle, the thicker red line is the brake, and where ABS works the brake line is yellow and thicker again. The bars show how far each pedal is pressed, in percent; the name under the brake bar changes to *ABS* while it works.

Choose the parts and their order in the *Content* card: trace, throttle, brake and clutch bar, gear, speed (km/h or mph) and steering angle. Extra width goes to the trace. For a small widget with only bars, switch the trace off. *Trace length* sets how many seconds it shows; the clutch and the steering wheel can get a line in the trace too (steering: middle = straight ahead, up = left, the edges are half a turn).

This widget moves all the time, so it redraws more often than the others (20 times a second). A lower *Refresh rate* costs less; the trace stays complete.

### Delta
**Delta** shows whether you are faster or slower than your own reference lap.

- The number is the difference in seconds: `-0.24` (green) is faster, `+0.24` (red) is slower.
- The bar starts in the middle: to the left you are faster, to the right slower. *Bar range* (0.5, 1 or 2 s) is the difference at which it is full; with a bigger difference its end gets a triangle.
- The arrow is about this moment: ▲ you are winning time, ▼ you are losing time, no arrow means about the same.
- *Compare with*: **Best ever** (also from earlier sessions), **Session best** or **Optimal lap** (your best sectors put together).
- *Predicted lap time*: your best lap of this session plus your difference to it now. It always counts from your session best, whatever you compare with, because iRacing gives no lap time for the other two.
- "-" and no bar: iRacing has nothing to compare with yet, for example before your first timed lap.

### Sectors
**Sectors** shows how each part of your lap went. The app measures the sector times itself, at iRacing's own sector limits.

- **Purple block**: your fastest of this session. It is about your own times: iRacing gives no sector times of other drivers.
- **Green** with a minus: faster than what you compare with, but not your fastest. **Yellow** with a plus: slower.
- **White name and whole seconds**: the sector you are in now. The time gets its decimals and difference when the sector is done.
- **Grey**: the sectors still to come show your previous lap. A grey difference in this lap means the time doesn't count as a best one: you were in the pit lane, got an incident, or drove under a full course caution or before the start.
- After the line the finished lap stays in view for 8 seconds.
- *Compare with*: **Best lap** (the sectors of your fastest lap) or **Best sectors** (your fastest time in each sector, also from different laps). With Best sectors a faster sector is always purple, so a sector is never green; the lap can be purple with a plus: your fastest lap, but slower than your best sectors together.
- *Lap total*: the lap time, and while driving the differences of the sectors done so far added up.
- "-": nothing measured yet, or nothing to compare with yet. After a reset, a tow or getting out, timing starts again at the next sector limit, and the lap time at the start / finish line.
- Your best times start empty in every session.

### Corner speed
**Corner speed** shows how you drove the last corner, right after you accelerate out of it:

- **Corner**: its number, counted from the start line. This is the widget's own count, so it can differ from the official turn numbers. Two low points within 80 m (a tight chicane) count as one corner, and a bend where you lose less than about 9 km/h doesn't count.
- **Lowest**: your lowest speed in the corner, and **Lowest +/-**: the difference with your best lap. Green with a + is faster, red with a - is slower.
- **Braking**: your speed when you put the brake down for this corner, with its own difference. A corner without braking shows *-*.

On a new track or with another car it first says *Drive one clean lap*: that lap shows where the corners are, and from the next lap on you see the differences. Corners and your best lap are kept per car and track, so next time they are there right away. The numbers stay the same during a session. If the first lap had an extra slow moment (traffic, a mistake), the corners are corrected once, at the start of a next session, when you have driven at least three clean laps.

*Best lap* is your fastest clean lap with this car on this track while the app was running, also from earlier sessions. Clean means: a whole lap without pits, off-track, incident or full course caution.

Settings: *Speed unit*, *Show corner list* with *Corners in the list*, and the order and on / off of the big values and the columns of the list. To start over for a track, close the app and delete the file `corners <car>@<track>.json` in the folder `measured` next to the app's settings (`%APPDATA%\vibeRacingOverlays`).

### Track map
**Track map** shows where everyone is on the track. Your own car is the big white one. The others have their class colour, and a shape per class (from the fastest class: round, square, square with a bar below, square with two bars; without a number: round, square, diamond, triangle). Cars in the pits are open rings next to the track. The thick white line is start / finish, the arrow shows the driving direction and the thin lines are the sectors.

iRacing doesn't provide a map, so the app draws it from your own driving: drive **one clean lap**, from line to line without leaving the track, spinning, stopping or visiting the pits, and the map is there. It is kept per track for all later sessions. Until then you see a straight line from start to finish; you can also choose that with *Display*.

*Orientation* and *Rotation* turn the map. *Car numbers* shows them for all cars, your class or only you. Where cars are close together there isn't room for every number: you, the two cars ahead and behind, and your class go first, the others become a dot. *Cars in the pits* and *Sectors* can be switched off.

### Radar
**Radar**: is there somebody next to me?

- *Side bars*: a lane on the left and on the right of your own car. A bar appears when a car is next to you and moves with the overlap: level with your own car mark = side by side. Yellow: it overlaps up to half a car; red: more than that. Two cars on the same side give two bars and a "2".
- *Radar*: the same around your own car, plus the cars ahead and behind as lines across the full width.
- *Side* (side bars): Both, Left or Right. For a bar at each edge of your screen or on your side monitors, add the widget twice: one with Left, one with Right.
- *Distance ahead* and *Distance behind*: how much track the widget covers.
- The widget is only on screen when there is a car to show (in Edit layout always).
- iRacing only tells left or right, not how far to the side. When it isn't certain which car is on that side (two cars arriving at the same moment), the whole lane lights up with a frame: somebody is there, the place is unknown.

### Faster class
**Faster class** appears when a faster car that is closing in is within the warning time (5 seconds by default) behind you.

- **Class**: the name in the class colour, with the class mark. *Faster class* is a car of a quicker class, *Laps you* a car of your own class that is a lap or more ahead. **+2**: two more of these cars are right behind it.
- **Gap**: how many seconds it is behind you, the same value as in the Relative. It stands out from 1 second on.
- **Here in**: when it reaches you if it keeps closing in as fast as in the last 8 seconds. *-* means it isn't closing in right now, or hasn't been measured long enough.

The widget stays for a moment while the car passes. A car that comes closer and then keeps the same pace goes away after a while (15 seconds, or 30 when it is within 2 seconds) and comes back when it closes in further. Cars in the pits don't count, and there are no warnings while you are in the pits or before the start.

Settings: *Warning time*, *Own class lapping you*, *Only in races* and *Time until it reaches you*. In Edit layout the widget always shows.

### Flags
Shows which flag counts for you right now, always with its word, so you never depend on the colour alone. Without a flag the widget is not on screen (in *Edit layout* you see an empty flag, so you can place it).

- **Show as**: *Block* (a big flag with its word), *Bar* (a small flag and the word on one line), *Edge* (a strip in the colours of the flag for the top or bottom of the screen) or *Side edge* (the same upright, for the left or right). To make a strip as long as your screen, choose *Size: Own size*, set the width or height and anchor it to the edge. Want strips on more than one edge? Add the widget more than once.
- **Minimum time**: a flag stays on screen at least this long (3 seconds), so it doesn't flicker.
- **Flags**: switch off what you don't want to see. When several flags count, the highest in the list is shown: your own penalties and damage first, then red, yellow and debris, then blue, checkered, white and green.

Green only shows for a moment: at the start, and when the track goes green again. The checkered flag goes away 10 seconds after you finish.

*Edge* is a strip and not a frame around the whole screen: a see-through window over the whole screen can cost FPS, also where it is empty.

### Track rejoin
**Track rejoin** appears when you are beside the track, spin, or stand still on the track, and goes away a few seconds after you are back up to speed. A short trip over a kerb doesn't count, and neither do the pits and the grid.

- **Rejoin**: *Wait*: the next car reaches you within 5 seconds. *Look*: within 10 seconds. *Clear*: no car within that time. Both limits are settings.
- **Next car**: seconds until the next car reaches you, at its own pace. Slow cars are counted a little early, because they can speed up. *none*: nobody is driving.
- **Gap in**: seconds until no car comes by for at least the look time. *-* once you drive on the track again.

The widget only tells you when cars arrive. It doesn't see where on the track they drive or what their drivers will do: keep looking yourself, the decision is yours. Cars in the pits don't count, and a car that stands still doesn't count until it drives again. *-* everywhere means there is no answer, for example because iRacing reports no other cars on the track; it does not mean the track is empty.

Settings: *Wait below*, *Look below* and *Time until a gap*. In Edit layout the widget always shows.

### Duel
**Duel** puts you next to one opponent of your own class: the car ahead, the car behind, or whichever of the two is closest (*Opponent*). Of the two rows, the car that is ahead is on top.

- **Gap**: the seconds between you, live. *+1L*: a lap or more apart.
- **Last 3 laps / Last 5 laps**: what you won (+) or lost (-) on this opponent in those laps, measured at the start / finish line. Plus is always good for you, also against the car behind. Only complete racing laps count: lap 1, laps with a pit stop and laps under caution don't, so after a stop it starts over and shows *-* until there are 3 (or 5) laps again.
- **Catch**: the lap on which the car behind reaches the car ahead: you your opponent (green), or your opponent you (orange). It only shows with a steady trend. *Now*: it is happening. *No*: not before the end of the race. *-*: no steady trend.
- **Lap times**: the last laps of both, in a race the same laps below each other. *PIT*: a lap with a pit stop.

After overtaking, the widget goes on with the next car. Every car is timed all the time, so a new opponent has a trend of its own right away.

In practice and qualifying nobody races each other on track: there the opponent is the car one place faster or slower, the gap is the difference between your fastest laps, and the trend and the catch are left out.

Settings: *Opponent*, *Last laps* (1 to 5), and the order and on / off of the big values and the columns.

### Pit assist
**Pit assist** appears when you turn into the pit entry and goes away 3 seconds after the pit exit.

- **Status line**: where you are (pit entry, pit lane, in the box, pit exit). A warning takes its place: *TOO FAST*, *LIMITER OFF*, *PAST THE BOX*, or *LIMITER ON* when it is still on after the exit.
- **To box**: the distance to your pit box, in bigger steps while it is far away and per metre from 50 m. It gets a colour from 50 m (*Countdown stands out from*). *Past box* counts how far you went too far, *OK* means you stand in your box. After your stop it shows *-*.
- **Limit 60**: your speed, with the limit of this track as its label. Yellow at the pit entry: still above the limit. Red in the pit lane: more than 1 km/h over it.
- **Limiter**: *ON*, *OFF*, or *-* when it isn't known whether your car has one. iRacing doesn't tell, so the app remembers it per car from the first time you use the limiter; before that there is no *LIMITER OFF* warning.
- **Throttle** and **Clutch** (off by default): the pedals, for driving away from the box.

Settings: *Status line*, *Speed unit* (km/h or mph), *Countdown stands out from (m)*, and the order and on / off of the values. In Edit layout the widget always shows.

### Pit rejoin
**Pit rejoin** answers one question: where do I come out if I stop at the next chance?

- **Pit exit**: *Clear* when the nearest car at the pit exit, ahead or behind and of any class, is at least 3 seconds away (setting), *Tight* from half of that, *Traffic* when it is closer.
- **Pos now / Pos after**: your class position now and right after the stop. Cars that still have to stop count where they are now, so late in a round of stops the real position is usually better.
- **Time lost**: the pit lane plus the time you stand still. In the pit lane it is what is still left of it.
- **The line**: the track at the pit exit with you in the middle, cars behind on the left and cars ahead on the right, in their class colour. The coloured part is the distance that has to be free. Above it the nearest car on both sides, with *+1L* for a car a lap ahead of you and *-1L* for one a lap behind.
- **Pit lane**: what the pit lane costs, and where that number comes from: *own value* (your setting), *from others* (three or more stops of your class) or *measured* (your own stops). **Stop**: the time standing still.

Set it up once per car: the *Fill rate* (litres of a stop divided by the seconds it took), the *Tire time*, and whether tires and fuel go at the same time. In a race the fuel is what you need to finish, as in the Fuel calculator.

"-" means there is no honest answer: before the start, under a full course caution, after the flag, during a tow, or in the first laps while your fuel use isn't known. The first time you are in the pit lane of a track it can also be "-", because the app hasn't seen the pit exit yet. In practice and qualifying there is no position and no fuel to finish the race with: only the pit lane and the tires count.

### Tires
**Tires** shows your four tires where they are on the car: front at the top, left tires on the left.

- **Measured**: iRacing doesn't give tire values while you drive. It measures them when a pit stop starts, or when you go back to the pits in practice. The header says how many laps you had done then; "-" means nothing has been measured in this session yet (at the start of a race too).
- **PREV** on a tire: it was fitted after the measurement, so the temperature and tread next to it are of the tire that came off. After a stop with new tires that is what you see until the next stop. Without PREV the picture shows how much tread is left.
- **Temp**: the average carcass temperature. Red with ▲ = hot, amber with ▼ = cold; where that starts is up to you (*Hot above*, *Cold below*), because it differs per car.
- **Tread %**: how much is left of the most worn part; red with `!` below *Low tread below*.
- **Laps**: laps on the tire that is on the car now. This one does count while you drive, for each tire apart, so also when you change only two. "-": the app was started after the tire was fitted.
- *Inner, middle and outer*: three temperatures and three tread values across each tire, with the outer edge on the outside, as on the car. Underlined: the value the sign is about.
- *Content*: which values you see, their order, and °C or °F.

### Fuel delta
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

### Car settings
**Car settings** shows what you can adjust from the seat, and confirms a change.

- Only what your car has is shown: brake bias, TC, TC 2, ABS, front and rear anti-roll bar (ARB), engine map, fuel mixture and throttle shape (off by default). You choose which ones, and their order.
- Change a setting and the widget shows only that one, big, with its new value and ▲ (up) or ▼ (down). The widget keeps its size and place. *Show a change for* sets how long (3 s by default).
- *Only show changes*: the widget is only on screen during those seconds.
- A setting you switched off in the list isn't shown when it changes either.
- Another car, or another setup loaded in the garage, doesn't count as a change.

### Weather
**Weather** shows what the weather and the track are doing.

- **Track** and **Air**: the temperatures, in °C, °F or both. **Rain** and **Humidity** in percent.
- **Surface**: how wet the track is, in iRacing's seven steps: Dry, Mostly dry, Damp (very lightly wet), Lightly wet, Wet (moderately wet), Very wet, Soaked (extremely wet). From Damp on it is amber.
- The triangle behind a value is its trend: ▲ (amber) it went up, ▼ (green) it went down, with how much; `=` means about the same. Amber is usually slower (a hotter or wetter track), green usually faster. Temperatures and humidity are compared with 10 minutes ago, rain and wetness with 5 minutes ago. Nothing there: not measured long enough yet; a trend starts after half that time and starts over in each session.
- **Wind on the car**: the arrow shows where the air goes, seen from your seat, with up as the nose of your car: ↓ is a headwind, ↑ a tailwind, → wind from the left. While you aren't in the car it says where the wind comes from (*Wind from SW*). Speed in km/h, mph or m/s.
- *Content*: which values you see, their order and their units.
- With *Own size* the shape follows the box: a column, a grid or one row.
- "-": iRacing doesn't give the value.

### Data blocks
**Data blocks** shows the values you choose, each in its own block.

- *Content*: which blocks you see, their order and their format. There are 20: position (class or overall), lap, laps to go, time, clock, fuel, laps of fuel left, fuel per lap, incidents and limits, brake bias, last and best lap, gap to the class leader and to the cars ahead and behind, track and air temperature, humidity, strength of field and cars.
- *Columns*: how many blocks go next to each other. 0 = automatic: up to four in one row, more in an even grid. With *Own size* the automatic grid follows the shape of your box.
- *Key block*: the one block that stands out, or none.
- *Lap* is your own lap; in a race with the length of the race behind it (`≈` = estimated, in a race on time).
- *Gaps* are within your class. In practice and qualifying they compare best laps.
- *Last lap* turns green and says *Own best* on your best lap, and purple with *Class best* on the fastest lap of the class.
- *Laps of fuel left* uses your average. It turns amber below two laps and red below one, unless it is enough to finish.
- "-": there is no value now, or your car doesn't have it (brake bias).

## Installation

1. Download the latest version from the [Releases](../../releases) page:
   - **vibeRacingOverlays-Setup-x.y.z.exe**: installer (recommended). It installs for your Windows user only, so no administrator rights are needed. It adds a Start menu shortcut and, optionally, a desktop shortcut.
   - **vibeRacingOverlays-x.y.z-portable.zip**: a single exe that runs without installing.
2. Start vibeRacingOverlays.
3. Set iRacing to **windowed** or **borderless** mode, so the widgets can be drawn on top of it.

Requirements: Windows 10 or 11 (64-bit). Nothing else needs to be installed.

Windows SmartScreen may show "Windows protected your PC" the first time, because the app isn't code-signed. Click **More info** and then **Run anyway**.

What changed in each version is in the [changelog](CHANGELOG.md). Older versions stay available on the [Releases](../../releases) page, so you can always go back to a previous one.

## Getting started

1. **Choose a data source** at the top: *Auto* uses iRacing when it's running and otherwise the demo race. *iRacing* and *Demo* force one source.
2. **Add widgets** with **+ Add** (Standings, Relative or Fuel calculator). Tick a widget in the list to show it, untick it to hide it.
3. **Click a widget** in the list to open its settings. The preview shows the result right away. Use **Side by side** to put the preview next to the settings.
4. **Place your widgets:** press **Edit layout** (or its hotkey, see below), drag the widgets to where you want them, and drag an edge or corner (or use the mouse wheel) to resize them. Hold Ctrl to keep the proportions and Shift to switch off snapping. Widgets in the Classic style only resize with the mouse wheel. Press it again when you're done. Outside edit mode, clicks go straight through the widgets to iRacing.
   - The **Position** panel (next to the widget settings, or below the preview in *Side by side*) sets the position of the selected widget exactly. In edit layout mode, clicking a widget on screen selects it.
   - **Anchoring & positioning:** pick the **screen** and one of the 9 **anchors** (corners, edges, centre). The widget moves into that corner or edge, and the **X/Y offsets** are measured from there towards the middle of the screen. Use the ‹ › buttons or the arrow keys (1 px, with Shift 10 px). An anchored widget stays put when it gets bigger: a widget in the bottom right corner grows up and to the left. Dragging a widget keeps its anchor and updates the offsets.
   - **Lock** a widget so it can't be dragged or resized by accident. Its edit frame turns grey and shows *LOCKED*. **Lock all** / **Unlock all** do the whole layout at once.
   - **Snapping:** a dragged widget snaps to the edges and corners of other widgets and of the screen. **Snap distance** is how close you have to get, **snap margin** the space kept between widgets and from the screen edge. Hold **Shift** while dragging to place a widget freely.
   - Screens are remembered as *Left*, *Middle* and *Right*, so a layout lands on the same screen on another PC with the same setup. If that screen isn't there, the widget shows on the main screen.
5. **Layouts** are what you use: the layout selected in the list is the active one, and every change (also to its widgets) is kept automatically, there's nothing to save. Switch with the list (or a hotkey, see below). The buttons below the list **add** a new, empty layout, **rename** (✎), **duplicate** (a copy with all its widgets) or **delete** (🗑) the active one. A widget you add appears in the centre of the main screen.
6. **The Layout menu** (top bar): **New empty layout**, **New layout from preset** (a preset is only ever loaded into a new layout, so it never overwrites one you work with), **Rename**, **Delete**, **Save as preset** / **Save to preset** (store the active layout), **Manage presets** (rename / delete) and **Export / Import layout** (files to share or for another PC; an imported layout becomes a preset, you can also drop files on the window). **Get started** is the app's own preset and always stays intact; a new installation starts with it (Standings top left, Relative bottom right, Fuel calculator bottom left, on your main screen). After an update, a layout called "Get started" is added again if you don't have one (your active layout stays active). A "Get started" layout you already have is never changed, so your changes in it are safe. If you delete it, it doesn't come back with updates; you can always make it again with **New layout from preset**.

**Switch layouts automatically.** Open *Layout > Switch automatically...*, add rules and switch it on. A rule says: in this session, in or out of the car, with this many screens, use this layout. The first rule in the list that fits counts, so put the most specific one on top. When no rule fits, the layout stays as it is. A layout you choose yourself stays until another rule starts to fit. Nothing switches while *Edit layout* is on. The window shows the situation now and marks the rule that fits; the bottom bar of the app shows which rule is active, or that you chose the layout by hand.

Session type and in / out of the car only count with iRacing, not with the demo race. A rule with only a number of screens also works without iRacing (for example 3 screens at home, 1 on a laptop). Warmup and Offline Testing count as practice.

### Undo

Made a change you didn't want? **Undo** (↶ at the top, or `Ctrl+Z`) puts it back, **Redo** (↷, `Ctrl+Y`) does it again. The tooltip says what will be undone, for example *Undo: move 'Relative'*.
- **Every change can be undone:** widget settings, columns, reset buttons, position, dragging and resizing, locking, show/hide, adding, duplicating and removing widgets; new, renamed and deleted layouts; saving, renaming, deleting and importing widget presets and layout presets (their files in `Documents\vibeRacingOverlays\presets` follow); and the app settings such as theme, data source and snapping.
- Undoing a change in another layout first switches to that layout, so you see what comes back.
- A slider you drag or a number you type counts as one step. The last 50 steps are kept while the app is open.
- Not part of undo: switching layouts and showing/hiding all widgets (that's where you are, not what you changed), and files you export.
- While you're typing in a text box, `Ctrl+Z` first undoes the typing in that box.

### Hotkeys and wheel buttons

These also work while iRacing has focus. Set them in the **Hotkeys** menu: every action has one field. Click it and press a key combination or a button on your **wheel or button box** (no extra program needed). Let go quickly and it becomes a **short press**; keep it pressed for the hold time (0.6 s by default) and it becomes a **hold**. ✕ removes it.

| Block | Actions |
|---|---|
| Widgets | Edit layout on/off (move, resize and lock widgets), show/hide all widgets, show/hide widget 1 to 5 (by their place in the widget list of the active layout) |
| Layouts | Next layout, previous layout, layout 1 to 4 (by their place in the layout list) |
| Fuel calculator | Increase custom / Decrease custom (custom fuel per lap +0.01 / -0.01 L, a fuel saving target; from "average" it starts at your current average), Set custom (custom = your current average), Reset average (start the averages again, after a caution or an incident), Send refuel to iRacing (see Fuel calculator) |

A key or button can do two things: one action on a short press and one on a hold. A short press goes off right away, or, when the same key or button also has a hold action, when you let go before the hold time. A hold goes off once the hold time has passed, while you still hold it. **Repeat** (behind the field; for fuel +/- and next / previous layout) makes a short press go on while you hold it: again after 0.4 s, then about 14 times a second. It's greyed when the key or button also has a hold action. The Fuel calculator confirms its hotkeys for 2 seconds in its header (for example "Averages reset").

A new installation has no hotkeys: they work in all of Windows, so pick combinations your other programs don't use (for example `Ctrl+Shift+F5`), or use wheel buttons. Updating keeps the hotkeys you had (also `Ctrl+Shift+E`, `H` and `L` of earlier versions). A combination that another program already uses turns red in the Hotkeys window. Changes in the Hotkeys window count once you click **Save**; **Cancel** leaves everything as it was.

### System tray and updates

- **Closing the window keeps the app running** in the system tray (bottom right of the taskbar, maybe under the ^ arrow), so your widgets stay on screen. Click the icon to open the app again. Starting the app again from the Start menu also opens the window that's already running.
- **Right-click the tray icon** for: show widgets on/off, edit layout, switch layout, and **Exit** to really close the app. Turn off *Keep running when the window is closed* there if you want the close button to exit the app.
- **New versions:** the app looks for a new version when it starts and twice a day. When there is one, the version at the bottom right of the window lights up as *Version x.y.z available* and Windows shows a notification once; both open the download page. Nothing is downloaded or installed by itself. Turn it off with *Check for updates* in the tray menu.

### Per widget

The settings of every widget are in the same order: the widget itself (display name, when it shows, refresh rate), what it shows (rows, or for the Fuel calculator its content and estimates), **Columns** and **Header bar** (with their on/off switch at the top), **Text & size** (style, font, weight, size) and **Colors**.

### Styles and size

Every widget has a **Style** (Text & size):

- **Klasse**: class, position, license and states (like PIT) in blocks of colour.
- **Focus**: one key figure stands out (the gap, the refuel amount), the rest is quiet.
- **Classic**: the look up to version 1.5. Widgets you made before keep it until you choose another style, and you can always go back.

To try a new style with all your widgets at once: *Layout > Copy '...' in the style*. Your own layout stays as it is.

In Klasse and Focus you choose *what* a widget shows, and the size follows:

- **Fit to content**: choose the text size. The widget is as big as the rows, columns and header items you switched on need.
- **Own size**: choose the width and height, in pixels or by dragging an edge. The text gets as big as fits and the space that is left is shared evenly. The smallest possible size is shown next to the width.

- **Display name:** give a widget its own name, for example "Standings endurance".
- **Font** (under *Text & size*): Bahnschrift (the original look), Rajdhani, Titillium Web, Chakra Petch, Exo 2, Oxanium, Orbitron, JetBrains Mono, Tomorrow, Bai Jamjuree, IBM Plex Sans Condensed, Sofia Sans Semi Condensed, Lexend or Jura. The fonts come with the app, so they look the same on every PC. Column widths follow the font; the rest of the style stays the same. **Text weight**: *Regular* gives lighter, more open letters (closest to how fonts look in a web browser), *Semibold* is the original, heavier look.
- **The Widget menu** (top bar, for the widget selected in the list): **Load preset** overwrites the widget's settings with a preset (name and position stay), **Save as preset** / **Save to preset** store its settings (if other widgets use that preset, the app asks whether to update them too), **Manage presets**, and **Export / Import preset** (files). Every widget type has a **Default** preset with the app's own settings: new widgets start from it, the reset buttons go back to it, and it always stays intact. All your presets are also files in `Documents\vibeRacingOverlays\presets`: put preset files there and they appear in the app. Delete presets in the app, not in the folder.
- **Show:** always, only when you sit in the car, only when you are out of the car (*In pits*: garage, pits, spectating), or only in races. With *In car* and *In pits* you can put two copies of a widget in a layout, each with its own settings: one for driving, one for when you are out of the car.
- **Refresh rate:** how often the widget may update. Lower means even less FPS impact.
- **Reset:** ↺ next to a setting, **Reset** next to a section, or **Reset widget** for everything. The widget's name and position are kept.

## Frequently asked questions

**The widgets don't appear over iRacing.**
Turn off full screen in iRacing's graphics options. In full screen iRacing has the screens to itself and Windows can't show other windows over it; the app then shows a warning at the top. A window **without a border** looks the same as full screen (also across triple screens) and the widgets show over it. A window with a border works too.

**Do the widgets stay on top of everything?**
Only over iRacing. While iRacing is the window in front, the widgets are kept on top. When you use something else (the taskbar, a menu, Win+Shift+S for a screenshot, another app that stays on top), the widgets don't push themselves over it.

**Where are my layouts and settings stored?**
In `%APPDATA%\vibeRacingOverlays`. Updating to a new version keeps them; uninstalling asks whether you want to keep them.

**Can I lose my layouts or presets with an update?**
No. The app keeps copies in `%APPDATA%\vibeRacingOverlays\backups`: one per day (the last 7 days) and one from before the first start of every new version. If the settings can't be read, the app tells you and keeps the file there; a widget or preset that a version doesn't know (for example after going back to an older version) is kept and comes back with a version that knows it. If saving ever fails, the status bar turns red and the reason is in `errors.log`. To go back to a backup: close the app and copy the backup over `settings.json`.

**Does it work in replays?**
Yes. In a replay iRacing provides less data (for example no fuel data), so some values stay empty.

**How do I uninstall?**
Through Windows Settings, under *Apps* > *Installed apps* > *vibeRacingOverlays* > *Uninstall*.

**Which licences do the fonts have?**
All fonts except Bahnschrift (Rajdhani, Titillium Web, Chakra Petch, Exo 2, Oxanium, Orbitron, JetBrains Mono, Tomorrow, Bai Jamjuree, IBM Plex Sans Condensed, Sofia Sans Semi Condensed, Lexend and Jura) are free fonts under the SIL Open Font License 1.1. The licence texts are in `FONT-LICENSES.txt` (next to the portable exe, and in `src/vibeRacingOverlays.App/Fonts`). Bahnschrift is part of Windows.

---

Want to work on the app itself? See [DEVELOPMENT.md](DEVELOPMENT.md).
