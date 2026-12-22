# Inputs

## Changelog
- **New widget: Inputs.** A trace of your throttle and brake over the last 3 to 15 seconds, with bars, gear, speed and steering angle. The brake line turns yellow and thicker where ABS works. Every part can be switched on and off and put in your own order.
- The demo car now brakes, turns and accelerates like a driver, with 11 braking zones a lap.

## README
**Inputs** shows what your feet and hands do. The trace runs from left (the past) to right (now): green is the throttle, the thicker red line is the brake, and where ABS works the brake line is yellow and thicker again. The bars show how far each pedal is pressed, in percent; the name under the brake bar changes to *ABS* while it works.

Choose the parts and their order in the *Content* card: trace, throttle, brake and clutch bar, gear, speed (km/h or mph) and steering angle. Extra width goes to the trace. For a small widget with only bars, switch the trace off. *Trace length* sets how many seconds it shows; the clutch and the steering wheel can get a line in the trace too (steering: middle = straight ahead, up = left, the edges are half a turn).

This widget moves all the time, so it redraws more often than the others (20 times a second). A lower *Refresh rate* costs less; the trace stays complete.

## To test in iRacing
- Throttle, brake and clutch go to 0 and 100 in the right direction (clutch: 100 = pedal pressed; iRacing's own value is the other way round).
- Steering left shows "L" and goes up in the trace.
- `BrakeABSactive`: the yellow part shows up when ABS works, in a car with ABS. In a car without ABS nothing yellow should appear.
- Gear "R" and "N"; speed equal to the car's own dash.
- The trace is empty after getting out of the car and starts again when you get back in; no jump after a reset or in the next session.
- FPS with the widget on and off, at 20 and 60 Hz, also with a wide trace.
