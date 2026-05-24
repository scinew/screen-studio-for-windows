# Glimmer — Design Dossier

This document covers deliverables 1–10 from the brief. It is the load-bearing
design artifact for the repository; `ARCHITECTURE.md` drills into module
internals and `BACKLOG.md` enumerates work items per milestone.

---

## 1. Executive summary

Glimmer is a desktop screen-recorder for Windows 11 that produces "polished"
demo videos automatically. The user records the screen, a window, or a region;
Glimmer analyzes the cursor path, click stream, and active-window changes to
synthesize a sequence of smooth zoom/pan keyframes, smooths the cursor with a
1-Euro filter, animates clicks, overlays keystrokes, and composites the result
on a styled background. Export goes through Media Foundation with NVENC / AMF /
Quick Sync hardware paths and an FFmpeg software fallback.

The product is a self-contained Win32/WinUI 3 application built on .NET 8 with
performance-critical capture and composition paths in C++/WinRT (added in
milestone Beta). Everything is local; no cloud dependency.

---

## 2. Assumptions and constraints

- **OS surface:** Windows 11 22H2+. We deliberately target Windows Graphics
  Capture API (introduced in 1803) and the modern WinRT capture model; we will
  **not** support Windows 10.
- **Architectures:** x64 first-class, ARM64 day-one buildable; HEVC/AV1
  hardware support depends on adapter capability.
- **Display model:** Per-monitor V2 DPI awareness; HDR detection but SDR
  output for MVP (HDR-aware export deferred).
- **Capture model:** `GraphicsCaptureItem`-based; `IGraphicsCaptureItemInterop`
  for window/monitor picking; cursor and click metadata captured separately
  via Win32 low-level hooks **outside** the capture frame (so we can render
  the cursor ourselves and apply effects).
- **Audio model:** WASAPI loopback (process-loopback `ActivateAudioInterfaceAsync`
  on Win11) for system audio + a microphone endpoint capture stream. Mixed in
  software at 48 kHz / 32-bit float.
- **Encoding:** H.264 baseline must always work; HEVC + AV1 advertised only
  when the adapter reports support.
- **Protected content:** DRM-flagged surfaces (HDCP, `WDA_MONITOR`) return
  black frames — we surface a clear warning, not silently produce a broken
  recording.
- **Footprint:** Single MSIX, ~80–150 MB on disk after FFmpeg fallback.
  Project files: JSON manifest + a folder of source media references; no
  database.
- **What we are not building:** a full NLE, multi-track audio editing,
  collaboration/cloud sync, plugin SDK. These are explicit non-goals for v1.

---

## 3. Stack and rationale

| Concern | Choice | Why |
|---|---|---|
| App shell + UI | .NET 8 + WinUI 3 (Windows App SDK 1.5) | Native Win11 styling (Mica, Fluent), fast iteration in XAML/MVVM, first-class CsWinRT bindings to the Win11 capture/composition APIs. |
| Capture | Windows Graphics Capture API (`Windows.Graphics.Capture`) | Only API that captures Win11 modern windows reliably with the cursor flag separable, GPU-shared `Direct3D11CaptureFrame` surfaces, no `BitBlt` perf cliff. |
| Audio | WASAPI process-loopback + endpoint capture | Loopback without a virtual cable, per-app loopback (Win11 build 20348+), low latency. |
| Composition / live preview | D3D11 + D2D, swapchain panel in WinUI 3 | We already get GPU textures from the capture API; staying on the GPU avoids copy-back. D2D for vector overlays (cursor, click rings, key chips). |
| Hot paths (Beta) | C++/WinRT static lib called from C# via P/Invoke or WinRT projection | Frame-time work (zero-copy texture handoff to encoder) is unsafe in managed code; capture and encoder glue is C++. |
| Encoding | Media Foundation Sink Writer (NVENC/AMF/QuickSync via MFT) + FFmpeg fallback (libx264) | MF is the GPU-zero-copy path; FFmpeg is the universal fallback and our HEVC/AV1 software path. |
| Project format | JSON manifest + side-car assets | Diffable, scriptable, no schema-migration nightmare, no embedded DB. |
| Math/algorithms | Pure C# in `Glimmer.Core` and `Glimmer.SceneAnalysis` | Unit-testable on any OS; no Windows dependency. |
| Tests | xUnit + FluentAssertions; WinUI smoke tests via WinAppDriver | Standard for .NET; WinAppDriver covers UI golden paths. |

**Alternatives considered and rejected:**

- *Electron/Tauri + native helper.* Rejected: WinUI 3 yields better integration
  with capture/composition APIs and a much smaller footprint; the JS world has
  no native bridge to Graphics Capture without a custom Rust/C++ shim that
  ends up larger than the WinUI 3 path.
