# Lumencast — Architecture

## Layering

```
+--------------------------------------------------------------+
|  Lumencast.App (WinUI 3)                                     |
|    Views, ViewModels, HotkeyService, Composition swap-chain  |
+----------+--------------------------------+------------------+
           |                                |
+----------v-----------+   +----------------v---------------+
| Lumencast.Project    |   | Lumencast.Render               |
|  ProjectModel        |   |  D3D11Context, Composer,       |
|  Serializer          |   |  VirtualCamera, Overlays       |
|  Undo/Redo, Autosave |   |                                |
+----------+-----------+   +----------------+---------------+
           |                                |
+----------v-----------+   +----------------v---------------+   +-----------+
| Lumencast.SceneAnalysis|  | Lumencast.Capture              |   | Lumencast |
|  ZoomKeyframeGenerator |  |  IScreenCapture (WGC)          |   | .Export   |
|  ClickDetector         |  |  ICursorCapture                |   |  SinkWrite|
|  AttentionScorer       |  |  IKeyboardEventCapture         |   |  Queue    |
+----------+-------------+  +----------------+---------------+   +-----+-----+
           |                                 |                         |
           |                +----------------v---------+               |
           |                | Lumencast.Audio          |               |
           |                |  WASAPI loopback + mic   |               |
           |                +----------------+---------+               |
           |                                 |                         |
+----------v---------------------------------v-------------------------v-----+
|                            Lumencast.Core                                  |
|   Vec2, Rect, Time, Easing, OneEuroFilter, IClock, Keyframe, LayerSpec     |
+----------------------------------------------------------------------------+
```

`Core` is at the bottom. Nobody else depends on `App`. Capture, Audio, Render, Export, and SceneAnalysis depend only on `Core` and each other through interfaces declared in `Core`.

## Data flow during recording

```
                +------------------+
                |  Screen frame    |---+
                |  (DXGI surface)  |   |
                +------------------+   |
                                       |        +-------------------+
                +------------------+   +------> |  CaptureSession   |
                |  Cursor sample   |---+         |  - frame ring     |
                |  (x,y,buttons,t) |   |         |  - audio ring     |
                +------------------+   |         |  - input log      |
                                       |         +---------+---------+
                +------------------+   |                   |
                |  Audio chunk     |---+                   v
                |  (loopback+mic)  |                +------+------+
                +------------------+                | Persist to  |
                                                    | .lcproj     |
                                                    +-------------+
```

Frames are *not* re-encoded during recording. We persist the raw DXGI-backed YUV/NV12 stream (or BGRA if hardware does not give us YUV) into a fragmented MP4 container (lossless intermediate or, if disk is tight, lightweight H.264 CRF 18). Cursor and audio are persisted as sidecar streams referenced by the project file.

The rationale: scene analysis and rendering should be **non-destructive**. The user can re-tune zoom, padding, colour, click style at any point after the recording without re-capture.

## Data flow during editing / export

```
                          .lcproj (json)
                                |
                                v
                        +---------------+
                        | ProjectModel  |
                        +-------+-------+
                                |
                                v
                        +---------------+
                        | SceneAnalysis | --(auto-keyframes)-->
                        +-------+-------+                     \
                                |                              v
                                |                       +-----------------+
                                |                       | Timeline merge  |
                                |                       | (auto + manual) |
                                |                       +--------+--------+
                                |                                |
                                v                                v
                        +-----------------------------------------------+
                        |              Composer / VirtualCamera         |
                        |                                               |
                        | base layer (capture) → camera transform →     |
                        | cursor overlay → click effects → keyboard     |
                        | overlay → webcam layer → padding/shadow →     |
                        | background                                    |
                        +-----------------------+-----------------------+
                                                |
                       preview swap-chain ◄-----+----► Export.SinkWriter
                                                                 |
                                                                 v
                                                            output.mp4
```

The Composer is the **single** rendering codepath. Preview and export share it. The only thing that differs is the swap-chain vs. encoder sink at the end. This guarantees "what you see is what you export."

## Threading model

| Thread | Responsibility |
|---|---|
| UI (DispatcherQueue) | XAML, viewmodels, command dispatch |
| Capture | Pulls frames from Windows.Graphics.Capture's `FrameArrived` (called on a dedicated WinRT thread); copies to frame ring |
| Cursor sampler | High-rate (240Hz) polling of `GetCursorInfo` plus `WM_INPUT` raw input |
| Audio | Two WASAPI event-driven threads (system + mic) feeding a mixer queue |
| Render (preview) | Composition pump, vsync-driven via DXGI flip-model |
| Render (export) | Off-thread, frame-by-frame, decoupled from realtime; fed by the same Composer |
| Autosave | Timer-driven, debounced (write 1.5s after last project mutation) |

Cross-thread state moves through bounded channels (`System.Threading.Channels`) and immutable snapshots. There are no global locks; the project model is mutated only on the UI thread and snapshotted for the renderer.

## Key interfaces (verbatim from `Lumencast.Core`)

See the source for canonical definitions. Excerpt:

