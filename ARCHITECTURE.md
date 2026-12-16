# Architecture: LastDecision 3D

_The target architecture. It is reached step by step through the phases in DEVELOPMENT_ROADMAP.md. The current prototype architecture is described in PROJECT_CONTEXT.md §6._

## 1. Principles
- **Simplest structure that fits a narrative exploration game.** No DI framework, no generic AI framework, no Addressables until they are justified.
- **One persistent root and many disposable scenes.** Services live in a `Boot` scene that survives scene loads; location scenes only hold world content.
- **Data in ScriptableObjects, runtime state in plain C#.** SO assets are never written to at runtime.
- **Gameplay never references UI.** UI observes gameplay through events.
- **Game state gates input.** Only the action map for the active state is enabled.

## 2. Scene layout
```
Boot.unity            (build index 0, loaded once)
  GameRoot  [DontDestroyOnLoad]
    GameStateMachine
    SceneLoader
    SaveService
    StoryService
    AudioService      (+ AudioMixer)
    InputService      (owns the InputActionAsset instance)
    UIRoot            (persistent canvas: Loading, Pause, Settings, Dialogue, Confirm)
    EventSystem       (InputSystemUIInputModule)

MainMenu.unity        Menu camera/backdrop, MainMenuScreen
Office.unity  ┐
Street.unity  ├─ Location scenes (loaded in Single mode)
Apartment.unity┘    LocationContext (spawn points, location id)
                    Player prefab
                    CameraRig prefab (Cinemachine)
                    HUD prefab (stick, look zone, interact/pause buttons, stats, prompt)
                    Interactables / NPCs
                    Baked lighting, light probes
```
Location scenes are loaded in Single mode (not additive). Persistent systems live in Boot, so additive loading isn't needed, and Single mode keeps memory predictable on mobile.

## 3. System responsibilities

### Core
| System | Responsibility | Does NOT |
|---|---|---|
| `GameRoot` | Creates and holds the services; the single explicit access point for scene objects that cannot use event channels | Hold game logic |
| `GameStateMachine` | Holds the current `GameState`; validates transitions; raises `StateChanged` | Touch UI or input directly |
| `SceneLoader` | Async scene loads, loading-screen progress, places the player at the `LocationContext` spawn point | Decide *which* scene to load |
| `SaveService` | Versioned JSON, atomic write, validation and migration, autosave on day end and `OnApplicationPause(true)` | Know about gameplay rules |
| `SettingsService` | Volumes, look sensitivity, graphics tier; small separate file | Store story state |
| `AudioService` | Music/ambience crossfade, one-shot SFX through a small source pool, mixer volumes | Play spatial sounds owned by world objects |

### Player (one prefab)
| Component | Responsibility |
|---|---|
| `PlayerInputController` | Reads the `Gameplay` action map (move, look, sprint, interact, pause) and exposes values and events |
| `PlayerMovementController` | CharacterController movement relative to the camera, walk/run, gravity, ground check, slope/step handling |
| `PlayerAnimationController` | Drives the Animator (`Speed`, `IsGrounded`, `Talk`) from movement state; no gameplay logic |
| `PlayerInteractionController` | Scans for `IInteractable` about 10× per second (non-alloc overlap on the `Interactable` layer), selects the nearest valid target, raises target-changed events, executes the interaction |

### Interaction and world
| Component | Responsibility |
|---|---|
| `IInteractable` | `bool CanInteract(PlayerContext)`, `void Interact(PlayerContext)`, `string Prompt`, `Transform PromptAnchor` |
| `InspectableObject` | Shows a description or close-up; can set a story flag |
| `DecisionTrigger` | Starts a `DecisionEventSO` (replaces `WorldInteractable`) |
| `LocationDoor` | Asks SceneLoader to move to another location |
| `NpcController` | Idle/talk animation, turns to face the player, starts the dialogue from `NpcProfileSO` |
| `WorldStateBinder` | Enables or disables an object or NPC by day, flag or condition; listens to `StoryService.StoryChanged` (replaces `WorldEventController` / `WorldDirector`) |

### Narrative
| System | Responsibility |
|---|---|
| `StoryService` | Owns `StoryState` (stats, flags, day, location, completed events); applies `Effect`s; evaluates `Condition`s; advances the day; resolves endings |
| `DialogueRunner` | Plays a `DialogueSO` node by node, filters choices by condition, applies effects through StoryService |
| `DecisionEventSO` | Migrated form of today's `DecisionEvent` (title, situation, location, options with effects and next event) |
| `DialogueSO` | Ordered nodes: speaker, line, optional choices (text, conditions, effects, next node) |
| `NpcProfileSO` | Name, portrait, dialogue per day or condition |
| `EndingSO` | Conditions + ending text/scene |

### UI
| Screen | Driven by |
|---|---|
| `HudView` (in location) | `StoryService.StoryChanged`, interaction target events |
| `InteractionPromptView` | `PlayerInteractionController.TargetChanged` |
| `DialogueView` / `DecisionView` | `DialogueRunner` events; sends the selected choice back |
| `PauseView`, `SettingsView`, `LoadingView`, `ConfirmView` | GameStateMachine, SettingsService, SceneLoader |
| `MainMenuView` | SaveService (continue available?), GameStateMachine |
| `SafeAreaFitter` | `Screen.safeArea`, applied to the HUD and screen roots |

