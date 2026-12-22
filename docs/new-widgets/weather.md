## Changelog

- New widget **Weather**: track and air temperature, how wet the track is, rain and humidity, each with what it did over the last minutes, and the wind on your car (headwind, tailwind or from the side) with an arrow and its speed.
- Klasse and Focus, *Own size*: a widget with more than one arrangement can now be made as narrow or as low as any of them allows (the Fuel calculator too).

## README

**Weather** shows what the weather and the track are doing.

- **Track** and **Air**: the temperatures, in °C, °F or both. **Rain** and **Humidity** in percent.
- **Surface**: how wet the track is, in iRacing's seven steps: Dry, Mostly dry, Damp (very lightly wet), Lightly wet, Wet (moderately wet), Very wet, Soaked (extremely wet). From Damp on it is amber.
- The triangle behind a value is its trend: ▲ (amber) it went up, ▼ (green) it went down, with how much; `=` means about the same. Amber is usually slower (a hotter or wetter track), green usually faster. Temperatures and humidity are compared with 10 minutes ago, rain and wetness with 5 minutes ago. Nothing there: not measured long enough yet; a trend starts after half that time and starts over in each session.
- **Wind on the car**: the arrow shows where the air goes, seen from your seat, with up as the nose of your car: ↓ is a headwind, ↑ a tailwind, → wind from the left. While you aren't in the car it says where the wind comes from (*Wind from SW*). Speed in km/h, mph or m/s.
- *Content*: which values you see, their order and their units.
- With *Own size* the shape follows the box: a column, a grid or one row.
- "-": iRacing doesn't give the value.

## To test in iRacing

- `--dump` on track: `TrackTempCrew`, `AirTemp`, `RelativeHumidity`, `TrackWetness`, `Precipitation`, `WindVel`, `WindDir` and `YawNorth` exist and have sensible values, also in a dry session (`TrackWetness` = 1, not 0) and in the garage.
- `Precipitation` and `RelativeHumidity` are 0..1 (not 0..100).
- **Direction of the wind**: `WindDir` is taken as where the wind comes FROM, `YawNorth` as the heading, both in radians clockwise from north. Set a strong north wind in a test session and compare with iRacing's own weather screen: driving north must say Headwind with the arrow down. If it is reversed or mirrored, change it in `WeatherModule.Build`.
- The arrow through corners: calm enough at 2 Hz.
- Trends: is 0.3 °C, 2 % humidity and 3 % rain in 10 / 5 minutes a good dead zone, or does the crew's track temperature jump more than that by itself?
- Rain: the wetness words and the amber from Damp on fit what you see, and the 5 minute trend turns soon enough when a shower eases.
