## Changelog

- New widget **Data blocks**: blocks you put together yourself, each with one value: position, lap, time left, clock, fuel, incidents, brake bias, lap times, gaps, temperatures and more.

## README

**Data blocks** shows the values you choose, each in its own block.

- *Content*: which blocks you see, their order and their format. There are 20: position (class or overall), lap, laps to go, time, clock, fuel, laps of fuel left, fuel per lap, incidents and limits, brake bias, last and best lap, gap to the class leader and to the cars ahead and behind, track and air temperature, humidity, strength of field and cars.
- *Columns*: how many blocks go next to each other. 0 = automatic: up to four in one row, more in an even grid. With *Own size* the automatic grid follows the shape of your box.
- *Key block*: the one block that stands out, or none.
- *Lap* is your own lap; in a race with the length of the race behind it (`≈` = estimated, in a race on time).
- *Gaps* are within your class. In practice and qualifying they compare best laps.
- *Last lap* turns green and says *Own best* on your best lap, and purple with *Class best* on the fastest lap of the class.
- *Laps of fuel left* uses your average. It turns amber below two laps and red below one, unless it is enough to finish.
- "-": there is no value now, or your car doesn't have it (brake bias).

## To test in iRacing

- `--dump`: `dcBrakeBias` is a percentage (54.2) in most cars. Between 20 and 100 the block adds "%"; other values are shown without it. Check a few cars, also one without adjustable bias (must be "-").
- Lap: the number during the pace lap, on lap 1 and after the finish of a race on laps (stays at 12/12) and on time.
- Time left: 0:00 while the last lap of a timed race is on, and "-" in a session without a time limit.
- Fuel, position and incidents after getting out of the car (Show = Always): fuel "-", the rest keeps its last value.
- Incidents in a team race: the app reads your own count, while the limits may count for the team (the header bar does the same).
