# Lumencast — Design Summary

## 1. Executive summary

Lumencast is a desktop application for Windows 11 that records the screen, a window, or a region and automatically transforms the recording into a polished, motion-graphic-grade video. The pipeline is fully local: capture → analyse → compose → encode.

The product targets developers, designers, founders, and educators who need a *short, beautiful* demo clip without learning a NLE. The differentiator versus generic screen recorders is the **scene-analysis** stage, which observes cursor motion, clicks, and focus changes during the recording and emits a keyframe track that a virtual camera follows: smooth zooms, dwell-aware pans, dead-zoned motion, and animated click feedback.

The product is inspired by the category Screen Studio (macOS) defined. It is an original product with its own code, brand ("Lumencast"), visual design, and assets. No Screen Studio source, branding, or pixel-level UI is reused.

## 2. Assumptions and constraints

- Target OS: Windows 11 22H2 and newer. Windows 10 is **out of scope** (Windows.Graphics.Capture exists on Win10 but the audio loopback story, Composition v2, and WinUI 3 polish all favour Win11).
- Architectures: x64 primary, ARM64 prepared (no native dependency that is x64-only).
- Offline-first. No telemetry beyond a crash dump opt-in. No cloud account required.
- Single-user desktop app, no multi-tenant concerns.
- Users own the recordings; the app never uploads without an explicit user action.
- A typical target machine has a discrete or integrated GPU capable of NVENC / AMF / QSV. Software encoding is a fallback, not a target.
- We accept that capture of DRM-protected surfaces (Netflix, some banking apps) returns black frames per OS policy. This is documented, not worked around.

## 3. Stack and rationale

| Layer | Choice | Rationale |
|---|---|---|
| UI shell | **.NET 8 + WinUI 3 (Windows App SDK 1.5)** | Native Windows 11 look (Mica, Acrylic, Fluent), packaged or unpackaged deployment, modern XAML, full P/Invoke and WinRT interop, large ecosystem. |
| Capture | **Windows.Graphics.Capture** (WinRT) | First-party, low-overhead DXGI surface capture, supports per-monitor/per-window/region, DPI-aware, HDR-aware, sanctioned by Microsoft (the alternative — magnification API or DXGI duplication — is more brittle and worse on multi-GPU laptops). |
| Cursor metadata | **Win32 raw input + GetCursorInfo polling** | Capture API does *not* give raw cursor samples on a stable cadence; we sample at 240Hz on a dedicated thread to get high-resolution input for the One-Euro filter. |
| Audio | **WASAPI loopback (system) + WASAPI capture (mic)** via NAudio or hand-rolled WAVEFORMATEX | Standard, low-latency, supports per-process loopback (Win 10 21H2+) which we use to record only the captured app's audio when targeting a window. |
| Composition / preview | **Direct3D 11 + Direct2D + DirectComposition** via Vortice.Windows (managed bindings) | We already get DXGI surfaces from the capture API. Staying in D3D11 means zero CPU→GPU readback for preview. Direct2D handles overlays. DirectComposition lets us blend the preview with WinUI 3 efficiently. |
| Encoding | **Media Foundation Sink Writer** with hardware encoder (NVENC / AMF / QSV) and software (`H.264 / H.265`) fallback | First-party, supports hardware acceleration without bundling a binary. FFmpeg is available as a **future optional plugin** but is not the default to keep package size small and licensing simple (LGPL/GPL flavours of FFmpeg complicate redistribution). |
| Hot paths (later) | **C++/WinRT or Rust** crate exposed via P/Invoke | Reserved for situations where managed code can't hit the frame budget (e.g. CPU-side YUV conversion before encoding on machines without hardware encoder). Not on the MVP critical path. |
| Project storage | JSON (`System.Text.Json`) + sibling asset directory | Human-debuggable, fast to load, friction-free for autosave. |
| DI / lifecycle | `Microsoft.Extensions.Hosting` | Standard, gives us logging, configuration, scoped services. |

