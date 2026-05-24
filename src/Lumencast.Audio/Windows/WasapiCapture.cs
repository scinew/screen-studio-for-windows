using System.Runtime.Versioning;
using Lumencast.Core.Time;

namespace Lumencast.Audio.Windows;

/// <summary>
/// Production audio capture using WASAPI for both system loopback and microphone, mixed and
/// re-sampled to a common target format. Uses NAudio's WasapiLoopbackCapture and WasapiCapture
/// (already referenced in the csproj) for the low-level event-driven streams.
///
/// Skeleton: the start/stop lifecycle and event surface match the contract above; the resampler
/// and clock-alignment regression (see DESIGN R3) will live in <c>MixerAligner.cs</c> alongside
/// the encoder, since the regression must be aware of the video master clock.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class WasapiCapture : IAudioCapture
{
    private readonly IClock _clock;
    private bool _running;

    public WasapiCapture(IClock clock) => _clock = clock;

    public event Action<AudioBlock>? BlockArrived;
    public event Action<Exception>? Failed;
    public bool IsRunning => _running;

    public Task StartAsync(AudioCaptureOptions options, CancellationToken ct = default)
    {
        // TODO: For system loopback — instantiate NAudio.CoreAudioApi.WasapiLoopbackCapture
        // and convert each DataAvailable to an AudioBlock. PresentationTime should come from
        // the IAudioClock.GetPosition tied to the QPC reported by GetPosition2 if available.
        //
        // TODO: For microphone — WasapiCapture(<device>). Default to the system communications
        // default device, but allow override by id from AudioCaptureOptions.MicrophoneDeviceId.
        //
        // TODO: Resample each stream to (TargetSampleRate, TargetChannels) via NAudio's
        // MediaFoundationResampler when source format differs.
        //
        // TODO: Surface device-disappearance events as Failed events; the upper layer pads
        // silence to keep video/audio aligned during the gap.
        _running = true;
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        _running = false;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _running = false;
        return ValueTask.CompletedTask;
    }
}
