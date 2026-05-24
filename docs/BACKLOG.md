# Lumencast — Backlog

Priorities: **P0** (must-have for current milestone), **P1** (should-have), **P2** (nice-to-have), **P3** (deferred).

Each item lists the module it lives in.

## MVP backlog

### Capture

- **P0** Windows.Graphics.Capture: full-screen target.  `Lumencast.Capture`
- **P0** Windows.Graphics.Capture: single-window target by HWND.  `Lumencast.Capture`
- **P0** Frame ring buffer with backpressure (drops oldest if downstream stalls beyond N frames).  `Lumencast.Capture`
- **P0** Cursor sampler: 240Hz polling thread + RawInput hook.  `Lumencast.Capture`
- **P0** Synchronise cursor sample timestamps to capture clock.  `Lumencast.Capture`
- **P1** Pause/resume capture.  `Lumencast.Capture`
- **P1** Region capture (defer to Beta if it slips).  `Lumencast.Capture`

### Audio

- **P0** WASAPI loopback capture (system audio).  `Lumencast.Audio`
- **P0** WASAPI microphone capture with device enumeration.  `Lumencast.Audio`
- **P0** Mixer: align loopback and mic to common clock, resample to 48kHz s16le.  `Lumencast.Audio`
- **P1** Per-source gain control.  `Lumencast.Audio`
- **P2** Level meters (UI feedback during recording).  `Lumencast.Audio`

### Scene analysis

- **P0** One-Euro filter implementation.  `Lumencast.SceneAnalysis`
- **P0** Click detector (debounced down→up pairing).  `Lumencast.SceneAnalysis`
- **P0** Dwell detector (configurable radius + duration).  `Lumencast.SceneAnalysis`
- **P0** Attention scorer (spatial Gaussian + temporal decay).  `Lumencast.SceneAnalysis`
- **P0** Zoom keyframe generator v0 (single-anchor segments).  `Lumencast.SceneAnalysis`
- **P0** Safe-margin clamp.  `Lumencast.SceneAnalysis`
- **P1** Focus-change attention trigger.  `Lumencast.SceneAnalysis`
- **P1** Velocity-aware easing selection per transition.  `Lumencast.SceneAnalysis`

### Render

- **P0** D3D11 device + context wrapper with adapter selection (prefer dGPU when available).  `Lumencast.Render`
- **P0** Composer with layer chain: base → camera → cursor → click effect → padding → background.  `Lumencast.Render`
- **P0** VirtualCamera: translate+scale, interpolated from keyframes at any time t.  `Lumencast.Render`
- **P0** Cursor overlay renderer (PNG cursor sprite, smooth interpolation).  `Lumencast.Render`
- **P0** Click ring effect renderer.  `Lumencast.Render`
- **P0** Background renderer: solid colour.  `Lumencast.Render`
- **P0** Rounded-corners + drop-shadow pass.  `Lumencast.Render`
- **P1** Background renderer: gradient, blur, image.  `Lumencast.Render`
- **P1** Webcam layer.  `Lumencast.Render`
- **P1** Keyboard overlay renderer.  `Lumencast.Render`

### Project

- **P0** ProjectModel POCO + JSON serializer (versioned).  `Lumencast.Project`
- **P0** Autosave service (debounced).  `Lumencast.Project`
- **P0** Undo/redo stack (command pattern).  `Lumencast.Project`
- **P1** Project upgrade migrations (v1→v2 placeholder).  `Lumencast.Project`
- **P2** Project export/import as zip.  `Lumencast.Project`

### Export

- **P0** Media Foundation Sink Writer wrapper.  `Lumencast.Export`
- **P0** Hardware encoder selection (NVENC / AMF / QSV detection).  `Lumencast.Export`
- **P0** Software encoder fallback.  `Lumencast.Export`
- **P0** Frame renderer: walks project timeline, asks Composer for each frame, pushes to encoder.  `Lumencast.Export`
- **P0** Export queue with progress and cancel.  `Lumencast.Export`
- **P1** H.265 option.  `Lumencast.Export`
- **P1** Quality presets (Draft / Standard / High / Ultra).  `Lumencast.Export`

### UI

- **P0** Start screen (recent projects + "New recording" CTA).  `Lumencast.App`
- **P0** Source-picker (monitor / window).  `Lumencast.App`
- **P0** Recording toolbar (start, pause, stop, time).  `Lumencast.App`
- **P0** Editor view (preview pane, timeline, inspector).  `Lumencast.App`
- **P0** Export dialog (preset, format, output path, progress).  `Lumencast.App`
- **P0** HotkeyService (start/stop/pause via global hotkeys).  `Lumencast.App`
- **P0** Light/dark theme.  `Lumencast.App`
- **P1** Onboarding tooltips on first launch.  `Lumencast.App`
- **P1** Settings page (hotkeys, devices, export defaults).  `Lumencast.App`

### Cross-cutting

- **P0** Logging via `Microsoft.Extensions.Logging` + Serilog sink to %LOCALAPPDATA%.  cross-cutting
- **P0** Crash handler (writes mini-dump + project snapshot reference).  cross-cutting
- **P1** Telemetry framework (opt-in, off by default).  cross-cutting
- **P1** App packaging (MSIX) with sideload-friendly cert.  cross-cutting

## Beta-only additions

- Webcam layer & device enumeration.  `Lumencast.Capture` / `Lumencast.Render`
- Keyboard event capture + overlay with privacy gate.  `Lumencast.Capture` / `Lumencast.Render`
- Multi-keyframe manual editing UI.  `Lumencast.App`
- Aspect ratios 9:16, 1:1, 4:5, custom.  `Lumencast.Render`
- 1440p / 4K capture.  `Lumencast.Capture`
- Smart-zoom v1.  `Lumencast.SceneAnalysis`

## v1-only additions

- ARM64 build validation.  cross-cutting
- HDR capture + tone mapping.  `Lumencast.Capture` / `Lumencast.Render`
- H.265 export.  `Lumencast.Export`
- Webcam background blur / removal.  `Lumencast.Render`
- Localisation framework.  `Lumencast.App`
- MSIX-store publishing pipeline.  cross-cutting