- *OBS-style libobs embed.* Rejected: libobs is excellent but its scene graph,
  preview loop, and threading model are very opinionated; integrating our
  smart-zoom / keyframe pipeline on top would mean fighting it, not using it.
- *Flutter desktop.* Rejected: Win11-native look-and-feel parity is hard;
  capture API integration would require platform channels back into C#/C++.
- *MAUI.* Rejected: WinUI 3 is the lower-level, faster-iterating substrate
  MAUI itself sits on for Windows; we don't need cross-platform.

---

## 4. Modules

```
┌──────────────────────────────────────────────────────────────────┐
│                       Glimmer.App (WinUI 3)                      │
│   StartView • RecordingView • EditorView • SettingsView          │
└──────────┬───────────────────────────┬─────────────────┬─────────┘
           │ MVVM commands             │ live preview    │
           ▼                           ▼                 ▼
   Glimmer.Project              Glimmer.Composition   Glimmer.Capture
   (model + autosave +         (D3D11 virtual cam +   (Graphics
    undo/redo + JSON IO)        overlays + preview)    Capture +
           ▲                           ▲                cursor/key
           │                           │                hooks)
           │                           │                 │
           │ project state read        │ surface         │ frames
           │                           │ handoff         │ + events
           │                           │                 │
           ▼                           │                 ▼
   Glimmer.SceneAnalysis ─ keyframes ──┘          Glimmer.Audio
   (cursor smoothing +                            (WASAPI loopback +
    attention detection +                          microphone)
    zoom keyframe builder)
                                                    │
                                                    │ PCM
                                                    ▼
                                            Glimmer.Export
                                            (MF Sink Writer +
                                             FFmpeg fallback +
                                             queue)
```

### 4.1 Glimmer.Core
Abstractions, plain-old data models, and math. No Windows dependencies. Where
the algorithm-heavy work lives that other modules consume.

### 4.2 Glimmer.Capture
Wraps `Windows.Graphics.Capture`. Owns a `Direct3D11CaptureFramePool`, drives
the live frame loop, and exposes incoming frames as IDs into a shared D3D11
texture pool. Owns cursor and keystroke capture via `SetWindowsHookEx` (mouse
+ keyboard low-level hooks). Cursor and key events are timestamped against the
same monotonic clock as frames.

### 4.3 Glimmer.Audio
Two `IAudioCaptureClient` streams — one WASAPI process-loopback for system
audio, one endpoint capture for the mic. Mixed in a small lock-free ring
buffer, sample-rate-normalized to 48 kHz float, output to the project as a
single stereo PCM stream plus an optional second track for mic-only.

### 4.4 Glimmer.SceneAnalysis
**This is where most of the polish lives.** Given the cursor sample stream,
click events, and active-window events:

1. Smooth the raw cursor path with a One-Euro filter (parameters tuned for
   pointer paths, not finger touches).
2. Run an attention detector that scores each moment by:
   - proximity to a click (within ±400 ms),
   - dwell time (cursor stationary inside a ε-radius for ≥ 250 ms),
   - active-window change events,
   - cursor velocity peaks ending in a dwell (intent-to-click pattern).
3. Cluster nearby attention events into "interest regions" with a
   minimum-on-screen-time so the camera doesn't yo-yo.
4. Synthesize zoom + pan keyframes (translate + scale of a virtual camera),
   with easing, dead zones, safe margins, follow-lag, and a configurable
   max scale. Output: a sorted list of `CameraKeyframe` records on the
   project timeline.

The full algorithm is documented in `ARCHITECTURE.md §SceneAnalysis`.

### 4.5 Glimmer.Composition
Owns the live preview and the offline render path. A "virtual camera" applies
the keyframe-driven transform to the capture texture; cursor, click, and
keystroke overlays render on top via D2D; background, padding, rounded
corners, and shadow render below. Both the preview swapchain and the export
frame loop pull from the same composition graph so what you see is what you
ship.

### 4.6 Glimmer.Project
Project model (clips, tracks, keyframes, presets), JSON I/O, autosave (debounced
writes + crash recovery via `*.glimmer-recover` sidecars), an `UndoRedoStack`
built on the command pattern.

### 4.7 Glimmer.Export
Encoder selection per available adapter (NVENC → AMF → Quick Sync →
software libx264 in order of preference). Frame source is the composition
graph's offline pass; audio source is the mixed PCM. Export queue with
progress, pause, and cancel.

### 4.8 Glimmer.App
WinUI 3 shell. MVVM, `Microsoft.Extensions.DependencyInjection` for wiring,
`CommunityToolkit.Mvvm` for source-generated commands/observable properties.

---

## 5. Repository structure

