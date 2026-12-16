# Technical Decisions: LastDecision 3D

Each entry records the context, the decision, the alternatives that were considered, the performance effect and the implementation complexity.
Status values: **Accepted** (approved plan), **Proposed** (needs explicit approval before it is applied), **Deferred** (revisit when the trigger condition is met).

---

## TD-01 Player movement: CharacterController
**Status:** Accepted
**Context:** The player walks through indoor and street locations, talks and inspects objects. There is no pushing of physics objects, ragdolls or vehicles. The prototype already uses `CharacterController` with camera-relative movement.
**Decision:** Keep `CharacterController`, moved into `PlayerMovementController`. Use its `slopeLimit` / `stepOffset` and a short SphereCast for reliable ground detection. Walk/run speeds, acceleration and turn speed come from `PlayerMovementConfigSO`.
**Alternatives:**
- *Kinematic Rigidbody:* needs custom collision resolution; more code for no gain here.
- *Dynamic Rigidbody:* physically reactive, but sliding, jitter on stairs and interpolation tuning are hard to control on mobile.
**Performance:** Cheapest option; one capsule sweep per `Move` call. Runs in `Update`, since CharacterController is not simulated by the physics step.
**Complexity:** Low.

## TD-02 Camera: Cinemachine 3.x
**Status:** Accepted and implemented in P2 (`com.unity.cinemachine` 3.1.8). Look input goes through `CameraLookController` instead of `CinemachineInputAxisController`, so touch-zone drags and mouse drags share one sensitivity model (degrees per screen height).
**Context:** The game needs a third-person orbit camera driven by touch drag, wall collision (the prototype camera clips through walls), and smooth blends to dialogue close-ups.
**Decision:** One `CinemachineCamera` with `OrbitalFollow` + `RotationComposer` + `Deoccluder` for gameplay, plus per-NPC or per-object dialogue cameras activated by priority. Look input comes from the Input System action via `CinemachineInputAxisController`, scaled by the sensitivity setting.
**Alternatives:**
- *Extend `OrbitCamera`:* SphereCast collision, damping and blend code all written and maintained by hand (about 300+ lines). Fine if no new packages are allowed.
- *Fixed or rail cameras:* cinematic, but weaker for free exploration.
**Performance:** The Deoccluder does a few raycasts per frame; negligible. The brain runs once per frame.
**Complexity:** Medium (setup and tuning on device).
**If rejected:** use the custom-camera alternative; the rest of the architecture is unaffected.

## TD-03 Input: Unity Input System (already installed)
**Status:** Accepted
**Context:** All gameplay code uses legacy `UnityEngine.Input`, and Active Input Handling is "Both". There is no touch support. The rules require touch controls plus keyboard/mouse in the Editor.
**Decision:** One `LastDecision.inputactions` asset:
- `Gameplay` map: `Move` (Vector2: stick/WASD/gamepad), `Look` (Vector2: touch-drag delta/mouse delta), `Sprint`, `Interact`, `Pause`.
- `UI` map: navigation/submit/cancel (Android back = cancel).
Touch: `OnScreenStick` (left zone) and `OnScreenButton` (interact, pause) from the Input System package. A custom `TouchLookZone` (right half of the screen) uses `EnhancedTouch` and tracks its own finger id, so the stick and look work at the same time. `GameStateMachine` enables only the map for the current state. After the migration, switch Active Input Handling to "Input System Package" only.
**Alternatives:** Keep legacy Input + a hand-rolled touch joystick: no action maps, multi-touch is fragile, and the API is on a deprecation path.
**As implemented (P2):** asset `Input/LastDecisionControls.inputactions` with the `Gameplay` map only (Pause and the `UI` map arrive with the pause menu and back button in P5). `InputService` owns a runtime copy of the asset and enables the map only in `Playing`; `GameStateMachine` does not know about input. `TouchLookZone` is a non-drawing UI `Graphic` that tracks its pointer id through the EventSystem rather than `EnhancedTouch`, so UI elements on top of it take their own touches automatically. Interact is polled with `WasPressedThisFrame()` because changing game state inside an action callback disables the map mid-processing. Active Input Handling is Input System only.
**Performance:** Event-driven, so no allocations during gameplay when actions are read via `ReadValue<T>()`.
**Complexity:** Medium.

