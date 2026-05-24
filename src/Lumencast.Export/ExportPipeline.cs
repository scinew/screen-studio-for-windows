using System.Runtime.Versioning;
using Lumencast.Core.Time;
using Lumencast.Render;

namespace Lumencast.Export;

/// <summary>
/// The default per-job export pipeline. Walks the project timeline frame-by-frame, asks the
/// renderer for each composed frame, and pushes the result into the encoder. Audio is mixed and
/// pushed in parallel using a producer/consumer channel.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class ExportPipeline : IExportPipeline
{
    private readonly ExportJob _job;
    private readonly IRenderer _renderer;
    private readonly IVideoEncoder _encoder;

    public ExportPipeline(ExportJob job, IRenderer renderer, IVideoEncoder encoder)
    {
        _job = job;
        _renderer = renderer;
        _encoder = encoder;
    }

    public async Task RunAsync(IProgress<double> progress, CancellationToken ct)
    {
        await _renderer.PrepareAsync(_job.Project, ct).ConfigureAwait(false);
        await _encoder.BeginAsync(_job.Encoder, ct).ConfigureAwait(false);

        var totalSeconds = _job.Project.Capture.DurationSeconds;
        var fps = _job.Encoder.Fps;
        var totalFrames = (int)Math.Ceiling(totalSeconds * fps);
        if (totalFrames <= 0)
        {
            await _encoder.FinaliseAsync(ct).ConfigureAwait(false);
            progress.Report(1);
            return;
        }

        // Encoder owns a single reusable input texture of the correct size + format. The renderer
        // composes into this texture each iteration; we never allocate per-frame.
        // TODO: Acquire reusable texture from the encoder's D3D11 manager. For now, pass 0 to
        // keep the contract; the encoder skeleton will reject this until wired up.
        var target = new RenderTarget(_job.Encoder.Width, _job.Encoder.Height, D3D11Texture: 0);

        for (var f = 0; f < totalFrames; f++)
        {
            ct.ThrowIfCancellationRequested();
            var t = Timestamp.FromSeconds(f / (double)fps);
            await _renderer.RenderAsync(_job.Project, t, target, ct).ConfigureAwait(false);
            await _encoder.PushVideoFrameAsync(target.D3D11Texture, t, ct).ConfigureAwait(false);

            if ((f & 0x1F) == 0)
            {
                progress.Report(f / (double)totalFrames);
            }
        }

        // TODO: After the video loop, drain the audio mixer (system + mic, resampled and gained
        // per the project's AudioSettings) into the encoder via PushAudioAsync. The mixer reads
        // the WAV sidecars and produces interleaved PCM at the encoder's target rate.

        await _encoder.FinaliseAsync(ct).ConfigureAwait(false);
        progress.Report(1);
    }
}
