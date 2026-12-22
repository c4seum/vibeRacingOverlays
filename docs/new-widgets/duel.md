# Duel

## Changelog

- New widget **Duel**: you against the car ahead or behind you in your class, with the gap, the seconds you won or lost over the last 3 and 5 laps, the lap on which one catches the other, and the last laps, position and iRating of both.

## README

**Duel** puts you next to one opponent of your own class: the car ahead, the car behind, or whichever of the two is closest (*Opponent*). Of the two rows, the car that is ahead is on top.

- **Gap**: the seconds between you, live. *+1L*: a lap or more apart.
- **Last 3 laps / Last 5 laps**: what you won (+) or lost (-) on this opponent in those laps, measured at the start / finish line. Plus is always good for you, also against the car behind. Only complete racing laps count: lap 1, laps with a pit stop and laps under caution don't, so after a stop it starts over and shows *-* until there are 3 (or 5) laps again.
- **Catch**: the lap on which the car behind reaches the car ahead: you your opponent (green), or your opponent you (orange). It only shows with a steady trend. *Now*: it is happening. *No*: not before the end of the race. *-*: no steady trend.
- **Lap times**: the last laps of both, in a race the same laps below each other. *PIT*: a lap with a pit stop.

After overtaking, the widget goes on with the next car. Every car is timed all the time, so a new opponent has a trend of its own right away.

In practice and qualifying nobody races each other on track: there the opponent is the car one place faster or slower, the gap is the difference between your fastest laps, and the trend and the catch are left out.

Settings: *Opponent*, *Last laps* (1 to 5), and the order and on / off of the big values and the columns.

## To test in iRacing

- Race: the gap is the same as the interval in the Standings (a tenth of difference now and then is possible), and the lap times are the same as iRacing's, also for a car far away from you (iRacing may not send its last lap; then the widget's own timing over the line is used).
- The trend and the *Catch* lap in a real fight: does the prediction come often enough, and is it right? The limits are in `DuelModule.Predict`.
- The lap numbers (L14...) are the same as iRacing's, also after a rolling start and after a tow.
- A pit stop of you and of the opponent, with a pit box before and after the line: *PIT* at the right laps, and no trend until 3 clean laps later.
- An opponent who leaves, a short connection loss, and *Closest* with a car right ahead and right behind: it shouldn't go back and forth.
- The finish: the gap at the line stays there during the cooldown lap.
