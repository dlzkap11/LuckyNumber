# Sound list

`Sfx` plays `Resources/Sfx/<id>` when the file exists and falls back to the synthesized placeholder in
`SfxSynth` otherwise. Music plays `Resources/Music/<id>`. To swap a sound, replace the file with the same name;
no code changes needed.

Everything here is original 8-bit audio made in code (2026-11-13) with one set of NES-style voices: PolyBLEP pulse
waves, a 4-bit stepped triangle and LFSR noise. Sources live outside the Unity project in `D:\Git\Yeah\music_test`:
`sfx8.py` (effects), `chip.py` (title, day3, ending, ending_week), `day_test.py` (day). Edit a recipe or a bar string
there, re-render and copy the file here (effects are leveled automatically, below; music is leveled by hand to -20 LUFS).

# Sound effects (`Resources/Sfx`)

## Loudness

`Sfx` levels every clip when it first loads: it measures the mean of the clip's loudest K-weighted 100 ms and
400 ms windows (LUFS-style; short clips count as padded with silence) and scales it to -16 at volume 1. So a file's
own level doesn't matter, and a replacement needs no leveling. Keep peaks at or below -1 dBFS.

Where a sound sits in the mix comes only from the tier passed at the call site (`Sfx.Play("tap", Sfx.Level.Soft)`):

| tier | level (Master 1) | used for |
|---|---|---|
| `Big` | -16 | jackpot (S grade, Fever Time), day card (`morning` / `ominous`) |
| `Event` | -19 | block, jinxed, lucky, oops, discover, buy, start, lottery miss (`sad`, with music duck) |
| `Feedback` | -22 | knock, cover, grab, clover, spawn, page, land, ui_click, B-grade oops |
| `Soft` | -26 | cursor tap, ui_hover, countdown tick, cover release, gaze drone at full |
| `Faint` | -30 | lottery spin ticks, jinx hops |

Master starts at 0.7 (-3 dB), so by default effects play 3 dB under these numbers and music at about -27.5 LUFS
(files at -20, `MusicVolume` 0.6): `Big` ~8 dB over the music, `Feedback` ~2 dB over, `Soft` just under. 44.1 kHz, 24-bit WAV.

| id | what it is | role |
|---|---|---|
| block | quick C6-E6-G6 run into a C7/G6 shimmer, echo | fairy blocks a jinx |
| jinxed | noise crunch + two "wah" notes bending down with vibrato | jinx lands |
| lucky | G5 grace into a C major arpeggio shimmer over a triangle C5 | lucky sign seen (earshot: "a retro video game power-up sound" z +5.2) |
| oops | E5 -> C5 "uh-oh" | blocked a lucky sign |
| spawn | 50 % pulse sweeping 250 -> 780 Hz + a tiny noise tick | jinx appears |
| tension | exactly 1 s loop: 220 Hz pulse with a slow duty sweep + 110 Hz triangle, 8 Hz tremolo; every voice an integer number of cycles, so it loops seamlessly | gaze drone (Sfx raises pitch and volume) |
| tap | 30 ms pulse chirp 1.3 -> 0.7 kHz + noise tick | fairy cursor click |
| knock | triangle 270 -> 150 Hz + noise click | knock on wood |
| cover | low crunchy noise + triangle thump | hand covers |
| grab | 50 % pulse sweep 420 -> 900 Hz | grab |
| sparkle | fast C7-E7-G7 arpeggio, echo | not played (a sparkle click plays `clover`) |
| clover | G4 grace into C5, pulse + triangle body | clover pickup; `Sfx.Clover()` raises it up to an octave (earshot: "a retro video game coin pickup" z +6.3) |
| tick | short bright noise tick | clock / reel tick |
| ui_hover | 25 ms pulse chirp 1.4 -> 1.7 kHz | UI hover |
| ui_click | two-step 800 -> 1200 Hz blip | UI click |
| buy | A5 into an E6/A6 shimmer | purchase (earshot: "a retro video game coin pickup" z +5.8) |
| start | C5-E5-G5 run into a C major shimmer | game start |
| morning | C5-E5-G5-C6 bell arpeggio, pulse + triangle, echo | new day card |
| ominous | low pulse sliding C3 -> F#2 (a tritone) over a triangle drone and noise rumble | Friday the 13th |
| discover | G5-C6-E6 into a held G6 with vibrato, echo | new jinx in the book |
| page | noise swish whose rate rises and falls | book page turn |
| land | triangle thunk + short C5 | lottery digit lands |
| jackpot | C5-E5-G5 then a held C6 with vibrato over an E5/G5 shimmer and triangle C4 | jackpot |
| sad | G4-F#4-F4-E4 descending 50 % pulse "trombone", vibrato on the last note, low-passed | lottery miss |

About "beeps": a 2026-11-13 note asked to avoid sounds players hear as a cheap beep. earshot reads every 8-bit tone
as "a cheap synthesized beep" (clover z +4.0; a softer triangle-led clover scored higher, +4.5, so it was not
used), but none reads as the smoke-detector-like ding that caused the complaint (clover +1.0, buy +1.7, lucky +0.6).
Whether they fit is a listening call. The previous earshot-bank effects (incl. the kalimba clover) are backed up in
the session scratchpad (`backup_bank_sfx`).

# Music (`Resources/Music`)

All files: original chiptune, leveled to -20 LUFS integrated, true peak <= -1 dBTP, OGG Vorbis q6, 44.1 kHz stereo,
sample-exact length, played with `AudioSource.loop`. Each is written to loop: the file is the middle of three
rendered passes, so tails and echoes at the end carry into the start; the loop point measures no larger than the
track's own section starts. The day theme is the leitmotif: the title opens with its first arpeggio slowed down,
Friday quotes it in C harmonic minor, the week ending reprises it in D major.

| file | music | key / tempo | loop | notes |
|---|---|---|---|---|
| title.ogg | morning theme | C major, 100 BPM, 24 bars | 57.6 s | slow arpeggios, alarm-clock ticks; earshot "a music box melody" z +3.2 |
| day.ogg | day theme | C major, 132 BPM, 32 bars | 58.2 s | A A' B A'' |
| day3.ogg | day theme in minor | C harmonic minor, 138 BPM | 55.7 s | Friday the 13th; lead an octave down, creeping half-step bass and ostinato. Falls back to `day` if removed |
| ending.ogg | night theme | F major, 92 BPM, 24 bars | 62.6 s | slow arpeggios, clock-tick hats, echo on the lead |
| ending_week.ogg | day theme reprise | D major, 140 BPM | 54.9 s | octave-doubled lead, driving drums. Falls back to `ending` if removed |

`day1` / `day2` are not set, so Monday and Wednesday play `day`.
