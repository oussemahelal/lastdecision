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
- `Assets/LastDecision/Scripts/`: runtime code (`LastDecision.Runtime` assembly): `Core/`, `Narrative/`, `Gameplay/`, `UI/`
- `Assets/LastDecision/Editor/`: editor tools (`LastDecision.Editor` assembly)
- `Assets/LastDecision/Data/Story/`: story content (`StoryConfig` + one asset per decision event)
- `Assets/LastDecision/Tests/EditMode/`: EditMode tests (Window > General > Test Runner)
- Planning docs: `PROJECT_CONTEXT.md`, `ARCHITECTURE.md`, `TECHNICAL_DECISIONS.md`, `DEVELOPMENT_ROADMAP.md`

## Controls
- WASD: move
- Right mouse button + mouse: orbit camera
- E: interact with nearby decision object
- UI buttons: make decisions

## Systems included
- Boot scene with `GameRoot` (game state machine, async scene loading, save and story services)
- 3D player controller and third-person camera (locked while a decision is open)
- Procedural 3D environment
- Data-driven decisions (ScriptableObject assets)
- Persistent player stats and day progression
- Versioned, atomic JSON save (also saved when the app is backgrounded)
- Decision UI and stats bar
- Android player settings

The project intentionally uses generated primitives and code so it does not depend on external art packs.
