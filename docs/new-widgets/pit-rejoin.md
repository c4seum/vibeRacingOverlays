# Pit rejoin

## Changelog

- New widget **Pit rejoin**: where you come out if you stop now. It shows clear, tight or traffic, your class position now and after the stop, the time you lose, and a line with the cars around you at the pit exit and their gaps. The time the pit lane costs is measured on your own stops and kept per track and car.

## README

**Pit rejoin** answers one question: where do I come out if I stop at the next chance?

- **Pit exit**: *Clear* when the nearest car at the pit exit, ahead or behind and of any class, is at least 3 seconds away (setting), *Tight* from half of that, *Traffic* when it is closer.
- **Pos now / Pos after**: your class position now and right after the stop. Cars that still have to stop count where they are now, so late in a round of stops the real position is usually better.
- **Time lost**: the pit lane plus the time you stand still. In the pit lane it is what is still left of it.
- **The line**: the track at the pit exit with you in the middle, cars behind on the left and cars ahead on the right, in their class colour. The coloured part is the distance that has to be free. Above it the nearest car on both sides, with *+1L* for a car a lap ahead of you and *-1L* for one a lap behind.
- **Pit lane**: what the pit lane costs, and where that number comes from: *own value* (your setting), *from others* (three or more stops of your class) or *measured* (your own stops). **Stop**: the time standing still.

Set it up once per car: the *Fill rate* (litres of a stop divided by the seconds it took), the *Tire time*, and whether tires and fuel go at the same time. In a race the fuel is what you need to finish, as in the Fuel calculator.

"-" means there is no honest answer: before the start, under a full course caution, after the flag, during a tow, or in the first laps while your fuel use isn't known. The first time you are in the pit lane of a track it can also be "-", because the app hasn't seen the pit exit yet. In practice and qualifying there is no position and no fuel to finish the race with: only the pit lane and the tires count.

## To test in iRacing

- Your own stop: after it, once you are up to speed, *Pit lane* shows *measured* with a believable value (a drive past the pits against a stop, minus standing still). It takes one clean lap before the stop.
- The gaps and names around you after a stop against what the widget said just before the pit entry, also in multiclass.
- Stops of others: does *from others* appear after three stops in your class? It needs `CarIdxLapDistPct`, `CarIdxOnPitRoad` and `CarIdxTrackSurface` for cars far away.
- A stop with repairs, a drive-through and a tow must not change the measured value.
- A track where the pit lane is much shorter or longer than the track next to it: does the distance (`LapDistPct`) keep running in the pit lane?
- The defaults of 2.5 L/s and 20 s for tires are guesses: check them with a common car, and which cars change tires while refuelling.
- After a tow in a race, standing in the box, and a driver change.
