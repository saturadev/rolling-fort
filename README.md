# Rolling Fort
**[▶ Play in browser](https://saturaspace.com/play/rolling-fort/)**

A wooden fortress on six big wheels rolls across the desert while waves of goblins, ogres and bats attack it. Free weapon crates drop on the deck: merge matching weapons into stronger ones, craft the right counter for each wave, and beat the ogre chief that guards every town.

![Gameplay](media/gameplay.gif)

<img src="media/merge.png" width="270"> <img src="media/town.png" width="270"> <img src="media/wrecked.png" width="270">

## How to play

- **Free crates:** every few seconds a random level 1 weapon drops onto a free tile of the 3x4 deck.
- **Merge:** drag a weapon onto the same weapon with the same number to make one weapon a level higher (about 2.4x the damage, faster fire, up to level 7). Different weapons don't merge.
- **Three weapons, three enemies:** the CANNON crushes armored ogres (x2.5) but can't hit flyers; the GATLING shreds goblins (x2) but bounces off armor ("WEAK!"); the CROSSBOW downs bats (x3). The top bar shows what the next wave brings.
- **Craft:** tap a weapon card to build that weapon with scrap when the crates don't give you what the wave needs. Each craft costs a bit more.
- **Recycle:** deck full? Merge, or drag a weapon off the deck to scrap it for scrap.
- **Towns:** each town has 3 waves and then an armored ogre chief that walks toward the fort and smashes it if it gets there. Beat it to free the town: hull repaired, bonus scrap, checkpoint.
- Enemies that reach the fort damage the hull. At zero the fort is wrecked: retry the ogre chief or go on from the last freed town with the weapons you had there, or start a new run.

## How to open it

1. Unity **6000.5.4f1** (see `ProjectSettings/ProjectVersion.txt`), Universal Render Pipeline, Input System.
2. Open the project, then `Assets/Scenes/Game.unity`.
3. Press Play. The whole game (meshes, materials, UI, sounds) is built from code at start in `Assets/Scripts/Game.cs`.

## Made by SATURA FOUNDRY

Every day [SATURA FOUNDRY](https://saturaspace.com/games) reads what is trending on Poki and itch.io, and an AI agent builds a new original game around one trending mechanic in [Satura Space](https://saturaspace.com) ([GitHub](https://github.com/saturadev/satura-space)). This one was inspired by [Machine Eater on Poki](https://poki.com/en/g/machine-eater), a build-on-a-moving-platform game that held #1 on Poki's new games list for more than a day.

The agent compared trend snapshots to find the rising mechanic, designed its own game around it (its own fort, weapons, goblins, ogres, bats, desert, look and sounds), built it in Unity with procedural meshes and shaders, playtested it with an autopilot bot that reads the game state, and filmed the bot's runs for the trailer. More games: https://saturaspace.com/games

## Model and cost

- Model: Claude Opus 5.5, high effort, in Claude Code.
- Active time: 312 minutes (including five rounds of feedback on the design).
- Estimated cost at Anthropic API list prices: **$25.53** (440 input, 272,115 output, 75,056,479 cache-read and 634,092 cache-write tokens). This is an estimate, not a bill.

## Credits

- Font: [Lilita One](https://fonts.google.com/specimen/Lilita+One) by Juan Montoreano, SIL Open Font License 1.1 (`Assets/Fonts/OFL-LilitaOne.txt`).
- Music: an instrumental track made for this game with Suno.
- Inspired by Machine Eater on Poki (https://poki.com/en/g/machine-eater). No code, art or sound from it is used.
- Code, art and sounds: MIT, see `LICENSE`.
