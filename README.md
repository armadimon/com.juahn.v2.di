# Juahn V2 - DI

Dependency-injection core for JuahnFrameworkV2. Provides a lightweight service locator / IoC container and a MonoBehaviour composition-root bootstrapper that wires services into the container at startup.

Namespace: `Juahn.V2.Services`
Unity: `6000.0`

## Install

Add via Unity Package Manager using the git URL:

```
https://github.com/armadimon/com.juahn.v2.di.git
```

Or add to `Packages/manifest.json`:

```json
"com.juahn.v2.di": "https://github.com/armadimon/com.juahn.v2.di.git"
```

## Services

| Service | Description | Docs |
| --- | --- | --- |
| Service Locator / Container | Read/write IoC container: bind interfaces (and concrete types via `BindSelf`), lazy factory bindings, resolve / try-resolve, static global access point. | [Documentation~/ServiceLocator.md](Documentation~/ServiceLocator.md) |
| Service Bootstrapper | Composition root `MonoBehaviour` that runs `IServiceInstaller`s to populate the container during startup. | [Documentation~/ServiceBootstrapper.md](Documentation~/ServiceBootstrapper.md) |

## Dependencies

Standalone. This package has no dependencies (`"dependencies": {}` in `package.json`).

## How it composes in JuahnFrameworkV2

DI is the wiring backbone of the framework. The other packages (`com.juahn.v2.messaging`, `com.juahn.v2.timing`) are also standalone and independent, but they are typically composed *through* DI:

- Write an `IServiceInstaller` that constructs services such as `MessageBroker<T>`, `TickService`, `TimeService`, or `CoroutineService`.
- Bind them into the registry (`Bind` for interfaces, `BindSelf` for concrete types).
- Register the installer on a `ServiceBootstrapper` in the boot scene.
- Anywhere in the game, resolve them via `ServiceLocator.Resolve<T>()` or an injected `IServiceLocator`.

None of the three packages reference each other, so each can be adopted on its own; DI simply provides a convenient single place to construct and expose them.

## Package boundary validation

Run `python3 Tools~/validate_package.py`. `package-policy.json` records allowed runtime assemblies, pure-core boundaries, declared dependencies and consumer-installed SDK dependencies. CI rejects unexpected references or missing Unity metadata. The existing runtime API is unchanged.