## TD-04 Game content and configuration: ScriptableObjects
**Status:** Accepted
**Context:** The 4 decision events are hardcoded in `GameDatabase.cs`, and IDs are magic strings. The narrative scope needs much more content: dialogue per NPC, per day, with conditions.
**Decision:** `DecisionEventSO`, `DialogueSO`, `NpcProfileSO`, `EndingSO`, plus config SOs (`PlayerMovementConfigSO`, `CameraConfigSO`, `AudioCueLibrarySO`). Events reference each other **by asset reference**, not by string. Conditions and effects are small serializable structs (stat comparison, flag set/check, day check). SO assets are read-only at runtime.
**Alternatives:**
- *JSON/CSV:* friendlier for very large scripts and external writers; needs a custom importer and loses asset references.
- *Ink / Yarn Spinner:* very capable narrative languages; adds a third-party dependency and a learning curve. **Revisit if content grows past ~200 dialogue nodes** or a non-programmer writer joins.
**Performance:** Assets load with their scenes; negligible.
**Complexity:** Low–Medium (custom inspectors are optional).

## TD-05 Communication: C# events + ScriptableObject event channels
**Status:** Accepted
**Context:** The prototype has 5 static singletons that reference each other in both directions (Core→UI→Core).
**Decision:** Services expose C# events. Scene objects that need to talk to persistent objects without a direct reference use a few SO channels (`VoidEventChannelSO`, `StringEventChannelSO`). A single `GameRoot` gives explicit access to services. Subscribe in `OnEnable` and unsubscribe in `OnDisable`.
**Alternatives:**
- *Global message bus:* hides dependencies and is hard to debug.
- *DI framework (Zenject/VContainer):* powerful, but an external dependency without real need at this scale.
- *Keep singletons:* hidden coupling, which goes against the architecture rules.
**Performance:** Delegate invocation; no allocations if handlers don't capture.
**Complexity:** Low.

## TD-06 Game state management: explicit state machine
**Status:** Accepted
**Context:** In the prototype the player can move while the decision panel is open, and there is no pause.
**Decision:** An enum-based `GameStateMachine` (`MainMenu, Loading, Playing, Interacting, Paused, DayEnd, Ending`) with a transition table. Input maps, time scale and UI react to `StateChanged`. No generic hierarchical FSM framework.
**Complexity:** Low.

## TD-07 Scene management: Boot scene + Single-mode location scenes
**Status:** Accepted
**Decision:** `Boot` (persistent `GameRoot`), `MainMenu`, and one scene per location, loaded with `SceneManager.LoadSceneAsync(..., LoadSceneMode.Single)` behind a loading screen.
**Alternatives:** Additive location streaming: smoother transitions, but harder lifecycle and memory handling; not needed for 3 small locations. A single giant scene uses more memory, and the lighting bake becomes heavy.
**Performance:** Memory is freed between locations; the loading screen hides the hitch.
**Complexity:** Low–Medium.

## TD-08 Save data strategy
**Status:** Accepted
**Context:** `SaveSystem` writes JSON non-atomically, swallows all exceptions and has no version.
**Decision:** `SaveService` with a `version` field, an atomic write (write `*.tmp` → `File.Replace` / move), and validation, clamping and migration on load (v1 → v2 keeps existing saves). On a corrupt file: log an error, rename it to `.bak` and offer a new game. Autosave at day end, after each decision, and on `OnApplicationPause(true)`. Settings are stored separately.
**Alternatives:** PlayerPrefs (fine for settings only; unsuitable and unsafe for story state). Binary serialization (harder to debug and migrate). Cloud save (deferred; Play Games Services can be added later).
**Performance:** Saves are a few KB, so they happen synchronously at safe points with no measurable cost.
**Complexity:** Low.

