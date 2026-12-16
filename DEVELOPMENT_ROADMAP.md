# Development Roadmap: LastDecision 3D

Target: a landscape, Android-first 3D narrative exploration game with 3 locations, NPC dialogue and a multi-day branching story. iOS is kept compatible.
See ARCHITECTURE.md for the target design and TECHNICAL_DECISIONS.md (TD-xx) for the reasoning.

**Working rule:** each phase starts only after approval, and the game must stay playable in the Editor at the end of every task.

## Phase order and dependencies
```
P0 Stabilize ─► P1 Foundation ─► P2 Player & Camera ─► P3 Interaction & NPCs ─► P4 Narrative ─► P5 UI/UX ─► P8 Release
                                        │                     │
                                        └──► P6 Art/Anim/Audio ◄┘   (starts after P2, finishes before P8)
                                        └──► P7 Optimization        (device profiling from P2 onward, final pass before P8)
```
| Phase | Complexity | Depends on |
|---|---|---|
| P0 Stabilize | Low | — |
| P1 Foundation | Medium | P0 |
| P2 Player & Camera | Medium–High | P1 (+ TD-02 approval) |
| P3 Interaction & NPCs | Medium | P2 |
| P4 Narrative & Progression | High | P3 |
| P5 UI/UX | Medium | P1, P4 |
| P6 Art, Animation, Audio | Medium–High | P2, P3 |
| P7 Mobile Optimization | Medium | P2 (continuous), P6 |
| P8 Testing & Release | Medium | all |

---

## P0: Stabilize the prototype
**Objective:** a safe, version-controlled project that builds and runs on an Android device without changing gameplay.

