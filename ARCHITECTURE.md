# Glimmer — Architecture notes

Complement to `DESIGN.md`. This is the "how it actually works" document.

## Threading model

- **UI thread:** WinUI 3 DispatcherQueue. MVVM only; no GPU work, no I/O.
- **Capture thread:** owned by `Direct3D11CaptureFramePool.FrameArrived`,
  fires on a thread pool work item with a fresh `Direct3D11CaptureFrame`.
  Surfaces are sent to a single-producer single-consumer queue read by the
  composer.
- **Composer thread:** dedicated thread pinned to a `D3D11DeviceContext`
  worker; renders the current scene into either the preview swapchain or an
  offline texture for export.
- **Audio threads:** WASAPI callback threads (one per endpoint). Mix down
  into a lock-free ring buffer that the export pipeline drains.
- **Encode thread:** owned by Media Foundation Sink Writer; we feed it via
  IMFSample inputs sourced from the composer.
- **Scene analysis:** runs as a background `Task` after stop; results applied
  to the project on the UI thread.

## Capture pipeline

```
GraphicsCaptureItem ──► Direct3D11CaptureFramePool ──► (FrameArrived)
                                                          │
                                                          ▼
                                          Composer queue ──► Composer
                                                                │
                          ┌─────────────────────────────────────┴───────┐
                          ▼                                             ▼
                  Preview swapchain                             Export texture
                  (live composition)                            (per-frame for MF)
```

Cursor sampling runs in parallel via a `WH_MOUSE_LL` hook. Each sample is
timestamped against `QueryPerformanceCounter` and converted into the source's
coordinate space immediately so SceneAnalysis never has to think about
virtual-screen geometry.

Clicks come from the same hook (left/right/middle button down/up); active-window
changes come from a `WinEventHook` listening on `EVENT_SYSTEM_FOREGROUND`.

## SceneAnalysis algorithm

Inputs:
- `cursor`: `IReadOnlyList<CursorSample>` (time, x, y).
- `clicks`: `IReadOnlyList<ClickEvent>` (time, button, x, y).
- `focus`: `IReadOnlyList<FocusEvent>` (time, hwnd-equivalent token).
- `settings`: `SceneAnalysisSettings` (sensitivity, max scale, hold time, etc.).

Steps:

1. **Smooth cursor.** Run all cursor samples through `OneEuroFilter` with
   `minCutoff = 1.0`, `beta = 0.007`, `dCutoff = 1.0` (tuned for mouse paths
   at ~120 Hz sample rate). Output: `smoothedCursor`.

2. **Score attention.** Build an array of `attention(t)` over the recording
   duration sampled at 100 Hz. Each sample contributes:
   - +1.0 for ±400 ms around a click,
   - +0.7 for the duration of a dwell (cursor within 12 px radius for
     ≥ 250 ms),
   - +0.5 for ±200 ms around a focus event,
   - +0.3 for an intent-to-click pattern (velocity peak followed by
     deceleration to dwell within 500 ms).

3. **Find regions.** Cluster the cursor positions over the recording into
   spatial bins; for each attention sample, find the bin containing the
   cursor at that moment. Aggregate to a list of `InterestRegion` records:
   `(centerXY, weight, startTime, endTime)`. Drop regions with weight below
   a noise threshold.

4. **Plan camera shots.** Walk the regions in time order. Open with a wide
   shot (scale 1.0, centered). Each region becomes a camera shot at
   `scale = clamp(1.5 + 0.5 * normalized_weight, 1.0, settings.MaxScale)`
   centered on the region with safe-margin clamping so the shot doesn't go
   off-frame.

5. **Respect spacing.** Merge consecutive shots whose interval is smaller
   than `settings.MinHoldTime` (default 1.2 s). Insert wide-shot transitions
   between non-adjacent regions if there's more than `settings.WideShotGap`
   (default 2.5 s) of low-attention time.

6. **Emit keyframes.** For each shot, emit two camera keyframes: one at the
   shot start with `easeOutCubic` (typically 350–500 ms ease-in), one at the
   shot end with `easeInCubic` (returning to wide if no immediately-following
   shot). All easing happens through the `Easing` static API.

7. **Apply dead zone in real time.** At render time the virtual camera
   ignores sub-`DeadZoneRadius` deltas; SceneAnalysis already aggregates into
   regions, but the dead zone is a second safety net for manual edits.

The algorithm is intentionally heuristic, not ML, because:
- it must run in seconds on any machine,
- it has to be debuggable and tunable by humans,
- ground-truth datasets for "good zoom timing" don't exist at scale.

The unit tests in `tests/Glimmer.SceneAnalysis.Tests` pin the headline
behaviors so we can change parameters without regressing them.

## Composition pipeline

The composer evaluates these layers, bottom-up, every frame:

1. Background fill (solid / gradient / image / blur).
2. Padding, drop shadow, rounded-corner mask on the captured texture.
3. The capture texture transformed by the **virtual camera** (translate +
   scale derived from `CameraKeyframe` interpolation at `t`).
4. Cursor overlay — we render the cursor ourselves from `CursorSample` data
   (smoothed), not from the OS-baked cursor in the captured frame. This is
   the only way to give it scale, drop shadow, and click animations
   independent of the captured pixels.
5. Click effect overlay (rings, pulses).
6. Keystroke chip overlay.
7. Webcam layer (Beta).

The composer is used identically by the live preview and the export pass,
which is what guarantees "what you see is what you ship".

## Project format

Each project is a folder:

```
my-recording.glimmerproj/
├── project.json              # the manifest (versioned schema)
├── project.json.recover      # autosave sidecar, written debounced
├── media/
│   ├── capture.mp4           # raw screen capture (intermediate)
│   ├── microphone.wav
│   ├── system-audio.wav
│   └── cursor.bin            # binary cursor sample stream
└── thumbnails/
    └── 0001.jpg              # generated lazily
```

`project.json` is a single JSON object with a numeric schema version at the
top. Loading rejects unknown major versions; minor versions are forward-
compatible (unknown fields preserved on save).

## Undo/redo

`UndoRedoStack` is built on the command pattern. Each user-visible edit
(change zoom strength, drag a keyframe, swap background, trim) is wrapped in
an `IProjectCommand` with `Apply(ProjectState)` and `Revert(ProjectState)`.
Commands are coalesced when they target the same property within a 400 ms
window (so dragging a slider produces one undo entry, not 60).