### Why not Electron / WebView2 / Tauri

A Chromium shell forces us to round-trip GPU surfaces through the browser compositor (or write a native module anyway). Capture, encode, and preview all live closer to D3D11 in a native stack. The UI surface we need (start screen, recording toolbar, editor) is small enough that XAML is not the bottleneck.

### Why not OBS-style internals

OBS is excellent but its data model is "scenes and sources for live streaming." We need a *project* with a *timeline*, *keyframes*, and an offline encode pipeline driven by scene analysis. We borrow ideas (DXGI capture pipeline, async frame ring) but not architecture.

## 4. Module overview

See [`ARCHITECTURE.md`](ARCHITECTURE.md). Eight modules, one solution:

```
Lumencast.Core              — domain types, math, filters, easing (platform-agnostic)
Lumencast.Capture           — screen/window/region, cursor metadata, keyboard events
Lumencast.Audio             — WASAPI loopback + mic
Lumencast.SceneAnalysis     — cursor/click → smart-zoom keyframes (platform-agnostic)
Lumencast.Render            — D3D11/D2D composition, virtual camera, overlays
Lumencast.Project           — project model, serialization, undo/redo, autosave
Lumencast.Export            — Media Foundation encoder, queue, hardware accel detection
Lumencast.App               — WinUI 3 app, views, viewmodels, hotkeys
```

`Core` and `SceneAnalysis` are netstandard2.1 / net8.0 portable — they have full unit-test coverage on Linux CI. Everything else targets `net8.0-windows10.0.19041.0`.

## 5. Acceptance criteria

Lumencast v1 ships when, on a representative Windows 11 laptop (Intel 12th-gen, integrated graphics, 16GB RAM):

1. **Capture stability** — A continuous 10-minute 1080p60 recording of an arbitrary application produces fewer than 0.2% dropped frames and zero audio drift > 50ms at the end.
2. **Smart zoom quality** — On a curated set of 20 reference recordings (text editing, terminal, drag-and-drop, dropdown navigation), an untrained reviewer rates the auto-generated camera as "smooth and well-targeted" on at least 16 of 20. The remaining ≤4 must be fixable with one manual keyframe edit.
3. **Cursor smoothness** — The rendered cursor path has no visible jitter at 60fps playback. Measured: variance of inter-frame velocity is less than 1.4× the underlying input variance.
4. **Click animation** — All clicks captured during recording appear in the export within ±1 frame.
5. **Export performance** — A 5-minute 1080p60 source exports at ≥1.5× realtime with hardware encoder available, ≥0.4× realtime with software fallback.
6. **UI responsiveness** — Recording toolbar, preview thumbnail, and editor remain at ≥55fps during recording and editing on the reference machine.
7. **Autosave / crash recovery** — Killing the app process during editing recovers the project to within 5 seconds of work on next launch.
8. **Original look** — Independent reviewer confirms the UI is not a pixel-for-pixel clone of Screen Studio.

See `ROADMAP.md` for the MVP and Beta criteria (less strict than v1).

## 6. Privacy and security

- No network calls in MVP. The packaged manifest declares no `internetClient` capability.
- Crash dumps written locally; opt-in upload introduced post-v1 with a clearly-labelled toggle.
- Captured audio is never persisted outside the project directory (which the user chooses).
- Cursor position and keystroke captures are stored only within the active project, not in any global log. Keystroke capture is disabled by default; enabling it surfaces a one-time confirmation dialog.

## 7. Naming and branding

Product name: **Lumencast**. Domain placeholder: `lumencast.app`. Codename of the v1 release: "First Light". App ID: `app.lumencast.desktop`. Bundle GUID and signing certificates are provisioned per-environment, not committed to source.

No assets, fonts, or logos are reused from third-party products. Icons are placeholder until visual identity is finalised in the v1 milestone.
