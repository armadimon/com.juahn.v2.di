# Service Locator / Container

## Purpose

An Inversion-of-Control container. It stores bindings from a type key to a single shared instance and hands those instances back on demand, so consumers depend on abstractions instead of constructing concrete types themselves.

The container is split into two interfaces:

- `IServiceLocator` — the read-only view (resolve only).
- `IServiceRegistry : IServiceLocator` — the write side (bind + clean + resolve).

`ServiceContainer` is the concrete implementation of `IServiceRegistry`. `ServiceLocator` is a static, process-wide access point wrapping a single `ServiceContainer`.

## When to use

- When a service should live for the whole game scope and be reachable from many unrelated call sites.
- To decouple callers from concrete implementations: bind an interface, resolve the interface.
- Prefer injecting `IServiceLocator` (or the concrete service) where you can; reach for the static `ServiceLocator` only when constructor/field injection is impractical.

## Public API

### `IServiceLocator`

| Member | Description |
| --- | --- |
| `T Resolve<T>()` where `T : class` | Returns the bound instance. Throws `InvalidOperationException` if `T` is not bound. |
| `bool TryResolve<T>(out T? instance)` where `T : class` | Returns `true` and the instance if bound, otherwise `false` with `null`. |

### `IServiceRegistry` (adds to the above)

| Member | Description |
| --- | --- |
| `IServiceRegistry Bind<T>(T instance)` | Binds interface `T` to `instance`. `T` **must** be an interface. Chainable. |
| `IServiceRegistry BindSelf<T>(T instance)` | Binds a **concrete** type `T` under its own type key (skips the interface requirement). Chainable. |
| `IServiceRegistry Bind<T1, T2>(object instance)` | Binds one instance under two interface keys. |
| `IServiceRegistry Bind<T1, T2, T3>(object instance)` | Binds one instance under three interface keys. |
| `IServiceRegistry BindFactory<T>(Func<T> factory)` | Lazily binds interface `T`; `factory` runs once on first resolve, then the result is cached. `T` must be an interface. |
| `bool Clean<T>()` | Removes the binding (instance or factory) for `T`. Returns whether anything was removed. |
| `void Clean()` | Removes all bindings and factories. |

### `ServiceContainer`

`sealed class ServiceContainer : IServiceRegistry` — implements every member above. Construct one directly if you want a scoped, non-global container.

### `ServiceLocator` (static)

| Member | Description |
| --- | --- |
| `static IServiceRegistry Instance` | The global registry (a single internal `ServiceContainer`). |
| `static T Resolve<T>()` | Forwards to the global container. |
| `static bool TryResolve<T>(out T? instance)` | Forwards to the global container. |
| `static IServiceRegistry Bind<T>(T instance)` | Forwards to the global container. |
| `static IServiceRegistry BindSelf<T>(T instance)` | Forwards to the global container. |
| `static bool Clean<T>()` | Removes the global binding for `T`. |
| `static bool CleanDispose<T>()` where `T : class, IDisposable` | Resolves `T`, calls `Dispose()` on it, then removes the binding. |
| `static void Clean()` | Clears the global container. |

## Usage

```csharp
using Juahn.V2.Services;

public interface IScoreService { int Score { get; } }
public sealed class ScoreService : IScoreService { public int Score => 42; }

// Concrete-only helper with no interface.
public sealed class SaveGate { public bool CanSave => true; }

// Bind (typically inside an IServiceInstaller).
ServiceLocator.Instance
    .Bind<IScoreService>(new ScoreService())   // interface binding
    .BindSelf(new SaveGate())                  // concrete binding
    .BindFactory<IScoreService>(() => new ScoreService()); // NOTE: would throw here - already bound

// Resolve from anywhere.
var score = ServiceLocator.Resolve<IScoreService>();
var gate = ServiceLocator.Resolve<SaveGate>();

// Optional resolve.
if (ServiceLocator.TryResolve<IScoreService>(out var maybe) && maybe != null)
{
    // use maybe
}
```

## Gotchas

- **Interfaces only for `Bind` / `BindFactory` / multi-`Bind`.** Passing a concrete type throws `ArgumentException` ("... is not an interface. Use BindSelf ..."). Use `BindSelf<T>` to register a concrete class under its own type.
- **No overwrites.** Binding a type that is already bound (as an instance *or* a factory) throws `ArgumentException` ("The type ... is already bound."). Call `Clean<T>()` first to rebind.
- **`Resolve<T>` throws when unbound**; `TryResolve<T>` does not. Bind before resolving, and confirm the `ServiceBootstrapper` ran.
- **Null instances/factories throw** `ArgumentNullException`. A `BindFactory` whose factory returns `null` throws `InvalidOperationException` on first resolve.
- **Factories are single-shot caching, not transient.** The factory runs once; the created instance is cached and the factory entry is removed. You do not get a new instance per resolve.
- **`Bind<T1,T2>` / `Bind<T1,T2,T3>` validate assignability** — the instance must implement every listed interface. All keys must be distinct and available. A rejected multi-bind leaves prior registrations and factories intact.
- **The static `ServiceLocator` is process-global and never auto-cleared.** In the Unity editor it can carry state across play-mode sessions if domain reload is disabled; `Clean()` / `CleanDispose<T>()` to reset. `CleanDispose<T>` requires `T : IDisposable`.