- `IClock` — abstracts time so scene analysis is unit-testable.
- `IScreenCapture` — start/stop a capture target, emit `FrameReady` events with a GPU texture handle and a presentation timestamp.
- `ICursorCapture` — emits `CursorSample(timestampUs, x, y, buttons, screenId)`.
- `IKeyboardEventCapture` — emits `KeyEvent(timestampUs, vk, modifiers, down)`.
- `IAudioCapture` — async stream of `AudioBlock(timestampUs, pcm, format)`.
- `IZoomKeyframeGenerator` — pure function from `(cursor samples, click events, focus events)` to `IReadOnlyList<CameraKeyframe>`.
- `IRenderer` — given a `ProjectModel` snapshot and a target time, produces a composited frame into a caller-supplied D3D11 texture.
- `IVideoEncoder` — push BGRA/NV12 frames + audio blocks; emit a finalised file.

## Project file format

`*.lcproj` is a directory:

```
my-recording.lcproj/
  project.json          — versioned root document
  capture.mp4           — intermediate video stream
  cursor.bin            — packed cursor samples (Δ-encoded, little-endian)
  audio_system.wav      — system loopback (or .opus for v1)
  audio_mic.wav         — microphone (optional)
  keystrokes.json       — captured key events (if user opted in)
  webcam.mp4            — webcam track (optional)
  thumbnails/           — preview tiles, 256px wide, every 1.0s
  autosave/             — rolling autosave snapshots
```

`project.json` is versioned (`"version": 1`) and forwards-compatible. Unknown fields are preserved across load/save (used as a contract for plugin extensions later).

## Smart-zoom algorithm (overview)

Detailed in code (`Lumencast.SceneAnalysis.ZoomKeyframeGenerator`). High-level:

1. **Filter cursor samples** through a One-Euro filter — adaptive low-pass that has low lag during slow motion and is responsive during fast motion.
2. **Detect attention events**:
   - *Click* — left/right mouse down → high attention spike at the cursor location.
   - *Dwell* — cursor stationary (< `dwellRadius` px) for ≥ `dwellMs` → moderate attention.
   - *Focus change* — active window changed → attention spike at the new window's centre.
3. **Score time-windows** with a decaying attention field; the field has a spatial Gaussian kernel and temporal exponential decay.
4. **Segment into zoom intervals** — local maxima of the field above a threshold become candidate zoom anchors. Adjacent anchors with overlapping support merge.
5. **Generate keyframes** — for each interval: ease-in to a target `(centre, scale)`, hold, ease-out to identity. Easing chosen per-transition based on incoming/outgoing velocity (use `EaseOutCubic` after fast cursor motion, `EaseInOutCubic` for cold start).
6. **Apply safe-margin clamp** — never pan the target so the cursor sits within `safeMarginPct` of the framed edge. Clamp scale to `[1.0, maxZoom]`.
7. **Smooth the keyframe track** — apply a second low-pass on the centre track to remove residual jitter from the segmentation step.

The algorithm is deterministic given the same input. It has knobs (`SmartZoomConfig`) exposed in the UI under "Auto-zoom strength."

## Cursor smoothing and rendering

Two distinct concerns:

1. **Smoothing input** — runs *before* the zoom generator so the camera doesn't chase hand jitter. One-Euro filter with `minCutoff = 1.0`, `beta = 0.007` by default.
2. **Smoothing the rendered cursor** — runs at *render time*, so the visible cursor glides between sample points. A small Catmull-Rom interpolation on the last four samples, evaluated at the current frame's timestamp.

The two stages use different parameters because their failure modes differ: smoothing-for-analysis must not lag, smoothing-for-render must not jitter.

## Click effect rendering

A click event triggers a 600ms animation: an expanding ring (0 → 60px) with opacity falling from 0.85 → 0, plus a 1.06× scale pulse on the cursor itself. Left and right clicks use different colours; drag (down + motion > threshold) suppresses the ring and instead emits a sub-pixel trail behind the cursor.

## Keyboard overlay

Captured `KeyEvent`s are normalised to display strings (`Ctrl+Shift+P`, `⌘` is *never* shown — Windows-native modifier symbols only: `Ctrl`, `Alt`, `Shift`, `Win`). Consecutive characters within 250ms collapse into a single chip (`hello`), modifier-led shortcuts always render as their own chip (`Ctrl+S`). Chips animate in from the bottom-right with a 120ms spring, hold for 1.6s after the last keystroke, fade out in 220ms.

## Error handling

- Capture device disappears mid-recording → recording is paused, project marked dirty, user notified, recording resumable when device returns.
- Audio device disappears mid-recording → audio track ends gracefully (silence padded to match video duration); recording continues.
- Encoder fails mid-export → export task marked failed in the queue, partial output deleted, original project untouched.
- App crash → autosave directory is checked on next launch; user prompted to resume.

## Extension points

- `IPostEffect` (planned) — third-party shader effects insertable in the Composer chain.
- `IExportPreset` — JSON-defined preset for codec/bitrate/dimensions; the built-in set is just a default preset list.
- Custom backgrounds — drop an image or a `.shader` file into `%LOCALAPPDATA%\Lumencast\Backgrounds`.
