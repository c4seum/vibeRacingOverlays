## Changelog

- Fuel calculator: a hotkey or wheel button that sets the refuel amount in iRacing's pit menu, and shows whether iRacing took it over. Off by default: switch on *Send refuel to iRacing* in the widget's settings and pick a key or button in the Hotkeys menu. It is the only thing the app can change in iRacing.

Fixed:

- Fuel calculator: **Laps in race** (and so the refuel amount) was wrong at the start of a timed race: on the grid and the pace lap it showed less than 1 lap instead of the whole race, and during lap 3 it could be up to 4 laps short, because the slow first lap was taken as the pace.
- Fuel calculator: the winner no longer sees one more lap to go after taking the checkered flag.
- Fuel calculator: values are rounded to the safe side in every style. Refuel and laps in race go up; fuel level, laps left and fuel at the end go down. (Table and Classic rounded to the nearest 0.01, laps in race to the nearest 0.1.)

## README

### Fuel calculator: send the refuel amount to iRacing

One press puts the calculated amount in iRacing's pit menu, so you don't have to type it. Two things are needed, both off by default:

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

## To test in iRacing

Everything below was only tested with a fake sender; no message was ever sent to iRacing.

- In the car, press the hotkey: does the amount appear in the pit menu (F-key black box) and does the widget say "Pit fuel set: .. L"? How long does "Sending" stay?
- Does it work while driving, in the pit lane and in the pit box, and are the tires, tear-off and fast repair unchanged?
- With iRacing set to gallons: is the confirmation still right? (In recorded races `PitSvFuel` is in litres: 45.00 set, 44.8 L added.)
- An amount bigger than the room left in the tank: does iRacing keep it or lower it?
- A car with a fuel limit (`DriverCarMaxFuelPct` below 1): is the maximum right?
- With *No refuel needed*, the pit menu must stay as it was.
- Out of the car, in the garage and in a replay: nothing may be sent.
- If iRacing runs as administrator and the app doesn't, Windows blocks the message: the widget must then say "Pit fuel NOT set".
- *Laps in race* on the grid and the pace lap of a timed race: the whole race plus the rest of the pace lap, about the same as Kapps. The first two laps may show a few laps too many (iRacing's own lap time estimate is fast), not too few.
- Compare with Kapps next to each other at the same line crossing: laps to go, average, refuel (this one includes the safety margin), fuel at the end.
