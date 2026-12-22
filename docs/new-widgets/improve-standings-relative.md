# Standings and Relative: improvements

## Changelog

- Standings, Relative: the class column can show a **class symbol** (1 to 4 pieces, the same mark as in the class headers; 1 = the fastest class) or the **class name** next to the class colour. Your existing widgets keep the narrow colour bar; the Default preset of the Relative uses the symbol.
- Standings: the tire column can **hide itself while everyone has the same tires** (format "Hide if all same"). It comes back when the tires on track differ and stays a minute after that. Off in your existing widgets, on in the Default preset.
- Standings, Relative: new column **License, iRating and gain**: the three as one label, narrower than separate columns. The gain (estimated iRating change) only shows in a race. Off everywhere; switch off the separate columns when you use it.
- Standings, Relative: **Columns per session type**, one table that switches every column on or off for practice & qualifying and for the race. In the Relative this is new: until now its columns were the same in every session. Nothing changes in your existing widgets.

## README

- **Class**: in multiclass sessions the class shows as a colour bar, as a wider symbol (one piece for the fastest class, two for the next, up to four) or with the class name. Choose it at Columns > Class.
- **License, iRating and gain**: one column with the license, the iRating and, in a race, the estimated iRating gain or loss. Use it instead of the separate columns when you want a narrower widget.
- **Tire compound > Hide if all same**: the column is only there while cars on track have different tires (and a minute longer).
- **Columns per session type**: a table below the column list. Tick per column whether it shows in practice & qualifying and in the race. For Standings these are the same switches as in the column list of each session type; order and formats stay separate there.

## To test in iRacing

- Tires (`CarIdxTireCompound`): in a dry race the tire column of the Default preset stays away; when cars change to wets it appears and it leaves a minute after everyone has the same again. In multiclass: iRacing numbers the compounds per car, so check that classes on their normal dry tires count as "the same". If not, the column just stays visible.
- Class names: check that a class named after its car (for example a one-make class) stays readable in "Color + class name" (long names end in "...").
- License, iRating and gain: in the Relative, the gain should equal "iRating change (est.)" in Standings.
- Relative with columns that differ per session type: they switch when the event goes from qualifying to the race.
