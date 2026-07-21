# Service Bootstrapper

## Purpose

The composition root of the framework. `ServiceBootstrapper` is a `MonoBehaviour` that, on `Awake`, runs a set of `IServiceInstaller`s to populate a service registry (the global `ServiceLocator` by default). This is the single place where concrete services are constructed and bound, keeping construction logic out of the rest of the game.

The bootstrapper marks itself `DontDestroyOnLoad`, so the bindings it installs survive scene loads.

## When to use

- Once per game, in the boot scene: place a `ServiceBootstrapper` (or a subclass) on a game object.
- Group related bindings into `IServiceInstaller` implementations (e.g. `GameplayInstaller`, `TimingInstaller`) and register them so startup wiring is explicit and ordered.

## Public API

### `IServiceInstaller`

| Member | Description |
| --- | --- |
| `void InstallBindings(IServiceRegistry registry)` | Bind this installer's services into `registry`. Called once by the bootstrapper. |

### `ServiceBootstrapper : MonoBehaviour`

`[DisallowMultipleComponent]`

| Member | Description |
| --- | --- |
| `IServiceRegistry Registry { get; }` | The registry installed into. Defaults to `ServiceLocator.Instance`. |
| `ServiceBootstrapper AddInstaller(IServiceInstaller installer)` | Registers an installer to run at install time. Chainable. Must be called **before** bindings are installed (before `Awake` completes). |
| `protected virtual void Awake()` | Calls `DontDestroyOnLoad(gameObject)` then installs bindings. |
| `protected virtual IEnumerable<IServiceInstaller> CollectInstallers()` | Override in a subclass to supply installers. Runs **before** installers added via `AddInstaller`. Default yields none. |

## Installation order

On the first install (`Awake`), the bootstrapper:

1. Runs every installer returned by `CollectInstallers()` (in enumeration order).
2. Then runs every installer added via `AddInstaller` (in the order added).
3. Marks itself installed so it never installs twice.

Each installer's `InstallBindings` is invoked with `Registry`. If an installer throws, the bootstrapper logs `[ServiceBootstrapper] Installer <Name> failed ...` and rethrows.

## Usage

```csharp
using System.Collections.Generic;
using Juahn.V2.Services;
using UnityEngine;

// 1. Group bindings into installers.
public sealed class GameplayInstaller : IServiceInstaller
{
    public void InstallBindings(IServiceRegistry registry)
    {
        registry.Bind<IScoreService>(new ScoreService());
    }
}

// 2a. Subclass approach: supply installers via CollectInstallers.
public sealed class GameBootstrapper : ServiceBootstrapper
{
    protected override IEnumerable<IServiceInstaller> CollectInstallers()
    {
        yield return new GameplayInstaller();
    }
}

// 2b. Code approach: add installers before Awake runs (e.g. right after AddComponent).
var go = new GameObject("Bootstrapper");
var bootstrapper = go.AddComponent<ServiceBootstrapper>();
bootstrapper.AddInstaller(new GameplayInstaller()); // must precede the component's Awake
```

## Gotchas

- **Inspector-assigned installers are not supported.** `IServiceInstaller` is a plain interface, not a `UnityEngine.Object`, so it cannot be dragged into the inspector. Register via `AddInstaller` (from code, before `Awake`) or override `CollectInstallers` in a subclass.
- **Timing matters for `AddInstaller`.** Because `Awake` installs immediately, `AddInstaller` only takes effect if called before that `Awake` runs. Calling it after install throws `InvalidOperationException` ("Cannot add installers after bindings have already been installed."). Adding via `AddComponent` in code and calling `AddInstaller` before Unity dispatches `Awake` works; a subclass overriding `CollectInstallers` is the reliable path.
- **Install is one-shot.** Once installed, re-entry into `Install()` is a no-op; a single bootstrapper instance will not re-run installers.
- **Duplicate bindings throw.** Two installers binding the same interface will throw `ArgumentException` from the container (already bound). Order and de-duplicate your installers.
- **Installer exceptions are fatal.** A throwing installer is logged and rethrown, aborting startup — do not swallow critical binding failures.
- **`DontDestroyOnLoad` keeps bindings alive across scenes** and, with the static `ServiceLocator`, across play-mode sessions in the editor when domain reload is disabled. Clean the container if you need a fresh slate.
