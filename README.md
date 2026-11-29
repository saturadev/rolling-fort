# Rolling Fort
**[▶ Play in browser](https://saturaspace.com/play/rolling-fort/)**

A wooden fortress on six big wheels rolls across the desert on its own. Goblins and ogres run at it, climb aboard and grab your cannons, bombers throw dynamite, and an ogre chief guards every town. Merge cannons into bigger guns, tap the boarders off, and free the towns one by one.

![Gameplay](media/gameplay.gif)

<img src="media/merge.png" width="270"> <img src="media/town.png" width="270"> <img src="media/wrecked.png" width="270">

## How to play

- **Tap BUILD CANNON** (or an empty glowing tile) to put a level 1 cannon on the deck. Each cannon costs a bit more than the last. Cannons aim and fire by themselves; every enemy you blow up pays scrap.
- Every cannon shows its level number. **Drag a cannon onto another with the same number** to merge them into one cannon a level higher: about 2.5x the damage, faster fire, more barrels and a new colour (up to level 7). A green spark shows which two to merge while you learn.
- **Boarders:** goblins and ogres that reach the fort jump onto the deck. A grabbed cannon stops firing and can't be moved or merged, and every boarder wrecks the hull while it stays. **Tap them** to kick them off (goblins take one tap, ogres three) for scrap.
- **Dynamite:** bomber goblins and the ogre chief throw sticks at the deck. A red circle marks the tile. Drag the cannon out before it lands, or it loses a level (a level 1 cannon is destroyed).
- **Ogre chief:** every 220 m a giant ogre blocks the road, throws boulders at the hull and dynamite at the deck. Beat it to free the town: hull repaired, bonus scrap and a checkpoint.
- When the hull hits zero the fort is wrecked: tap to retry the ogre chief (or go on from the last freed town) with the cannons you had there, or start a new run.
- Keyboard extras: **B** builds, **R** restarts.

## How to open it

1. Unity **6000.5.4f1** (see `ProjectSettings/ProjectVersion.txt`), Universal Render Pipeline, Input System.
2. Open the project, then `Assets/Scenes/Game.unity`.
3. Press Play. The whole game (meshes, materials, UI, sounds) is built from code at start in `Assets/Scripts/Game.cs`.

## Made by SATURA FOUNDRY

Every day [SATURA FOUNDRY](https://saturaspace.com/games) reads what is trending on Poki and itch.io, and an AI agent builds a new original game around one trending mechanic in [Satura Space](https://saturaspace.com) ([GitHub](https://github.com/saturadev/satura-space)). This one was inspired by [Machine Eater on Poki](https://poki.com/en/g/machine-eater), a build-on-a-moving-platform game that held #1 on Poki's new games list for more than a day.

The agent compared trend snapshots to find the rising mechanic, designed its own game around it (its own fort, goblins, ogres, desert, look and sounds), built it in Unity with procedural meshes and shaders, playtested it with an autopilot bot that reads the game state, and filmed the bot's runs for the trailer. More games: https://saturaspace.com/games

## Model and cost

- Model: Claude Opus 5.5, high effort, in Claude Code.
- Active time: 261 minutes.
- Estimated cost at Anthropic API list prices: **$19.53** (374 input, 212,704 output, 55,155,176 cache-read and 530,371 cache-write tokens). This is an estimate, not a bill.

## Credits

- Font: [Lilita One](https://fonts.google.com/specimen/Lilita+One) by Juan Montoreano, SIL Open Font License 1.1 (`Assets/Fonts/OFL-LilitaOne.txt`).
- Music: an instrumental track made for this game with Suno.
- Inspired by Machine Eater on Poki (https://poki.com/en/g/machine-eater). No code, art or sound from it is used.
- Code, art and sounds: MIT, see `LICENSE`.