| # | Task | Details | Cx |
|---|---|---|---|
| 0.1 | Version control | `git init`, Unity `.gitignore`, Git LFS for binaries; verify Force Text + Visible Meta Files; initial commit (TD-14) | Low |
| 0.2 | Fix the build break | Move `SceneBootstrap.cs` and `AutoSceneCreator.cs` to `Assets/LastDecision/Editor/`; remove the bad `optionPrefab` assignment | Low |
| 0.3 | Stop the forced scene open | Make `AutoSceneCreator` a menu-only action (no `[InitializeOnLoad]` auto-open) | Low |
| 0.4 | Remove deprecated APIs | `FindObjectsByType(FindObjectsInactive)` overload; `textWrappingMode` instead of `enableWordWrapping` | Low |
| 0.5 | Build settings | Add `Main.unity` to Build Settings; add the iOS bundle identifier (Android's was already set); ARM64; landscape left/right only; bump the README Unity version | Low |
| 0.6 | Package cleanup | Only the TD-13 removals you approve | Low |

- **Scripts touched:** SceneBootstrap, AutoSceneCreator, GameManager, WorldEventController, DecisionUI (minimal edits).
- **Risks:** moving scripts can break scene references. Mitigation: move them with their `.meta` files (GUIDs are kept); these two scripts are not used in the scene.
- **Acceptance:** zero compile errors and zero CS0618 warnings; an Android development build installs and runs the current slice on a device in landscape.

---

## P1: Foundation
**Objective:** the core architecture in place, with the existing decision loop running on it unchanged.

| # | Task | Details | Cx |
|---|---|---|---|
| 1.1 | Folders, namespaces, asmdefs | `LastDecision.Runtime`, `LastDecision.Editor`, test asmdefs; namespaces `LastDecision.<Area>` | Low |
| 1.2 | Boot scene + `GameRoot` | Persistent root; play-mode helper that loads Boot first when you press Play in any scene | Med |
| 1.3 | `GameStateMachine` | Enum states, transition table, `StateChanged` | Low |
| 1.4 | `SceneLoader` | Async Single-mode loads, progress events, spawn at `LocationContext` | Med |
| 1.5 | `SaveService` v1 | Versioned, atomic, validated; reads the existing `lastdecision_save.json` | Low |
| 1.6 | Data assets | `DecisionEventSO` + migrate the 4 events from `GameDatabase`; event references by asset | Med |
| 1.7 | `StoryService` | Replaces `GameManager` stat logic (reuses `PlayerState.Clamp`); explicit day-advance flag instead of `"morning"` | Med |
| 1.8 | Retire singletons | `GameDatabase`, `WorldEventController`, `WorldDirector` replaced; `DecisionUI` listens to events | Med |

- **Scripts:** GameRoot, GameStateMachine, GameState, SceneLoader, LocationContext, SaveService, SaveData (v1), StoryService, StoryState, DecisionEventSO, StatEffect, VoidEventChannelSO, StringEventChannelSO.
- **Assets:** Boot.unity, 4 DecisionEventSO assets, channel assets.
- **Risks:** a regression in the decision loop. Mitigation: migrate one system at a time and play through the loop after each step; EditMode tests for StoryService effects and save round-trip.
- **Acceptance:** Boot → Main loads; the 4-event loop works exactly as before; an existing save file is still loaded; no `FindObjectOfType` / static `Instance` left in gameplay code (except `GameRoot`).

**Status (implemented):** all tasks done. Deviations from the task list above:
- `LocationContext` moved to P3: nothing needs spawn points until location doors exist.
- SO event channels moved to P2: their first consumer is the touch interact/pause buttons.
- `GameState` has only the states in use (`Boot, Loading, Playing, Interacting`). Paused, DayEnd and the rest are added with their features.
- Added `StoryConfigSO` (start event, event list for save lookup, starting stats, minimum energy on a new day). `StoryState` kept the existing name `PlayerState` so the save format is unchanged.
- Part of 2.6 done early: movement, orbit and interaction are ignored while a decision is open. There is no cancel button yet (P3), so an open decision must be answered.
- Bug fixed: the stats bar was never connected to `DecisionUI` in `Main.unity`, so it never updated.

**Verification (Unity 6000.5.6f1, batch mode):** 18/18 EditMode and 3/3 PlayMode tests pass, with no compiler warnings in project code and no missing scripts. The PlayMode tests run the shipped scenes: Boot → Main, a full day of decisions with stats-bar updates and the day-2 rollover, save and restore after a restart, and blocking a second interaction while a decision is open. Pressing Play while editing `Main.unity` was checked to start in Boot and reach Main.
Run them with: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode` (or `PlayMode`).

**Bug fixes after P1** (each covered by a PlayMode test that failed before the fix):
- The camera clipped through walls. `OrbitCamera` now sphere-casts from the player and stays in front of obstacles. Smoothing is now exponential, so it feels the same at any frame rate.
- The player could walk off the ground and fall forever. Invisible `WorldBounds` colliders now line the ground's edges.
- The UI used Constant Pixel Size. The canvas now scales with screen size (1920×1080 reference, match 0.5).
- Removed the unused inactive `OptionButton` template from `Main.unity`.
`SceneBootstrap` generates all of the above, so a regenerated scene matches.

---

## P2: 3D player and camera
**Objective:** responsive movement and camera on touch and in the Editor.

| # | Task | Details | Cx |
|---|---|---|---|
| 2.1 | Input actions asset | `Gameplay` + `UI` maps (TD-03); `InputService` switches maps on state change | Med |
| 2.2 | `PlayerInputController` | Reads actions; exposes Move/Look/Sprint; Interact/Pause events | Low |
| 2.3 | `PlayerMovementController` | CharacterController, walk/run, acceleration, smooth turn, gravity, SphereCast ground check, slopes and steps; `PlayerMovementConfigSO` | Med |
| 2.4 | Camera rig | Cinemachine OrbitalFollow + RotationComposer + Deoccluder (TD-02), `CameraConfigSO`, sensitivity | Med |
| 2.5 | Touch HUD | `OnScreenStick` (left), `TouchLookZone` (right, own finger id), Interact and Pause `OnScreenButton`s; buttons ≥ 120 px at 1080p | Med |
| 2.6 | State gating | Gameplay map off in Interacting/Paused/Loading; no movement behind UI | Low |
| 2.7 | Player prefab | Player + camera rig + HUD prefabs; placeholder capsule kept until P6 | Low |
| 2.8 | Collision layers | `Player`, `Interactable`, `NPC`, `CameraIgnore` layers; physics matrix | Low |

- **Replaces:** ThirdPersonController, OrbitCamera.
- **Risks:** finger conflicts between stick, look and UI; slow camera feel on small screens. Mitigation: dedicated screen zones, a check for touches that start over UI, and early device testing.
- **Acceptance:** on a real Android device you can move and look at the same time with two fingers; the camera never goes through walls; no movement while a panel is open; keyboard, mouse and gamepad still work in the Editor; 60 FPS on the reference mid-range device in the test scene.

**Status (implemented, 2026-12-17):** tasks 2.1–2.7 done; 2.8 partly. Cinemachine 3.1.8 installed.
- **Input:** `Input/LastDecisionControls.inputactions`, with a `Gameplay` map: Move (WASD, arrows, gamepad left stick), Look (mouse delta while the right button is held), Sprint (Shift, left-stick press) and Interact (E, gamepad south).
  - `InputService` (created by `GameRoot`) works on its own copy of the asset and enables the map only in `Playing`.
  - Active Input Handling is now Input System only.
- **Player:** `PlayerInputController` (input) → `PlayerMovementController` (CharacterController: camera-relative walk and run, acceleration, smooth turning, gravity, slope limit 45°, step offset 0.3 m), tuned in `Data/Config/PlayerMovementConfig.asset`.
- **Camera:** `CinemachineCamera` with OrbitalFollow (sphere, world-space binding), RotationComposer and Deoccluder (pulls the camera in front of walls; ignores the Player and Interactable layers).
  - `CameraLookController` turns touch drags and mouse drags into orbit angles. Sensitivity is in degrees per screen height, so it feels the same at any resolution.
  - Settings are in `Data/Config/CameraConfig.asset`.
- **Touch HUD:**
  - `OnScreenStick` at bottom left (knob 190 px, range 120 px at 1080p).
  - A USE `OnScreenButton` at bottom right (230 px).
  - A full-screen `TouchLookZone` underneath that follows only the finger that started on it and draws nothing.
  - `GameplayHud` hides the controls outside `Playing`, which also releases held fingers.
- **Prefab:** `Prefabs/PlayerRig.prefab` (player, brain camera, follow camera, HUD), built by `LastDecision > Rebuild Player Rig Prefab`.
  - `SceneBootstrap` places it, and `Main.unity` was migrated to it.
  - `OrbitCamera` and `ThirdPersonController` were removed.
- **Layers:** `Player` (8) and `Interactable` (9).
  - `InteractionSystem` now searches only the Interactable layer, without allocating, and picks the nearest available target.

Deviations:
- Pause button deferred to P5, together with the pause menu it opens.
- `PlayerAnimationController` deferred to P6, when there is a rigged character.
- No touch run; touch speed scales with how far the stick is pushed.
- The `UI` action map stays the module's default actions until P5 (Android back button).
- SO event channels were not needed: the HUD drives the Input System directly through its virtual gamepad.
- Look uses the custom `CameraLookController` rather than `CinemachineInputAxisController`, so touch-zone and mouse input share one sensitivity model.
- No `NPC` / `CameraIgnore` layers yet (P3, with NPCs).

Bugs found and fixed while verifying:
- **CharacterController movement was lost at high frame rates.** The default `minMoveDistance` (0.001 m) silently dropped the small steps of accelerating movement above about 300 fps. It is now set to 0.
- **The USE button corrupted the Input System's event processing.** It opened a decision from inside the action callback, which disabled the action map while the Input System was still iterating it. Interact is now polled in `Update`.
- **Shared action asset kept stale device bindings.** Enabling actions on the shared asset left resolved device bindings behind; `InputService` now uses its own copy.

**Verification (Unity 6000.5.6f1, batch mode):** 18/18 EditMode and 16/16 PlayMode tests pass, with no compiler warnings in project code and no errors or exceptions in the test log. The 9 new PlayMode tests in `PlayerControlsPlayModeTests` drive the shipped scenes with simulated keyboard, mouse and touchscreen devices (`InputTestFixture`):
- W walks away from the camera without sideways drift and turns the player; Shift+W covers clearly more ground.
- The player comes to rest and stays grounded after release.
- Mouse look works only while the right button is held, and pitch stays clamped.
- The touch stick moves the player and lifting the finger stops it.
- A drag on the look zone turns the camera.
- Two fingers move and look at the same time.
- USE opens the decision next to the envelope, hides the touch controls, and brings them back after choosing.
- While a decision is open, keys and mouse neither move the player nor turn the camera, and a second E is ignored.
- E with nothing in reach does nothing.
- The existing wall test now checks the Cinemachine camera against the Office wall.
Not yet verified on a physical Android device, including the 60 FPS target; that is part of P7 device testing.

---

## P3: Interaction and NPCs
**Objective:** one reusable interaction pipeline for objects, doors and NPCs.

| # | Task | Details | Cx |
|---|---|---|---|
| 3.1 | `IInteractable` + `PlayerInteractionController` | `OverlapSphereNonAlloc` on the Interactable layer about 10× per second; nearest valid target in front of the player; `TargetChanged` event; one interaction at a time; cancel | Med |
| 3.2 | Interaction prompt | World-anchored prompt (screen-space overlay that follows `PromptAnchor`); the interact button is enabled only when there is a target | Low |
| 3.3 | Highlight feedback | Shared highlight (rim material swap or outline on a `MaterialPropertyBlock`) + SFX cue | Low |
| 3.4 | `DecisionTrigger` | Replaces `WorldInteractable`; starts a `DecisionEventSO` | Low |
| 3.5 | `InspectableObject` | Description/close-up camera, optional flag effect | Low |
| 3.6 | `LocationDoor` | Requests a location change through SceneLoader | Low |
| 3.7 | `NpcController` + `NpcProfileSO` | Idle, turn to face the player, start dialogue (stub until P4), cheap update (no per-frame AI) | Med |
| 3.8 | `WorldStateBinder` | Shows or hides objects and NPCs by day, flag or condition | Low |

- **Risks:** targets flicker between two nearby objects. Mitigation: hysteresis (keep the current target unless another is clearly closer).
- **Acceptance:** the prompt shows for the nearest target only; interacting works with the touch button and E; a door moves the player to another location; an NPC turns and starts an interaction; nothing allocates per frame (checked in the Profiler).

---

## P4: Narrative and progression
**Objective:** a complete multi-day story across 3 locations with endings and reliable save/resume.

| # | Task | Details | Cx |
|---|---|---|---|
| 4.1 | Conditions and effects | Serializable `Condition` (stat compare, flag, day) and `Effect` (stat delta, flag set) | Med |
| 4.2 | `DialogueSO` + `DialogueRunner` | Node list, speaker, line, choices filtered by condition, effects, next node | Med |
| 4.3 | Dialogue UI | Typewriter with tap-to-complete, choice buttons (pre-created, reused), speaker name | Med |
| 4.4 | Camera during dialogue | Priority switch to the NPC dialogue camera; blend back | Low |
| 4.5 | Day cycle | Day start/end events, DayEnd summary screen, energy/stress rules, autosave | Med |
| 4.6 | Endings | `EndingSO` conditions resolved at the final day; ending screen → menu | Med |
| 4.7 | `SaveService` v2 | Flags, location, completed events; v1→v2 migration; save on `OnApplicationPause(true)` | Low |
| 4.8 | Content pass 1 | Rewrite the 4 existing decisions as NPC/object dialogue; add day 2–3 content | High (writing) |

- **Risks:** content volume and branching explosion. Mitigation: a small node format, flags instead of deep branches, a content checklist per day; revisit Ink/Yarn (TD-04) at about 200 nodes.
- **Acceptance:** a full 3-day playthrough reaches at least 2 different endings depending on choices; killing the app mid-day and relaunching resumes at the same location with the same stats and flags; EditMode tests cover conditions, effects and save migration.

---

## P5: UI/UX
**Objective:** complete, responsive, touch-friendly UI flow.

| # | Task | Details | Cx |
|---|---|---|---|
| 5.1 | Canvas standard | Scale With Screen Size 1920×1080, match 0.5; shared TMP font and styles | Low |
| 5.2 | `SafeAreaFitter` | Applied to HUD and screen roots; re-applied on resolution change | Low |
| 5.3 | Main menu | Continue (only if a save exists), New Game (confirm overwrite), Settings, Quit (Android) | Low |
| 5.4 | HUD | Day, stats, prompt, pause; stat-change feedback (pop/flash plus icon, not color only) | Med |
| 5.5 | Pause + Settings | Music/SFX volume, look sensitivity, graphics tier, invert Y; stored by SettingsService | Med |
| 5.6 | Loading screen | Progress + tip; blocks input | Low |
| 5.7 | Navigation | Screen stack in UIRoot; Android back = close the top screen or pause; no duplicate screens; button debounce | Med |

- **Acceptance:** verified at 16:9, 19.5:9, 20:9 and 4:3 (tablet) with notch simulation in the Device Simulator; no UI under cutouts; back button behaves predictably in every state; minimum touch target 48 dp.

---

## P6: Art, animation and audio
**Objective:** replace all primitives with licensed art; add animation and sound.

| # | Task | Details | Cx |
|---|---|---|---|
| 6.1 | Asset selection | Pick one consistent low-poly style pack (characters + city/interior); record licenses in `Art/LICENSES.md` | Low |
| 6.2 | Import standards | Texture max 1024 (props 512), ASTC; mesh read/write off; humanoid rig; materials converted to URP | Med |
| 6.3 | Locations | Build Office, Street, Apartment from modular pieces; simple colliders (boxes/mesh colliders only where needed) | High |
| 6.4 | Animation | Shared humanoid controller (locomotion blend tree, talk), override controllers per character; NPC culling mode | Med |
| 6.5 | Lighting | Baked lightmaps + light probes; one real-time directional shadow | Med |
| 6.6 | `AudioService` + Mixer | Music/ambience crossfade per location, footsteps by speed, UI/interaction SFX; exposed volumes; Vorbis/ADPCM, streaming for music | Med |
| 6.7 | Feedback polish | Interaction highlight, stat-change SFX, subtle camera transitions | Low |

- **Risks:** mismatched art styles, heavy packs bloating build size, license conflicts.
- **Acceptance:** no primitive placeholders in gameplay scenes; footsteps and audio settings work; all licenses documented.

---

## P7: Mobile optimization
**Objective:** stable performance and memory on low and mid-range Android devices.

| # | Task | Details | Cx |
|---|---|---|---|
| 7.1 | Reference devices | Define one low-end and one mid-range Android test device (and an iPhone later) | Low |
| 7.2 | URP tiers | `URP_Mobile_Low` / `High` per TD-11; quality level mapping | Med |
| 7.3 | Profiling pass | Profiler + Frame Debugger + Memory Profiler on device; fix the top 3 issues each pass | Med |
| 7.4 | Budgets | ≤ ~100 SetPass calls, ≤ 150k visible triangles, no GC allocations in steady gameplay | Med |
| 7.5 | Frame rate and lifecycle | `targetFrameRate` per tier; lower it on pause; save and pause audio on background | Low |
| 7.6 | Optional, if measured | Occlusion culling, LODs, Adaptive Performance scalers, static batching | Med |

- **Acceptance:** 10-minute play session with stable frame time (60 FPS mid-range / 30 FPS low-end), no thermal-throttling spiral, memory within budget, no GC spikes during gameplay.

---

## P8: Testing and release
**Objective:** a signed Android App Bundle ready for Google Play; iOS validated next.

| # | Task | Details | Cx |
|---|---|---|---|
| 8.1 | Automated tests | EditMode: StoryService, conditions/effects, SaveService migration, state transitions. PlayMode: boot → menu → location → interact smoke test | Med |
| 8.2 | Device QA | Test matrix (screen sizes, Android versions, low RAM); interruption tests (call, background, rotation lock) | Med |
| 8.3 | Release config | IL2CPP ARM64, AAB, stripping Medium + `link.xml`, release keystore outside the repo, version/bundle code, app icons, splash | Low |
| 8.4 | Store prep | Play Console internal track, store listing, screenshots, privacy policy, Data Safety form, content rating | Med |
| 8.5 | iOS follow-up | Bundle ID, Xcode build on a Mac, TestFlight; safe-area and memory check on iPhone | Med |

- **Risks:** Play policy changes (target API); missing Mac/Apple account for iOS.
- **Acceptance:** the signed AAB passes the Play pre-launch report with no crashes; internal testers complete a full playthrough.

---

## Cross-cutting risks
| Risk | Impact | Mitigation |
|---|---|---|
| No version control (current state) | Work loss | P0 task 0.1 first |
| Narrative content is the long pole | Release delay | Start writing during P2/P3; small node format |
| Touch controls feel | Core experience | Device testing from P2 onward |
| Art pack consistency and licensing | Rework, legal | Choose one style family; LICENSES.md |
| Scope creep (more locations/days) | Delay | Lock P4 content scope before P6 |
| iOS hardware/account availability | iOS delay | iOS is a separate follow-up after Android release |
