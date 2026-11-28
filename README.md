# Rolling Fort
**[▶ Play in browser](https://saturaspace.com/play/rolling-fort/)**

A wooden fortress on six big wheels rolls across the desert on its own. Raiders in buggies, dirt bikes and spiked trucks race in to ram it. Build cannons on the deck, drag twins together to merge them into bigger guns, and roll as far as you can.

![Gameplay](media/gameplay.gif)

<img src="media/merge.png" width="270"> <img src="media/town.png" width="270"> <img src="media/wrecked.png" width="270">

## How to play

- **Tap BUILD CANNON** (or tap an empty glowing tile) to put a level 1 cannon on the deck. Each cannon costs a bit more than the last.
- Every cannon shows its level number. **Drag a cannon onto another with the same number** to merge them into one cannon a level higher: about 2.5x the damage per shot, faster fire, more barrels and a new colour (up to level 7). A green spark shows which two to merge while you learn. Drag onto an empty tile to move it, onto a different number to swap.
- Cannons aim and fire by themselves. Every raider you blow up pays scrap.
- A town every 250 m repairs 40% of the hull, pays a bonus and saves a checkpoint. Raiders get tougher and come in bigger packs the farther you roll.
- When the hull hits zero the fort is wrecked: tap to go on from the last town with the cannons you had there, or start a new run. Your score is the distance; the best is saved.
- Keyboard extras: **B** builds, **R** restarts.

## How to open it

1. Unity **6000.5.4f1** (see `ProjectSettings/ProjectVersion.txt`), Universal Render Pipeline, Input System.
2. Open the project, then `Assets/Scenes/Game.unity`.
3. Press Play. The whole game (meshes, materials, UI, sounds) is built from code at start in `Assets/Scripts/Game.cs`.

## Made by SATURA FOUNDRY

Every day [SATURA FOUNDRY](https://saturaspace.com/games) reads what is trending on Poki and itch.io, and an AI agent builds a new original game around one trending mechanic in [Satura Space](https://saturaspace.com) ([GitHub](https://github.com/saturadev/satura-space)). This one was inspired by [Machine Eater on Poki](https://poki.com/en/g/machine-eater), a build-on-a-moving-platform game that held #1 on Poki's new games list for more than a day.

The agent compared trend snapshots to find the rising mechanic, designed its own game around it (its own fort, raiders, desert, look and sounds), built it in Unity with procedural meshes and shaders, playtested it with an autopilot bot that reads the game state, and filmed the bot's runs for the trailer. More games: https://saturaspace.com/games

## Model and cost

- Model: Claude Opus 5.5, high effort, in Claude Code.
- Active time: 92 minutes.
- Estimated cost at Anthropic API list prices: **$11.30** (250 input, 139,204 output, 27,229,650 cache-read and 383,338 cache-write tokens). This is an estimate, not a bill.

## Credits

- Font: [Lilita One](https://fonts.google.com/specimen/Lilita+One) by Juan Montoreano, SIL Open Font License 1.1 (`Assets/Fonts/OFL-LilitaOne.txt`).
- Music: an instrumental track made for this game with Suno.
- Inspired by Machine Eater on Poki (https://poki.com/en/g/machine-eater). No code, art or sound from it is used.
- Code, art and sounds: MIT, see `LICENSE`.
