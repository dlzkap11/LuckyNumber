# Sound list

`Sfx` plays `Resources/Sfx/<id>` when the file exists and falls back to the synthesized placeholder in
`SfxSynth` otherwise. To swap a sound, replace the file with the same name; no code changes needed.

The files below were rendered from the earshot sound bank (2026-11-12): 48 kHz, 24-bit WAV.
They are designed sounds made in code, not recordings. `fit/...` sounds are fitted from CC0 recordings.

## Loudness

The call-site volumes (`Sfx.Play("tap", 0.2f)` ...) were tuned by ear against the `SfxSynth` placeholders, so each
file is level-matched to its placeholder: the mean of the K-weighted 100 ms and 400 ms maximum loudness, within
about ±2.5 dB (most within ±1.5 dB). Gain first, then a smooth lookahead peak limiter at -1 dBFS when needed
(at most 6 dB of peak reduction). When you replace a file, match it to the one it replaces the same way,
or the volumes in code will be off again.

| id | bank sound | edits | limiter | vs placeholder | role |
|---|---|---|---|---|---|
| block | mallet/up4 | | 0 | ±1 dB | fairy blocks a jinx (rising chime run) |
| jinxed | downlifter/tape | dur 0.8 | 1.4 dB | ±2 dB | jinx lands |
| lucky | notify/m2 | dur 1.2 | 0.9 dB | ±1.5 dB | lucky sign seen (bell) |
| oops | pro_zip/down | -2.2 dB | 0 | ±1.5 dB | blocked a lucky sign |
| spawn | ui_pop/soft | | 5.2 dB | 0 dB | jinx appears |
| tap | pro_tap/finger | | 1.9 dB | 0 dB | fairy cursor click |
| knock | knock/desk | | 0 | +1 dB | knock on wood |
| cover | pro_tap/soft | | 0 | 0 dB | hand covers |
| grab | ui_pop/step | | 0 | 0 dB | grab |
| sparkle | pro_notify/ding_2296 | | 1.1 dB | 0 dB | not played since 2026-11-13: a sparkle click plays `clover` instead |
| clover | pluck/kalimba_soft | pitch C5, dur 0.6, -5.6 dB | 0 | 0 dB | clover pickup (code raises pitch up to +1 octave) |
| tick | toggle/off | | 4.2 dB | 0 dB | clock / reel tick |
| ui_hover | click/soft | | 6 dB | -2 dB | UI hover |
| ui_click | toggle/on | | 6 dB | -2.4 dB | UI click |
| buy | notify/m4 | dur 0.6 | 2.8 dB | 0 dB | purchase |
| start | pro_logo_sting/taps_tone | | 0 | ±1.5 dB | game start |
| morning | pluck/kalimba | dur 1.5 | 3.4 dB | ±1 dB | new day card |
| ominous | impact/deep | dur 2.0 | 1.5 dB | ±0.5 dB | Friday the 13th |
| discover | mallet/flourish | | 2.1 dB | 0 dB | new jinx in the book |
| page | swipe/paper | dur 0.4, apex 0.1 | 6 dB | -2 to -3 dB | book page turn |
| land | pro_pop_in/knock | | 2.7 dB | 0 dB | lottery digit lands |
| jackpot | logo_sting/spark | | 1.1 dB | ±1.5 dB | jackpot |
| sad | downlifter/sub_sink | | 2.7 dB | 0 dB | lottery miss |

`clover` was swapped on 2026-11-13 because the celesta read as a beep (earshot "a cheap synthesized beep" z +3.0;
the soft kalimba scores +1.5 at C5 and stays at or below +2.3 up to +12 semitones, "a kalimba note" z +4.2). Above
+12 it climbs back toward a beep (+2.9 at +24), so `Sfx.CloverScale` stops at one octave.
The beep players heard on a sparkle click was `sparkle` (ding_2296: "a cheap synthesized beep" z +3.0, AudioSet
"Beep, bleep" / "Smoke detector"), which played on the click while the clover note came ~0.7 s later on landing.
Now the click plays the clover note and the flying clover lands silently; a blocked jinx's clovers still chime as
they land.

Still placeholder:
- `tension`: a seamless 1 s loop whose pitch and volume follow the gaze. The bank has no loop, so the synth stays.

# Music (`Resources/Music`)

Kevin MacLeod (incompetech.com), CC BY 4.0: credit required, see `CREDITS.md` at the project root.
Each file is a bar-aligned section of the track cut into a seamless loop (`AudioSource.loop` plays the whole clip):
the last 0.25 s crossfades into the audio just before the loop start, so the end flows into the start.
Leveled to -20 LUFS integrated, true peak <= -1 dBTP. OGG Vorbis q6, 44.1 kHz stereo, sample-exact length.
Loops are 45-96 s instead of the full tracks to keep memory down (WebGL decodes every clip fully).

| file | track | source section | loop | notes |
|---|---|---|---|---|
| title.ogg | Teddy Bear Waltz | 3.83 - 93.42 s | 89.6 s | |
| day.ogg | Investigations | 5.74 - 56.26 s | 50.5 s | weakest match of the five (feature similarity 0.78 vs 0.93-0.97); listen to the seam |
| day3.ogg | Scheming Weasel (faster version) | 10.43 - 56.14 s | 45.7 s | Friday the 13th (`day3`); falls back to `day` if removed |
| ending.ogg | Carefree | 4.11 - 84.11 s | 80.0 s | |
| ending_week.ogg | Daily Beetle | 13.84 - 109.83 s | 96.0 s | falls back to `ending` if removed |

`day1` / `day2` are not set, so Monday and Wednesday play `day`.
