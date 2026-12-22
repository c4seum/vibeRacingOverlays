## Changelog

- New widget **Tires**: temperature, tread left and laps of each tire, laid out like the car, with the lap iRacing last measured them.

## README

**Tires** shows your four tires where they are on the car: front at the top, left tires on the left.

- **Measured**: iRacing doesn't give tire values while you drive. It measures them when a pit stop starts, or when you go back to the pits in practice. The header says how many laps you had done then; "-" means nothing has been measured in this session yet (at the start of a race too).
- **PREV** on a tire: it was fitted after the measurement, so the temperature and tread next to it are of the tire that came off. After a stop with new tires that is what you see until the next stop. Without PREV the picture shows how much tread is left.
- **Temp**: the average carcass temperature. Red with ▲ = hot, amber with ▼ = cold; where that starts is up to you (*Hot above*, *Cold below*), because it differs per car.
- **Tread %**: how much is left of the most worn part; red with `!` below *Low tread below*.
- **Laps**: laps on the tire that is on the car now. This one does count while you drive, for each tire apart, so also when you change only two. "-": the app was started after the tire was fitted.
- *Inner, middle and outer*: three temperatures and three tread values across each tire, with the outer edge on the outside, as on the car. Underlined: the value the sign is about.
- *Content*: which values you see, their order, and °C or °F.

## To test in iRacing

What iRacing's telemetry does was taken from recordings (`.ibt`) of GT3 and LMP3 races and practice of November and December 2026, and those were played through the widget's calculations. The live telemetry should be the same, but was not seen yet:

- A race stop with new tires: the values appear when the stop starts, PREV comes on per tire while the crew works, and Laps goes to 0.
- A stop without tires, or with two: no PREV on the tires that stay, their laps go on.
- Driving off before the crew is done: tires that weren't changed keep their laps. A tire counts as changed when its box in the pit menu goes off during the stop, so switching a box off yourself while the crew works would count too.
- A tow in a race: do the laps and PREV follow the tires that the crew changes?
- Practice: back to the pits and out again gives new tires (PREV, 0 laps). Not checked with Active Reset.
- Another kind of car (oval, open wheel) and changing between dry and wet tires.
- Hot above 110 °C, Cold below 50 °C and Low tread below 50 % as defaults: the recorded averages were 70 to 95 °C, with 64 % the lowest tread.
