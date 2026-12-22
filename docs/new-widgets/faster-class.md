# Faster class

## Changelog

- New widget **Faster class**: warns when a car of a faster class (or a car of your own class that laps you) comes up behind you, with its class, the gap, the time until it reaches you and how many cars follow right behind it. It is off the screen while there is nothing to report.

## README

**Faster class** appears when a faster car that is closing in is within the warning time (5 seconds by default) behind you.

- **Class**: the name in the class colour, with the class mark. *Faster class* is a car of a quicker class, *Laps you* a car of your own class that is a lap or more ahead. **+2**: two more of these cars are right behind it.
- **Gap**: how many seconds it is behind you, the same value as in the Relative. It stands out from 1 second on.
- **Here in**: when it reaches you if it keeps closing in as fast as in the last 8 seconds. *-* means it isn't closing in right now, or hasn't been measured long enough.

The widget stays for a moment while the car passes. A car that comes closer and then keeps the same pace goes away after a while (15 seconds, or 30 when it is within 2 seconds) and comes back when it closes in further. Cars in the pits don't count, and there are no warnings while you are in the pits or before the start.

Settings: *Warning time*, *Own class lapping you*, *Only in races* and *Time until it reaches you*. In Edit layout the widget always shows.

## To test in iRacing

- Multiclass race: the gap is the same as in the Relative, and *Here in* counts down believably. Different classes gain time in different parts of the lap; if the countdown jumps around, the window of 8 seconds (`Window` in `FasterClassModule`) has to be longer.
- At the start/finish line (you and the other car): no short warning for a car that isn't closing in, and no jump in *Here in*.
- Being lapped by your own class: *Laps you* appears, and doesn't for a car on your lap.
- The start of a race, a car leaving the pits right behind you, your own pit stop, and a tow.
- A replay or spectating: iRacing's class lap times are missing there, then the laps driven decide which class is faster.
