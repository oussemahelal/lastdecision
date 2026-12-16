# Unity C# Development Standards

## 1. General Principles
- Write clean, readable, maintainable, production-ready C# code.
- Follow SOLID principles when appropriate.
- Follow Microsoft's C# naming conventions.
- Prefer simple solutions over unnecessary abstractions.
- Keep classes focused on a single responsibility.
- Avoid duplicate code and unnecessary complexity.
- Never leave TODOs, placeholders, or incomplete implementations.
- Never introduce deprecated Unity APIs when supported alternatives exist.

## 2. Unity Best Practices
- Use Unity lifecycle methods correctly.
- Use Awake() for initialization and caching references.
- Use OnEnable() and OnDisable() for event subscriptions.
- Use Start() for initialization requiring other objects to be initialized.
- Use FixedUpdate() for physics-related operations.
- Use Update() for frame-dependent logic.
- Use LateUpdate() for camera follow and post-update operations.
- Cache component references instead of repeatedly calling GetComponent().
- Prefer [SerializeField] private fields over public fields.
- Use TryGetComponent() when checking optional components.
- Avoid unnecessary FindObjectOfType(), GameObject.Find(), and similar runtime searches.

## 3. C# Standards
- Use modern C# features supported by the project's Unity version.
- Use meaningful names for variables, methods, and classes.
- Use properties for controlled access to data.
- Use readonly fields where appropriate.
- Use enums instead of magic numbers.
- Use appropriate access modifiers.
- Avoid unnecessary static mutable state.
- Handle null references safely.
- Avoid excessive LINQ usage in performance-critical code.

## 4. Architecture
- Separate gameplay, UI, data, and infrastructure responsibilities.
- Prefer composition over inheritance.
- Use interfaces when they provide meaningful decoupling.
- Use events for communication between independent systems.
- Avoid tightly coupled MonoBehaviour scripts.
- Avoid unnecessary singleton patterns.
- Use ScriptableObjects for reusable configuration and game data when appropriate.
- Keep managers focused on specific responsibilities.

## 5. Error Handling
- Never silently swallow exceptions.
- Provide meaningful error messages.
- Use Debug.LogWarning() for recoverable problems.
- Use Debug.LogError() for serious failures.
- Validate required Inspector references.
- Handle missing references gracefully when appropriate.
- Avoid excessive logging in production builds.

## 6. Code Organization
- Organize scripts by feature and responsibility.
- Use namespaces to prevent naming conflicts.
- Keep Editor scripts separate from runtime scripts.
- Keep reusable utilities in dedicated folders.
- Use consistent folder and file naming conventions.
- One primary MonoBehaviour class per script file.

## 7. Compatibility
- Inspect the Unity version before using APIs.
- Check installed packages before depending on them.
- Never invent Unity APIs or package functionality.
- Never assume a package is installed.
- Preserve compatibility with the existing project.
- Do not modify project settings unnecessarily.