## TD-09 Object pooling
**Status:** Deferred
**Context:** The game does not spawn many objects. The only churn is UI choice buttons (3–4 at a time) and one-shot SFX.
**Decision:** No pooling framework. Dialogue choices reuse a fixed set of pre-created buttons. `AudioService` uses a small fixed `AudioSource` pool. Use Unity's built-in `UnityEngine.Pool.ObjectPool<T>` if profiling ever shows churn.
**Complexity:** Low.

## TD-10 Addressables
**Status:** Deferred
**Trigger to revisit:** download size over 150 MB, downloadable content, or memory pressure the Profiler attributes to loaded-but-unused assets.
**Decision:** Built-in scenes and direct references. They are simpler, and 3 small locations don't need asset streaming.

## TD-11 URP mobile configuration
**Status:** Proposed (applied in phases P6/P7, with Profiler measurements before and after)
**Decision:**
- Two URP assets: `URP_Mobile_Low` and `URP_Mobile_High`, mapped to quality levels used on Android/iOS.
- Baked lighting (mixed/baked lights) + light probes for characters; **one** real-time directional light with shadows, shadow map ≤ 1024, distance ≤ 25 m, 1 cascade, hard shadows.
- HDR off on Low; MSAA off (Low) / 2× (High); render scale 0.8–0.85 on Low.
- SRP Batcher on; GPU instancing for repeated props; no depth or opaque texture unless an effect needs it.
- Post-processing: none on Low; light color grading only on High, if affordable.
- `Application.targetFrameRate` 60 (High) / 30 (Low); reduced while paused.
**Alternatives:** Built-in RP is legacy and not worth switching to. HDRP is not for mobile.
**Complexity:** Medium (mostly tuning).

## TD-12 Character animation
**Status:** Accepted
**Decision:** Humanoid rigs from the chosen asset pack with Mixamo-compatible clips. One shared `HumanoidLocomotion.controller` (blend tree on `Speed`, `Talk` layer or trigger) reused by the player and NPCs through Animator Override Controllers. Gameplay never depends on animation events. Animator culling mode *Cull Update Transforms* for NPCs.
**Complexity:** Medium.

## TD-13 Package hygiene
**Status:** Proposed (each removal needs your approval)
| Package | Recommendation | Reason |
|---|---|---|
| com.unity.ai.assistant (pre-release) | Remove | Editor tool, pre-release, unrelated to the game |
| com.unity.ai.inference | Remove | Unused |
| com.unity.ide.vscode | Remove | Deprecated in Unity 6; VS Code is supported via `com.unity.ide.visualstudio` |
| com.unity.modules.physicscore2d, vectorgraphics | Remove | 2D-only, unused |
| com.unity.collab-proxy | Remove if git is used | Avoid two version control systems |
| TextMesh Pro "Examples & Extras" folder | Remove | Clutter |
| com.unity.cinemachine | Added in P2 (3.1.8) | See TD-02 |

## TD-14 Version control
**Status:** Proposed (first action of P0)
**Decision:** git with a Unity `.gitignore` (ignore `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`), Git LFS for binaries (`*.fbx, *.png, *.psd, *.wav, *.ogg, *.mp3, *.tga, *.exr`), and Force Text serialization + Visible Meta Files (verify in Editor Settings).

## TD-15 Build configuration (Android first)
**Status:** Proposed (P0 sets the basics; P8 does the release)
**Decision:** IL2CPP, **ARM64** (ARMv7 optional), Android App Bundle for Play, managed stripping *Medium* (+ `link.xml` if reflection is needed), application identifier `digital.helal.lastdecision` (all platforms), landscape-only, target API per current Play policy. The release keystore lives outside the repository.
**Complexity:** Low.
