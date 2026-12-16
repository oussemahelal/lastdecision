# LastDecision — Unity 6 3D

A fully scripted 3D vertical slice for the LastDecision game concept.

## Unity
Target Editor: Unity 6000.5.6f1

## First launch
1. Open the project in Unity Hub.
2. Open `Assets/LastDecision/Scenes/Main.unity` (or use `LastDecision > Open Main Scene`).
3. Press Play. Play always starts from `Boot.unity`, which creates the game services and then loads the scene you had open.

`LastDecision > Create 3D Game Scene` regenerates `Main.unity` from scratch (asks before overwriting).

## Project layout
- `Assets/LastDecision/Scripts/`: runtime code (`LastDecision.Runtime` assembly): `Core/`, `Controls/`, `Narrative/`, `Gameplay/` (`Player/`, `Camera/`), `UI/`
- `Assets/LastDecision/Prefabs/PlayerRig.prefab`: player, Cinemachine camera and touch HUD (rebuild with `LastDecision > Rebuild Player Rig Prefab`)
- `Assets/LastDecision/Input/`: input actions; `Assets/LastDecision/Data/Config/`: movement and camera tuning
- `Assets/LastDecision/Editor/`: editor tools (`LastDecision.Editor` assembly)
- `Assets/LastDecision/Data/Story/`: story content (`StoryConfig` + one asset per decision event)
- `Assets/LastDecision/Tests/EditMode/`, `Tests/PlayMode/`: tests (Window > General > Test Runner)
- Planning docs: `PROJECT_CONTEXT.md`, `ARCHITECTURE.md`, `TECHNICAL_DECISIONS.md`, `DEVELOPMENT_ROADMAP.md`

## Controls
- Touch: left stick to move, drag anywhere else to look, USE to interact, tap a choice to decide (two fingers can move and look at once)
- Keyboard and mouse: WASD or arrows to move, Shift to run, right mouse button + drag to look, E to interact
- Gamepad: left stick to move (press to run), south button to interact

## Systems included
- Boot scene with `GameRoot` (game state machine, async scene loading, save and story services)
- 3D player controller (CharacterController) and Cinemachine third-person camera that stays out of walls
- Input System actions with on-screen touch controls; all gameplay input is off while a decision is open
- Procedural 3D environment
- Data-driven decisions (ScriptableObject assets)
- Persistent player stats and day progression
- Versioned, atomic JSON save (also saved when the app is backgrounded)
- Decision UI and stats bar
- Android player settings

The project intentionally uses generated primitives and code so it does not depend on external art packs.