```
/
├── Glimmer.sln
├── Directory.Build.props          # shared msbuild props (TF, nullable, LangVersion)
├── Directory.Packages.props       # central package version management
├── global.json
├── .editorconfig
├── .gitignore
├── README.md
├── DESIGN.md                      # this file
├── ARCHITECTURE.md                # module internals
├── BACKLOG.md                     # MVP → Beta → v1 work items
├── docs/
│   └── adr/                       # architecture decision records (future)
├── src/
│   ├── Glimmer.Core/
│   ├── Glimmer.SceneAnalysis/
│   ├── Glimmer.Project/
│   ├── Glimmer.Capture/
│   ├── Glimmer.Audio/
│   ├── Glimmer.Composition/
│   ├── Glimmer.Export/
│   └── Glimmer.App/
└── tests/
    ├── Glimmer.Core.Tests/
    └── Glimmer.SceneAnalysis.Tests/
```

---

## 6. Roadmap

### M1 — MVP (8 weeks, single engineer)
Goal: a Windows 11 binary that captures, applies smart zoom + smoothed cursor,
and exports a polished MP4.

- Full-screen and primary-monitor capture, 1080p/30, with cursor hook.
- WASAPI loopback + mic, mixed to 48 kHz stereo.
- Project autosave + crash recovery.
- Smart-zoom MVP: clicks + dwell as attention triggers; single zoom level;
  ease-in/out only.
- Cursor smoothing on by default; click ring animation.
- Background presets (3 gradients + 1 image), padding, rounded corners, shadow.
- 16:9 export at 1080p H.264 via MF Sink Writer, NVENC if available else
  software libx264.
- Hotkeys: start, stop, pause.
- Start view, recording view, minimal editor view (timeline + inspector for
  zoom strength and padding/background only).

### M2 — Beta (further 8 weeks)
- Window and region capture, multi-monitor + per-monitor DPI.
- Webcam layer (round + rect, drop shadow), basic position presets.
- Keystroke overlay with Win11-correct key glyphs.
- Manual keyframe editing in the editor; full timeline with multiple zooms.
- 9:16, 1:1, 4:5 aspect-ratio targets with smart safe-area placement.
- HEVC export when supported; AMF and Quick Sync hardware paths.
- Export queue UI, pause/cancel/restart.
- C++/WinRT zero-copy texture handoff to encoder.

### M3 — v1 (further 8 weeks)
- AV1 export where supported; HDR-aware preview.
- Webcam background blur / removal (DirectML segmentation model).
- Cursor motion blur opt-in; per-click style.
- Library of community-quality presets, theme tokens (light/dark/custom).
- Onboarding tour, accessibility pass (Narrator, contrast, keyboard nav).
- Crash telemetry opt-in, code-signed installer, auto-update.

---

## 7. Backlog (excerpt; full list in `BACKLOG.md`)

P0 = must-have for MVP; P1 = Beta; P2 = v1.

| ID    | P  | Title                                                   |
|-------|----|---------------------------------------------------------|
| CAP-1 | P0 | `GraphicsCaptureItem` for primary monitor               |
| CAP-2 | P0 | Frame pool wired to D3D11 device shared with composer   |
| CAP-3 | P0 | Low-level mouse hook → `CursorSample` stream            |
| CAP-4 | P1 | Window picker + window capture                          |
| CAP-5 | P1 | Region selector overlay                                 |
| AUD-1 | P0 | WASAPI process-loopback at 48 kHz stereo                |
| AUD-2 | P0 | Microphone endpoint capture + level meter               |
| SA-1  | P0 | `OneEuroFilter` + `CursorSmoother`                      |
| SA-2  | P0 | `AttentionDetector` (clicks + dwell)                    |
| SA-3  | P0 | `ZoomKeyframeBuilder` with dead zone + min hold time    |
| SA-4  | P1 | Active-window change as attention signal                |
| SA-5  | P1 | Velocity-peak heuristic                                 |
| COM-1 | P0 | Virtual camera transform on capture texture             |
| COM-2 | P0 | Cursor overlay (rendered ourselves, not from frame)     |
| COM-3 | P0 | Click ring animation                                    |
| COM-4 | P0 | Background + padding + radius + shadow                  |
| COM-5 | P1 | Webcam layer                                            |
| COM-6 | P1 | Keystroke chip overlay                                  |
| PRJ-1 | P0 | JSON project model + load/save                          |
| PRJ-2 | P0 | `UndoRedoStack`                                         |
| PRJ-3 | P0 | Debounced autosave + recovery sidecar                   |
| EXP-1 | P0 | MF Sink Writer H.264, software fallback                 |
| EXP-2 | P1 | NVENC / AMF / QuickSync MFT selection                   |
| EXP-3 | P1 | Export queue UI                                         |
| EXP-4 | P2 | HEVC + AV1                                              |
| UI-1  | P0 | Start view                                              |
| UI-2  | P0 | Recording HUD                                           |
| UI-3  | P0 | Minimal editor                                          |
| UI-4  | P1 | Full timeline + keyframe editing                        |
| UI-5  | P1 | Settings view                                           |
| UI-6  | P2 | Onboarding tour                                         |
| QA-1  | P0 | Unit tests for Core math + SceneAnalysis                |
| QA-2  | P1 | WinAppDriver smoke test for record→export               |

