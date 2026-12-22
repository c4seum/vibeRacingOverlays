## Changelog

- New widget **Sectors**: your time and difference per sector, against your best lap or your best sectors of this session, with the sector you are in and the lap total. Sectors below each other or side by side.

## README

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

## To test in iRacing

- `--dump`: `SplitTimeInfo` > `Sectors` has `SectorStartPct` for each sector, also on an oval (1 or 2 sectors) and the Nordschleife.
- The lap total against iRacing's own lap time: the same to a few thousandths? The sector times against iRacing's own sector display.
- The colours: the first timed lap has none, a faster sector gets purple.
- An off track (1x): sector and lap turn grey. The incident may be counted a moment after leaving the track; right before a sector limit it then counts for the next sector.
- Out lap, pit stop, reset to the pits (practice) and tow (race): no wrong times, no purple.
- Rolling start: the pace lap doesn't count, lap 1 does. This uses `SessionState` = racing; check that it is that in practice and offline testing too, otherwise nothing counts there.
- Practice to qualifying to race: the times start empty.
- Watching a replay during a session: no strange times.
