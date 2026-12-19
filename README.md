# Barrier for Windows

Barrier for Windows is the Windows desktop companion to the Barrier productivity-blocking product.

The project is being developed as a separate Windows application. It will reuse and adapt proven product concepts from the Android Barrier project (sessions, strict-mode policy, application rules and website-domain matching), while using Windows-native architecture and security boundaries.

## Development status

**Phase 1 foundation — in progress.** This repository is new. The initial implementation focuses on a transparent desktop shell, persistent session model, application discovery and website allowlist validation.

A normal desktop application overlay is not a security boundary. Strong Windows-wide enforcement (including preventing alternative browsers, account sign-out or uninstall) requires supported Windows management/application-control policies and, in some cases, administrator or Enterprise/Pro capabilities. Barrier will not claim those protections until implemented and tested on the relevant Windows editions.

## Planned stack

- .NET 8 / WPF desktop application
- C# domain and application services
- JSON-backed local persistence for the first development phase
- Windows Start Menu shortcut discovery
- Microsoft Edge WebView2 for a controlled allowlist browser (later phase)
- Windows service / supported application-control policy integration (later phase)

## Repository layout

- `src/Barrier.Windows` — desktop application
- `src/Barrier.Windows.Core` — session and allowlist domain logic
- `tests/Barrier.Windows.Core.Tests` — unit tests
- `docs` — architecture, security boundaries and implementation roadmap

## Build

Requires Windows 10/11 and the .NET 8 SDK with the Windows Desktop workload.

```powershell
dotnet restore Barrier.Windows.sln
dotnet build Barrier.Windows.sln --configuration Release
dotnet test Barrier.Windows.sln --configuration Release
```

## Security principles

1. Strict-session configuration is immutable while a session is active.
2. Session state is persisted before the UI reports that a session has started.
3. The desktop UI is not treated as the sole enforcement mechanism.
4. No hidden persistence, credential interception, security-product tampering or bypass of UAC.
5. Recovery and emergency access must remain possible.
6. Every OS-wide restriction must be explicit, documented and edition-aware.

See [the Windows architecture plan](docs/ARCHITECTURE.md) and [the implementation roadmap](docs/ROADMAP.md).
