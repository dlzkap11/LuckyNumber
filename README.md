<p align="center">
  <b>English</b> · <a href="README.ko.md">한국어</a>
</p>

<p align="center">
  <img src="Docs/images/cover.png" alt="Jinx Fairy" width="420">
</p>

<h1 align="center">Jinx Fairy</h1>

<p align="center">
  <b>You're the invisible luck fairy. Keep your human lucky all week, right up to Friday the 13th.</b><br>
  Made in Unity for the <a href="https://itch.io/jam/official-unity-game-jam-2026">Official Unity Game Jam 2026</a> (theme: <i>Lucky Number</i>)
</p>

<p align="center">
  <a href="https://dlzkap11.itch.io/jinxfairy"><b>▶ Play in your browser on itch.io</b></a>
</p>

---

## About

You are a luck fairy, and you are also the mouse cursor. Your human has no idea you exist. They wake up,
ride the bus and sit through a day at the office, and everywhere they look there are omens: a black cat,
a broken mirror, bus No. 44, the 13th floor, a $6.66 receipt. Each one they *see* drains their luck.

A dotted line shows where they are about to look. Get there first and block the jinx. Lucky signs like a
four-leaf clover, 7:07 on the clock or a $7.77 total have to be seen, so never block those.

Every night the day's luck becomes a lottery ticket: lucky days roll **777**, unlucky days roll **666**.
Survive Monday and Wednesday, then face **Friday the 13th** and the big ticket that counts the luck of the
whole week.

<p align="center">
  <img src="Docs/images/commute.png" alt="The gaze heads for bus No. 44 while the fairy moves in to cover it" width="49%">
  <img src="Docs/images/office.png" alt="Dragging the finger away from the 13th-floor button" width="49%">
</p>

## Features

- **34 superstitions** from around the world, from unlucky 4 and 13 to lucky 7 and 888, each recorded in
  the Jinx Book the first time you meet it.
- **A three-day week** (Monday, Wednesday, Friday the 13th), each day split into morning at home, the
  commute and the office, and each day faster and busier than the last.
- **Four ways to block**, matched to each jinx: click, hold, drag and mash.
- **The Fairy's Rest**: spend clover from sparkles on charms such as the Horseshoe, Lucky Eye or Clover Charm.
- **Fever Time**: catch the rare golden star to stop time and grab every sparkle.
- Pixel art, chiptune music and 8-bit sound effects, all made for this game.
- Playable in **English and Korean**: switch with the button at the top right of the title screen.

<p align="center">
  <img src="Docs/images/shop.png" alt="The Fairy's Rest shop" width="49%">
  <img src="Docs/images/lottery.png" alt="A 777 jackpot on the nightly lottery ticket" width="49%">
</p>

## Controls

| Input | Action |
| --- | --- |
| Mouse move | Move the luck fairy (you are the cursor) |
| Left click | Block a jinx, pick up sparkles, press buttons |
| Hold left button | Keep a jinx covered (**HOLD** jinxes) |
| Click and drag | Drag a jinx out of sight (**DRAG** jinxes) |
| Click rapidly | Mash a jinx away (**MASH** jinxes) |

Each jinx shows its verb on a small chip above it.

## Building from source

- **Unity 6000.6.4f1** with URP (2D renderer) and the Input System, plus the **Web Build Support** module
  for the browser build.
- Third-party Asset Store packages are kept out of git (see `.gitignore`). Import them into
  `Assets/Imports/` before opening the scene:
  - [DOTween](https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676) by Demigiant (free)
  - [Feel](https://assetstore.unity.com/packages/tools/particles-effects/feel-183370) by More Mountains (paid)
- Open `Assets/Scenes/Main.unity` and press Play.
- **Web build:** menu **LuckyNumber › Build WebGL**. It writes `Builds/WebGL` with the `ItchFit` template
  (`Assets/WebGLTemplates/ItchFit`), Gzip compression and a decompression fallback, ready to zip and upload
  to itch.io.

### Project layout

| Path | What's there |
| --- | --- |
| `Assets/Scripts/GameManager*.cs` | The week flow, shop, Fever Time and jinx spawning |
| `Assets/Scripts/UI/GameUI*.cs` | HUD, title, shop, jinx book and nightly lottery card |
| `Assets/Scripts/Gameplay/` | Jinx blocks, the protagonist, the fairy cursor, sparkles, the gaze line |
| `Assets/Data/` | Jinx and time-slot data, art sets |
| `Assets/Editor/` | Scene and data setup, art importers, the WebGL builder |
| `Assets/Audio/` | Music and sound effects; see [SOUNDS.md](Assets/Audio/SOUNDS.md) |
| `Tools/Aseprite/` | Lua scripts that draw the pixel art in Aseprite |

## Credits

Solo project by **Ceiling_Paper**: design, code, art and audio.

- **Feel** by More Mountains, **DOTween** by Demigiant
- **Orange Kid** font by Typodermic Fonts (Ray Larabie), **Galmuri** font by Lee Minseo (SIL OFL 1.1)
- Music and sound effects are original and made for this game. Details are in [CREDITS.md](CREDITS.md).

### Generative AI

This game was made with help from Anthropic's Claude (through Claude Code). Most of the C# code was written
with Claude, the pixel art was drawn by Lua scripts written with Claude, and the music and sound effects were
synthesized by Python scripts written with Claude, and the in-game text, the itch.io page and this README were
drafted with Claude. No text-to-image or text-to-music generators were used.
