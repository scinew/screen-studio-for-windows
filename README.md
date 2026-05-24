# Glimmer

A Windows 11 screen recorder that auto-polishes captures into demo-grade videos —
smart zoom, smoothed cursor, click animations, keystroke overlays, backgrounds,
shadows, rounded corners, GPU-accelerated export.

> **Working name.** "Glimmer" is a placeholder until a trademark search is run. The
> codebase is namespaced consistently so renaming is a single find-and-replace.

## Status

Early scaffold. This repository contains:

- A complete architectural design (`DESIGN.md`, `ARCHITECTURE.md`, `BACKLOG.md`).
- A multi-project .NET 8 solution targeting Windows App SDK 1.5 (WinUI 3).
- Production-ready implementations of the algorithm-heavy parts that are
  platform-independent and unit tested:
  - `Glimmer.Core` — abstractions, data models, math (One Euro Filter, easing).
  - `Glimmer.SceneAnalysis` — attention detection, zoom keyframe synthesis,
    cursor smoothing.
  - `Glimmer.Project` — project model, JSON persistence, autosave, undo/redo.
- Structured skeletons for the Windows-only modules that integrate with
  Graphics Capture API, WASAPI, Direct3D 11, and Media Foundation
  (`Glimmer.Capture`, `Glimmer.Audio`, `Glimmer.Composition`, `Glimmer.Export`).
- A WinUI 3 app shell (`Glimmer.App`) with start/record/edit views.

See `DESIGN.md` for the full plan and the explicit list of what is real code,
what is structured scaffolding, and what is deferred to later milestones.

## Build (Windows 11)

Prerequisites:

- Windows 11 (22H2 or later) x64 or ARM64.
- Visual Studio 2022 17.10+ with the **".NET Desktop Development"** and
  **"Windows application development"** workloads.
- .NET 8 SDK.
- Windows App SDK 1.5 runtime + MSIX packaging tools.

```powershell
# Restore + build the whole solution
dotnet restore
dotnet build Glimmer.sln -c Debug

# Run the app (unpackaged)
dotnet run --project src/Glimmer.App/Glimmer.App.csproj

# Run cross-platform unit tests (these work on Linux/macOS too)
dotnet test tests/Glimmer.Core.Tests/Glimmer.Core.Tests.csproj
dotnet test tests/Glimmer.SceneAnalysis.Tests/Glimmer.SceneAnalysis.Tests.csproj
```

Hardware-accelerated encoding (NVENC / AMF / Quick Sync) is selected at runtime
based on available adapters; software H.264 (libx264 via FFmpeg) is the fallback.

## Layout

```
Glimmer.sln
src/
  Glimmer.Core/            # platform-agnostic abstractions, models, math
  Glimmer.SceneAnalysis/   # cursor smoothing, attention detection, smart zoom
  Glimmer.Project/         # project model, persistence, autosave, undo/redo
  Glimmer.Capture/         # Windows Graphics Capture, cursor + key hooks
  Glimmer.Audio/           # WASAPI loopback + microphone
  Glimmer.Composition/     # D3D11/D2D virtual camera + overlays
  Glimmer.Export/          # Media Foundation / FFmpeg encoder pipeline
  Glimmer.App/             # WinUI 3 application shell
tests/
  Glimmer.Core.Tests/
  Glimmer.SceneAnalysis.Tests/
```

## License

Source not under any OSS license yet. Decide before any public release.
