# LastDecision — Unity 6 3D

A fully scripted 3D vertical slice for the LastDecision game concept.

## Unity
Target Editor: Unity 6000.5.6f1

## First launch
1. Open the project in Unity Hub.
2. Open `Assets/LastDecision/Scenes/Main.unity`.
3. If the scene is missing, use `LastDecision > Open Main Scene` (it generates the scene when needed).
   `LastDecision > Create 3D Game Scene` regenerates it from scratch (asks before overwriting).
4. Press Play.

## Controls
- WASD: move
- Right mouse button + mouse: orbit camera
- E: interact with nearby decision object
- UI buttons: make decisions

## Systems included
- 3D player controller
- Third-person camera
- Procedural 3D environment
- Data-driven branching decisions
- Persistent player stats
- JSON save/load
- Day progression
- Consequences
- Decision UI
- World reaction hook
- Android player settings

The project intentionally uses generated primitives and code so it does not depend on external art packs.
