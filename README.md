# Lumencast

A Windows 11 screen recorder that turns raw captures into polished, motion-graphic-grade videos: smart zoom, smoothed cursor, click effects, keyboard overlays, backgrounds, padding, shadows, and one-click export to MP4.

Lumencast is an original product. It is inspired by the category that Screen Studio defined on macOS, but it does not reuse Screen Studio's code, brand, assets, or pixel layout.

## Status

Early development. Repository contains:

- Full architectural design documents (`docs/`).
- A modular .NET 8 / WinUI 3 solution layout under `src/`.
- Production-shaped implementations of the platform-agnostic core: smart-zoom keyframe generation, One-Euro cursor smoothing, easing, project/timeline model, undo/redo, autosave.
- Concrete skeletons (interfaces + structured TODOs) for Windows-specific modules: Windows.Graphics.Capture, WASAPI audio, Direct3D/Direct2D composition, Media Foundation encoding.
- xUnit test projects covering the algorithmic core.

## Documents

- [`docs/DESIGN.md`](docs/DESIGN.md) — executive summary, scope, stack rationale, acceptance criteria.
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — module breakdown, data flow, key interfaces, pipeline.
- [`docs/ROADMAP.md`](docs/ROADMAP.md) — MVP / Beta / v1 milestones.
- [`docs/BACKLOG.md`](docs/BACKLOG.md) — prioritised backlog.
- [`docs/RISKS.md`](docs/RISKS.md) — risks and mitigations.

## Build (Windows 11)

Requires:

- Windows 11 (22H2 or newer)
- Visual Studio 2022 17.10+ with the Windows App SDK 1.5 workload
- .NET 8 SDK

```powershell
cd src
dotnet restore
dotnet build Lumencast.sln -c Debug
```

Run unit tests (cross-platform, no Windows APIs needed):

```bash
dotnet test src/tests/Lumencast.Core.Tests/Lumencast.Core.Tests.csproj
dotnet test src/tests/Lumencast.SceneAnalysis.Tests/Lumencast.SceneAnalysis.Tests.csproj
```

Launch the app:

```powershell
dotnet run --project src/Lumencast.App/Lumencast.App.csproj
```

## License

TBD. Until a license is declared, all rights are reserved by the authors.
