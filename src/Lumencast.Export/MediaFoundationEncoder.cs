using System.Runtime.Versioning;
using Lumencast.Core.Time;

namespace Lumencast.Export;

/// <summary>
/// Media Foundation SinkWriter-based encoder. Selects a hardware MFT (NVENC / AMF / QSV) when
/// available, falls back to software H.264. The encoder accepts BGRA D3D11 textures directly via
/// IMFDXGIBuffer; no CPU readback is performed on the happy path.
///
/// Skeleton: see <see cref="EncoderProbe"/> for the hardware-selection logic that lives outside
/// the per-job encoder.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class MediaFoundationEncoder : IVideoEncoder
{
    private EncoderSettings? _settings;

    public Task BeginAsync(EncoderSettings settings, CancellationToken ct = default)
    {
        _settings = settings;
        // TODO: Configure MFStartup(MFSTARTUP_FULL).
        // TODO: Create attributes: MF_SINK_WRITER_DISABLE_THROTTLING, MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS,
        //       set MF_SINK_WRITER_D3D_MANAGER to a shared D3D11 device.
        // TODO: Create SinkWriter with the chosen output path.
        // TODO: Configure video output type:
        //         - SubType: MFVideoFormat_H264 or MFVideoFormat_HEVC
        //         - Bitrate: settings.VideoBitrateKbps * 1000
        //         - FrameRate: settings.Fps / 1
        //         - InterlaceMode: Progressive
        //         - Profile: H264 High / HEVC Main
        // TODO: Configure video input type: MFVideoFormat_NV12 (encoder takes care of BGRA→NV12
        //         conversion when MFT supports it).
        // TODO: Configure audio output: MFAudioFormat_AAC at AudioBitrateKbps, AudioSampleRate, AudioChannels.
        // TODO: Configure audio input: PCM 16-bit at the same rate/channels.
        // TODO: BeginWriting().
        return Task.CompletedTask;
    }

    public Task PushVideoFrameAsync(nint d3d11Texture, Timestamp presentationTime, CancellationToken ct = default)
    {
        // TODO: Wrap the D3D11 texture in MFCreateVideoSampleFromSurface(IMFDXGIBuffer).
        // TODO: SetSampleTime to presentationTime (in 100-ns units).
        // TODO: SetSampleDuration to 10_000_000 / fps.
        // TODO: SinkWriter.WriteSample(videoStreamIndex, sample).
        return Task.CompletedTask;
    }

    public Task PushAudioAsync(ReadOnlyMemory<byte> pcm, Timestamp presentationTime, CancellationToken ct = default)
    {
        // TODO: MFCreateMemoryBuffer(pcm.Length), copy pcm into it.
        // TODO: MFCreateSample, AddBuffer, SetSampleTime, SetSampleDuration.
        // TODO: SinkWriter.WriteSample(audioStreamIndex, sample).
        return Task.CompletedTask;
    }

    public Task FinaliseAsync(CancellationToken ct = default)
    {
        // TODO: SinkWriter.Finalize(). Dispose. MFShutdown().
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