All canvases use **Scale With Screen Size**, reference 1920×1080, match 0.5.

## 4. Dependencies (arrows = "knows about")
```
            ┌──────────── UI (views) ─────────────┐
            │  observe events, call public APIs   │
            ▼                                     ▼
 GameStateMachine ◄── SceneLoader         DialogueRunner ──► StoryService ──► SaveService
        ▲                 ▲                     ▲                 ▲
        │                 │                     │                 │
 PlayerInputController   LocationDoor     NpcController /     WorldStateBinder
        ▲                                 DecisionTrigger         (observes)
        │                                       ▲
 PlayerMovement / Animation            PlayerInteractionController
```
Rules:
- Services never reference views or scene objects.
- Scene objects reach services through `GameRoot` (cached in `Awake`) or through SO event channels. They never call `FindObjectOfType`.
- No cycles. Data assets depend on nothing.

## 5. Communication
**C# events on services** for core state:
| Event | Raised by | Typical listeners |
|---|---|---|
| `GameStateMachine.StateChanged(old, new)` | state machine | InputService (switch action maps), UI, Time scale |
| `StoryService.StoryChanged` | effects applied, day advanced | HUD, WorldStateBinder |
| `StoryService.DayEnded(day)` / `EndingReached(EndingSO)` | StoryService | SaveService, UI |
| `DialogueRunner.NodeShown / ChoicesShown / Finished` | DialogueRunner | DialogueView, NpcController |
| `PlayerInteractionController.TargetChanged(IInteractable)` | player | InteractionPromptView |
| `SceneLoader.LoadStarted / Progress / LoadCompleted` | SceneLoader | LoadingView, GameStateMachine |

**ScriptableObject event channels**: only where a scene object and a persistent object must talk without a reference:
- `VoidEventChannelSO`: `InteractPressed` (touch button), `PausePressed`
- `StringEventChannelSO`: `PlaySfx` (by cue id), `RequestLocation`

Subscribe in `OnEnable` and unsubscribe in `OnDisable`, always.

## 6. Game states
```
Boot ──► MainMenu ──► Loading ──► Playing ◄──► Interacting (inspect / dialogue / decision)
             ▲            ▲          │  ▲
             │            │          ▼  │
             │            └──── DayEnd   Paused
             └──────────────────── Ending
```
| State | Gameplay map | UI map | Time.timeScale | Notes |
|---|---|---|---|---|
| MainMenu | off | on | 1 | |
| Loading | off | off | 1 | Input is blocked |
| Playing | **on** | on (HUD) | 1 | |
| Interacting | off | on | 1 | Camera may blend to a dialogue shot |
| Paused | off | on | 0 | Entered on pause button, Android back, or app backgrounding |
| DayEnd | off | on | 1 | Autosave, summary, next day |
| Ending | off | on | 1 | Return to the main menu |

## 7. Data and persistence
```
SaveData v2
  int    version
  StoryState
    int day, money, reputation, influence, stress, energy
    string locationId
    string currentEventId
    List<string> flags
    List<string> completedEvents
  string savedAtUtc
```
- File: `persistentDataPath/lastdecision_save.json`. It is written to `*.tmp` first and then replaces the real file.
- On load: parse → check `version` → migrate (v1 is today's `SaveData {player, currentEventId}`) → clamp and validate → use it. On failure: log an error, keep a `.bak` copy and offer a new game. Never fail silently.
- Settings live in `settings.json` (or PlayerPrefs) and are independent of the story save.

## 8. Folder and assembly layout
```
Assets/LastDecision/
  Scripts/
    Core/ Player/ Interaction/ Narrative/ UI/ Audio/ Input/ Data/
    LastDecision.Runtime.asmdef
  Editor/                     (SceneBootstrap tools, custom inspectors)
    LastDecision.Editor.asmdef
  Tests/EditMode/  Tests/PlayMode/
  Data/        (SO assets: Decisions/, Dialogue/, Npcs/, Config/, Channels/)
  Prefabs/  Scenes/  Settings/  Input/
  Art/ (Characters/ Environment/ Props/ Materials/ LICENSES.md)
  Audio/ (Music/ Ambience/ SFX/ Mixer)
  Animations/
```
Namespaces follow the folders: `LastDecision.Core`, `LastDecision.Player`, `LastDecision.Interaction`, `LastDecision.Narrative`, `LastDecision.UI`, `LastDecision.Audio`, `LastDecision.Input`, `LastDecision.Data`.

## 9. Migration from the prototype
| Prototype | Replaced by |
|---|---|
| `GameManager` | `StoryService` + `GameStateMachine` |
| `GameDatabase` | `DecisionEventSO` / `DialogueSO` assets |
| `SaveSystem` | `SaveService` (reads the v1 file) |
| `ThirdPersonController` | `PlayerInputController` + `PlayerMovementController` (done in P2) |
| `OrbitCamera` | Cinemachine rig + `CameraLookController` (done in P2) |
| `InteractionSystem` / `WorldInteractable` | `PlayerInteractionController` / `DecisionTrigger` (+ other `IInteractable`s) |
| `WorldEventController` / `WorldDirector` | `WorldStateBinder` |
| `DecisionUI` | `DecisionView` + `HudView` |
| `SceneBootstrap` / `AutoSceneCreator` | Editor-only menu tools (no auto-open) |

The order of these replacements is in DEVELOPMENT_ROADMAP.md. The existing behaviour must keep working after every step.
