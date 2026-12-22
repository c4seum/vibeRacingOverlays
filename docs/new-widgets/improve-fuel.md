## Changelog

- Fuel calculator: a hotkey or wheel button that sets the refuel amount in iRacing's pit menu, and shows whether iRacing took it over. Off by default: switch on *Send refuel to iRacing* in the widget's settings and pick a key or button in the Hotkeys menu. It is the only thing the app can change in iRacing.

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
- With iRacing set to gallons: is `PitSvFuel` still in litres and within 0.5 L of what was sent (otherwise the widget says "Set .. L, not ..")?
- An amount bigger than the room left in the tank: does iRacing keep it or lower it?
- A car with a fuel limit (`DriverCarMaxFuelPct` below 1): is the maximum right?
- With *No refuel needed*, the pit menu must stay as it was.
- Out of the car, in the garage and in a replay: nothing may be sent.
- If iRacing runs as administrator and the app doesn't, Windows blocks the message: the widget must then say "Pit fuel NOT set".
