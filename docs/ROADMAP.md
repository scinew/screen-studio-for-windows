# Lumencast — Roadmap

Three milestones: MVP, Beta, v1. Each milestone closes only when its acceptance bar is met.

## MVP (target: 6–8 weeks of focused work)

Goal: a developer can record their screen, get a recognisably "polished" output, and export to MP4.

In scope:

- Capture: full-screen and single-window via Windows.Graphics.Capture; 1080p30/60.
- Cursor metadata capture (240Hz polling), screen-space coordinates.
- Audio: WASAPI loopback (system) + default microphone. Mixed into a single MP4 audio track at export.
- Smart-zoom v0: cursor-click + dwell-driven, single zoom anchor at a time, fixed easing curve.
- Cursor smoothing: One-Euro filter applied at render.
- Click effect: ring + cursor pulse, default colour.
- Composer: base layer + cursor overlay + click overlay + padding + rounded corners + solid background.
- Aspect ratios: 16:9 only.
- Export: Media Foundation, H.264, single quality preset ("Standard"), hardware-encoder-if-available with software fallback.
- UI: Start screen, recording toolbar (floating, non-modal), basic Editor view with timeline scrubber, Export dialog.
- Hotkeys: start/stop, pause, cancel.
- Autosave: every 1.5s after change.

Out of scope:

- Webcam, keyboard overlay, gradient/blur backgrounds, multi-keyframe manual editing, 4K, region capture, ARM64 testing.

MVP acceptance:

1. 3-minute 1080p60 recording captures without freezes on an Intel 12th-gen integrated GPU machine.
2. Smart zoom triggers at least once on a recording that contains 5 clicks within 90s.
3. Exported MP4 plays in VLC and Windows Media Player without warnings.
4. Project autosave survives killing the app via Task Manager.

## Beta (target: +6 weeks)

Goal: the app is good enough for friendly external testers to use for real work.

Adds:

- Region capture.
- Multi-monitor selection.
- Webcam layer (rectangular or circular, position presets, basic shadow).
- Keyboard overlay (with opt-in privacy gate).
- Smart-zoom v1: focus-change triggers, follow-lag, dead-zone, configurable strength.
- Manual keyframe editing in the timeline (add/move/delete a single zoom keyframe; rest still auto-generated).
- Backgrounds: gradient, blur, user-image.
- Aspect ratios: 9:16, 1:1, 4:5, custom.
- Quality presets: Draft, Standard, High, Ultra.
- 1440p and 4K capture (where hardware supports).
- Pause / resume during recording.
- Crash handler with autosave restore prompt.
- Telemetry framework (opt-in, off by default), only crash dumps.

Beta acceptance:

1. 30 external testers run the app for at least one real recording each; ≤10% report a blocker.
2. Smart-zoom user-rated quality ≥ 7/10 (on 1–10) on a survey of 30 recordings.
3. Export queue can run 5 jobs sequentially without leaking GPU memory (measured: GPU process memory stable ±50MB).

## v1 (target: +6 weeks)

Goal: production release.

Adds:

- Final visual identity (icons, themes, sound design).
- ARM64 build validated on Surface Pro X-class hardware.
- HDR-aware capture path (tone-mapped for SDR export).
- H.265/HEVC export option.
- Smart-zoom v2: per-segment user override, "manual mode" hard switch.
- Click animation styles (3 presets: subtle, default, expressive) + per-button colours.
- Webcam: chroma-key removal, background blur (using Windows ML / direct DXIE).
- Keyboard overlay styles, position picker, opt-out per-app.
- Project export bundle (`.lcproj.zip`) and re-import.
- Localisation framework (English at launch; ru, es, de, ja prepared for v1.1).
- Update channel (MSIX-store + sideload-friendly signed installer).
- Public website + first-run telemetry consent.

v1 acceptance: see `DESIGN.md` §5.

## Post-v1 (directional)

- Mac and Linux capture engines (re-using `Core` and `SceneAnalysis`).
- Cloud sync (opt-in, end-to-end encrypted) for project sharing.
- Browser-based preview/share viewer.
- Plugin marketplace for backgrounds and post-effects.
- Auto-generated chapter markers from focus changes and dwell.
- Speech-to-text caption track (local, Whisper-class model).
