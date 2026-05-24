# Glimmer — Backlog

Priorities: **P0** = MVP, **P1** = Beta, **P2** = v1.
"S" = small (≤1 day), "M" = medium (2–5 days), "L" = large (1–2 weeks).

## Capture (CAP)

| ID    | P  | S | Title                                                                |
|-------|----|---|----------------------------------------------------------------------|
| CAP-1 | P0 | M | `GraphicsCaptureItem` for primary monitor; frame pool lifecycle      |
| CAP-2 | P0 | M | Share D3D11 device with composer; zero-copy frame handoff            |
| CAP-3 | P0 | M | `WH_MOUSE_LL` hook → `CursorSample` stream, monotonic timestamps     |
| CAP-4 | P1 | M | Window picker via `IGraphicsCaptureItemInterop`                      |
| CAP-5 | P1 | M | Region selector overlay window                                        |
| CAP-6 | P1 | S | Multi-monitor enumeration + per-monitor DPI translation              |
| CAP-7 | P1 | S | `WinEventHook` for active-window changes → `FocusEvent` stream       |
| CAP-8 | P1 | M | Pause/resume that doesn't break frame timestamps                     |
| CAP-9 | P2 | M | HDR detection, SDR conversion path                                   |

## Audio (AUD)

| ID    | P  | S | Title                                                                |
|-------|----|---|----------------------------------------------------------------------|
| AUD-1 | P0 | M | WASAPI process-loopback @ 48 kHz stereo float                        |
| AUD-2 | P0 | M | Microphone endpoint capture + level meter                            |
| AUD-3 | P0 | S | Mix to single stereo PCM track + keep mic isolated                   |
| AUD-4 | P0 | S | A/V sync against monotonic clock                                     |
| AUD-5 | P1 | M | `IMMNotificationClient` for device-removal mid-record                |
| AUD-6 | P2 | L | RNNoise-class noise suppression for mic                              |

## SceneAnalysis (SA)

| ID    | P  | S | Title                                                                |
|-------|----|---|----------------------------------------------------------------------|
| SA-1  | P0 | S | `OneEuroFilter` + `CursorSmoother`                                   |
| SA-2  | P0 | M | `AttentionDetector` — clicks + dwell                                 |
| SA-3  | P0 | M | `ZoomKeyframeBuilder` — regions → keyframes with hold/dead-zone      |
| SA-4  | P1 | S | Active-window change as attention signal                             |
| SA-5  | P1 | S | Velocity-peak intent-to-click heuristic                              |
| SA-6  | P1 | S | "Zoom strength" UI slider mapped to algorithm params                 |
| SA-7  | P2 | M | Optional ML-based saliency model (DirectML) as alternative scorer    |

## Composition (COM)

| ID    | P  | S | Title                                                                |
|-------|----|---|----------------------------------------------------------------------|
| COM-1 | P0 | M | Virtual camera transform applied to capture texture                  |
| COM-2 | P0 | M | Cursor overlay rendered from `CursorSample` data                     |
| COM-3 | P0 | S | Click ring animation (configurable color/size/duration)              |
| COM-4 | P0 | M | Background (gradient/image), padding, rounded corners, shadow        |
| COM-5 | P1 | M | Webcam layer with round/rect mask + shadow                           |
| COM-6 | P1 | M | Keystroke chip overlay with Win11 glyphs + queue logic               |
| COM-7 | P1 | S | Aspect-ratio target with safe-area composer                          |
| COM-8 | P2 | M | Background blur / removal for webcam via DirectML                    |
| COM-9 | P2 | S | Cursor motion blur opt-in                                            |

## Project (PRJ)

| ID    | P  | S | Title                                                                |
|-------|----|---|----------------------------------------------------------------------|
| PRJ-1 | P0 | M | Project model + JSON serializer + schema version                     |
| PRJ-2 | P0 | M | `UndoRedoStack` + command coalescing                                 |
| PRJ-3 | P0 | S | Debounced autosave + `*.recover` sidecar + recovery prompt           |
| PRJ-4 | P1 | S | Presets library (read/write)                                         |
| PRJ-5 | P2 | M | Diff-based save for large projects                                   |

## Export (EXP)

| ID    | P  | S | Title                                                                |
|-------|----|---|----------------------------------------------------------------------|
| EXP-1 | P0 | M | MF Sink Writer H.264, software libx264 fallback via FFmpeg           |
| EXP-2 | P1 | L | Hardware encoder MFT selection (NVENC / AMF / Quick Sync)            |
| EXP-3 | P1 | M | Export queue UI with progress, pause, cancel                         |
| EXP-4 | P2 | M | HEVC export (where supported) + bit depth handling                   |
| EXP-5 | P2 | L | AV1 export (where supported)                                         |
| EXP-6 | P2 | S | Per-preset bitrate ladders                                           |

## UI (UI)

| ID   | P  | S | Title                                                                |
|------|----|---|----------------------------------------------------------------------|
| UI-1 | P0 | M | Start view (record source picker, audio toggles)                     |
| UI-2 | P0 | M | Recording HUD (countdown, levels, stop button, hotkey hints)         |
| UI-3 | P0 | M | Minimal editor (zoom strength, background, padding, export)          |
| UI-4 | P1 | L | Full timeline + manual keyframe editor                               |
| UI-5 | P1 | M | Settings view (hotkeys, devices, paths)                              |
| UI-6 | P1 | S | Light/dark/system theme                                              |
| UI-7 | P2 | M | Onboarding tour                                                      |
| UI-8 | P2 | M | Accessibility pass (Narrator labels, contrast, full keyboard nav)    |

## QA

| ID   | P  | S | Title                                                                |
|------|----|---|----------------------------------------------------------------------|
| QA-1 | P0 | M | xUnit tests for Core math + SceneAnalysis                            |
| QA-2 | P1 | M | WinAppDriver smoke test: record 5 s → export → file plays            |
| QA-3 | P1 | S | Crash-recovery integration test (kill-restart-restore)               |
| QA-4 | P2 | M | Performance bench: 1080p60 record, frame-drop budget                 |

## Infra

| ID    | P  | S | Title                                                                |
|-------|----|---|----------------------------------------------------------------------|
| INF-1 | P0 | S | CI on GitHub Actions: `windows-2022`, `dotnet build` + tests         |
| INF-2 | P1 | S | MSIX packaging in CI                                                 |
| INF-3 | P1 | S | Code signing                                                         |
| INF-4 | P2 | M | Auto-update channel                                                  |
| INF-5 | P2 | S | Opt-in crash telemetry                                               |
