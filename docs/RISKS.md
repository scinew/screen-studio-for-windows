# Lumencast — Risks and mitigations

| # | Risk | Severity | Likelihood | Mitigation |
|---|---|---|---|---|
| R1 | **Windows.Graphics.Capture cannot capture certain windows** (DRM, elevated, virtualised) and we get black frames. | High | Medium | Detect early via the `IsBorderRequired` capability + a frame-content probe on the first 5 frames; if all-black, surface a clear warning and offer fallback to full-screen capture. |
| R2 | **Multi-GPU laptops** (Intel iGPU + NVIDIA dGPU): capture surface produced on one adapter, encoder on the other → cross-adapter copy stalls the pipeline. | High | High | Detect the capture surface's adapter LUID from DXGI; create our D3D11 device and encoder on the same adapter. If user explicitly chooses a different encoder target, route through a staging texture and warn about perf. |
| R3 | **WASAPI loopback drift vs. capture clock**: audio and video clocks diverge over long recordings. | Medium | High | Stamp every audio block with QPC + WASAPI position. At export, treat video QPC as the master clock and resample audio with a long-window linear regression on the (QPC, position) pairs to derive the actual audio sample rate. |
| R4 | **Smart zoom feels "wrong" on common workflows**, e.g. side-to-side text editing. | High | High | Ship a manual override from MVP+1 (single zoom keyframe edit) so users have a fallback even before the algorithm is perfect. Run an internal evaluation set of 20 recordings before each release; gate on the "16/20 acceptable" bar. |
| R5 | **Cursor jitter from Windows precision settings** ("Enhance pointer precision" mouse accel) feeds garbage to the smoother. | Medium | Medium | Capture raw input deltas via `WM_INPUT` in parallel with `GetCursorInfo` and prefer raw deltas integrated against the absolute position for the analysis path. |
| R6 | **Media Foundation hardware encoder selection is fiddly**: NVENC requires `D3D11_VIDEO_DEVICE`, AMF requires AMD-specific GUID, QSV is silently disabled if the user is logged in via a remote session. | High | High | Wrap the selection logic behind a small `EncoderProbe` that, at first launch, attempts to encode 1 second of synthetic frames with each backend and caches the working one per machine. |
| R7 | **Project file corruption** under crash mid-write. | High | Low | Atomic save via temp-file + `MoveFileEx(REPLACE_EXISTING)`. Rolling autosave keeps the last N snapshots in `.lcproj/autosave/`. |
| R8 | **GPU memory leak across export jobs** — typical with long-lived `ID3D11Device` plus per-frame texture allocations. | High | Medium | Pool intermediate textures by `(format, size)`. Recycle the encoder's input texture instead of allocating per-frame. Add an opt-in `--diag-gpu` flag that logs `IDXGIDebug` live-object counts at frame N. |
| R9 | **Long recordings produce huge intermediate files** — uncompressed 1080p60 YUV is ~370MB/min. | Medium | High | Default the intermediate to H.264 CRF 18 (visually lossless) via hardware encoder; estimated 60–80MB/min. Document this clearly and let power users opt in to a true-lossless intermediate. |
| R10 | **WinUI 3 maturity issues** — known input glitches, ARM64 quirks. | Medium | Medium | Pin Windows App SDK to a known-good version (1.5.x). Run a smoke-test matrix on every PR. Keep the UI surface small and conventional so we don't depend on bleeding-edge XAML features. |
| R11 | **Brand/IP concerns** — accidental similarity to Screen Studio. | Medium | Low | Independent design review before v1; explicit checklist (no shared assets, fonts, layouts, naming, icon shapes). Brand and visual identity finalised in v1, with a documented design language. |
| R12 | **HDR capture path** for users on HDR displays produces blown-out or banded output. | Medium | Medium | Detect HDR via `IDXGIOutput6::GetDesc1` colour-space; tone-map to SDR Rec.709 at the Composer stage. Make HDR-preserving export an explicit v1 feature, not a default. |
| R13 | **Cursor sprite licensing** — using Windows system cursor PNG may be ambiguous. | Low | Medium | Use our own cursor sprite (designed in-house) by default. Provide a "system cursor" option that captures the live cursor texture from the OS at recording time. |
| R14 | **Antivirus false positives** on global keyboard hook. | Medium | Medium | Sign all binaries with an EV cert pre-v1; document the hook usage in the privacy policy; gate keystroke capture behind a one-time explicit consent dialog. |
| R15 | **Performance regression on integrated GPUs** — render passes (shadow, blur) too heavy. | Medium | Medium | Per-feature GPU budgets enforced in render code; auto-degrade shadow/blur quality when frame time exceeds budget. Visible in a developer overlay. |

## How risks map to milestones

- MVP must mitigate R1, R2, R3, R6, R7 (otherwise the basic loop is broken).
- Beta adds R4, R5, R8, R10, R14 (broader user contact).
- v1 closes R9, R11, R12, R13, R15 (polish and shipping).
