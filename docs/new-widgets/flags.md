## Changelog

- New widget **Flags**: shows the flag that matters to you now, as a picture and a word: disqualified, black, repair, furled black (warning), red, yellow (also waving), debris, blue, checkered, white and green. As a block, a bar, or a strip along an edge of the screen. It is only on screen while there is a flag.

## README

### Flags

Shows which flag counts for you right now, always with its word, so you never depend on the colour alone. Without a flag the widget is not on screen (in *Edit layout* you see an empty flag, so you can place it).

- **Show as**: *Block* (a big flag with its word), *Bar* (a small flag and the word on one line), *Edge* (a strip in the colours of the flag for the top or bottom of the screen) or *Side edge* (the same upright, for the left or right). To make a strip as long as your screen, choose *Size: Own size*, set the width or height and anchor it to the edge. Want strips on more than one edge? Add the widget more than once.
- **Minimum time**: a flag stays on screen at least this long (3 seconds), so it doesn't flicker.
- **Flags**: switch off what you don't want to see. When several flags count, the highest in the list is shown: your own penalties and damage first, then red, yellow and debris, then blue, checkered, white and green.

Green only shows for a moment: at the start, and when the track goes green again. The checkered flag goes away 10 seconds after you finish.

*Edge* is a strip and not a frame around the whole screen: a see-through window over the whole screen can cost FPS, also where it is empty.

## To test in iRacing

- Which bits iRacing really sets, against its own flag display: local yellow (`Yellow` / `YellowWaving`), full course caution, blue, debris, white, checkered, and the player's black, furled black and repair flags (session flags and `CarIdxSessionFlags`).
- Green at a standing and a rolling start, after a caution, and that it doesn't come back at odd moments (it follows `Green` and `GreenHeld` coming on, or a yellow or red going away while they are on).
- White on the last lap: does it stay on the whole lap or only at the line?
- The checkered flag going away 10 s after the finish, in a race and in practice / qualifying.
- A strip as long as the screen: compare the FPS with and without it while a flag is out.
