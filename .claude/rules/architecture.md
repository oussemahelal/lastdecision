# Unity Architecture Standards

## 1. Architectural Principles
- Follow separation of concerns.
- Prefer composition over inheritance.
- Keep systems modular and loosely coupled.
- Follow SOLID principles where appropriate.
- Avoid overengineering.
- Keep dependencies explicit.
- Design systems to be testable and maintainable.

## 2. Project Structure
Organize code by feature or system rather than placing everything in generic folders.

Suggested structure:

Assets/
  _Project/
    Scripts/
      Core/
      Gameplay/
      UI/
      Audio/
      Input/
      Data/
      Services/
      Utilities/
    Prefabs/
    ScriptableObjects/
    Scenes/
    Art/
    Audio/
    Animations/
    Materials/

Adapt this structure to the existing project instead of restructuring everything unnecessarily.

## 3. MonoBehaviour Responsibilities
- Keep MonoBehaviour scripts focused.
- Avoid putting unrelated systems into one component.
- Avoid using MonoBehaviour as a general-purpose service container.
- Separate gameplay logic from presentation logic.
- Avoid excessive dependencies between components.

## 4. Communication Between Systems
- Use C# events or UnityEvent when appropriate.
- Use interfaces to decouple systems.
- Properly unsubscribe from events.
- Avoid direct references between unrelated systems.
- Avoid circular dependencies.
- Prefer explicit dependencies over hidden global access.

## 5. ScriptableObjects
- Use ScriptableObjects for reusable game configuration.
- Keep shared game data separate from runtime state.
- Avoid modifying shared ScriptableObject assets as temporary runtime storage.
- Use ScriptableObjects for configurable weapons, enemies, levels, and gameplay parameters when appropriate.

## 6. Dependency Management
- Avoid unnecessary singletons.
- Avoid global mutable state.
- Use dependency injection only when it provides real value.
- Avoid introducing external DI frameworks without justification.
- Keep service dependencies explicit.

## 7. Data Management
- Separate persistent data from gameplay state.
- Use serialization carefully.
- Validate saved data before loading.
- Handle missing or outdated save data.
- Design save systems to support future schema changes.
- Avoid storing sensitive information in PlayerPrefs.

## 8. Scene Management
- Keep scenes focused on specific responsibilities.
- Avoid unnecessary dependencies between scenes.
- Use additive scene loading only when justified.
- Handle scene transitions safely.
- Ensure persistent objects have a clear lifecycle.

## 9. Extensibility
- Design systems so new gameplay features can be added without rewriting existing functionality.
- Avoid unnecessary inheritance hierarchies.
- Prefer small reusable components.
- Avoid introducing abstractions for hypothetical future requirements.

## 10. Architecture Changes
Before changing architecture:
1. Inspect existing implementations.
2. Understand existing dependencies.
3. Identify actual architectural problems.
4. Propose the smallest effective improvement.
5. Preserve existing behavior.
6. Explain significant architectural changes.