---

## 8. Key types

The full interface set is in `src/Glimmer.Core/Abstractions/`. The headline
contracts:

```csharp
public interface ICaptureEngine : IAsyncDisposable
{
    event EventHandler<CaptureFrame> FrameArrived;
    event EventHandler<CursorSample> CursorSampled;
    event EventHandler<ClickEvent> ClickOccurred;
    Task StartAsync(CaptureSource source, CaptureSettings settings, CancellationToken ct);
    Task PauseAsync();
    Task ResumeAsync();
    Task StopAsync();
}

public interface ISceneAnalyzer
{
    SceneAnalysisResult Analyze(
        IReadOnlyList<CursorSample> cursor,
        IReadOnlyList<ClickEvent> clicks,
        IReadOnlyList<FocusEvent> focus,
        SceneAnalysisSettings settings);
}

public interface IRenderer
{
    void Compose(ProjectState project, TimeSpan at, RenderTarget target);
}

public interface IExporter
{
    Task<ExportResult> ExportAsync(
        ProjectState project,
        ExportSettings settings,
        IProgress<ExportProgress> progress,
        CancellationToken ct);
}
```

Headline models: `Project`, `Clip`, `CameraKeyframe`, `CursorSample`,
`ClickEvent`, `KeystrokeEvent`, `RecordingSettings`, `ExportSettings`.

---

## 9. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Smart-zoom feels twitchy | Dead zone + minimum hold time + 1-Euro pre-smoothing; user-facing "zoom strength" slider that maps to algorithm parameters; manual override mode. |
| Capture stutters on low-end GPUs | Throttle composition preview to 30 fps when GPU budget is tight; recording itself always runs at the configured rate from the frame pool, which is GPU-driven, not CPU-timer-driven. |
| Hardware encoder absence on user's machine | Detect at startup, fall back to libx264; surface a single "Export quality" slider that maps to bitrate + preset rather than exposing encoder choice. |
| Protected content shows black | Detect black frames from `WDA_MONITOR`-protected windows and surface a clear warning in-app before the user records 30 minutes of nothing. |
| Audio device removal mid-recording | `IMMNotificationClient` listener; if a source drops we keep recording the remaining sources and mark the gap in the project. |
| Cursor hook conflicts with anti-cheat / accessibility tools | Cursor capture is optional — if the low-level hook install fails we record without cursor metadata and disable smart zoom + cursor effects, with a banner. |
| WinUI 3 framework churn | Pin Windows App SDK version in `Directory.Packages.props`; avoid preview-only APIs. |
| Multi-monitor + mixed DPI math errors | All `CursorSample` coordinates are normalized to the captured source's coordinate space at sample time; no virtual-screen coordinates leak into SceneAnalysis. |
| Large project autosave thrashes disk | Debounce writes (500 ms idle); diff serializer plans for v1 if size becomes a problem. |
| Name "Glimmer" already trademarked in software | Run a trademark search before public beta; rename via solution-wide find-replace of `Glimmer` namespace. |

---

## 10. Acceptance criteria

MVP ships when, on a clean Windows 11 22H2 box with the Windows App SDK
runtime installed:

1. The app launches in under 1.5 s to the start view, cold.
2. Selecting "Record primary monitor" and pressing Start begins recording
   within 250 ms, with a 3-2-1 countdown HUD.
3. A 60-second 1080p recording with cursor movement and 5 clicks produces a
   project where:
   - cursor path in preview is visibly smoother than raw input,
   - at least one zoom keyframe was generated per clear "interest region",
   - no zoom keyframe was generated for micro-cursor-jitter,
   - autosave file exists on disk within 500 ms of any project edit.
4. Exporting that project at 1080p H.264 produces an MP4 that plays in
   Windows Media Player and VLC, with synced audio and no visible frame
   tearing.
5. Killing the process during editing and relaunching restores the project
   from the recovery sidecar with no data loss.
6. Unit tests in `Glimmer.Core.Tests` and `Glimmer.SceneAnalysis.Tests` are
   green.
7. No window of the app is missing a Win11 title-bar treatment (rounded
   corners, Mica or acrylic backdrop).
