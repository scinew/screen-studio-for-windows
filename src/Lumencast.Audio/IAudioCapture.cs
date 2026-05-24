using Lumencast.Core.Time;

namespace Lumencast.Audio;

public enum AudioSource { SystemLoopback, Microphone }

public sealed record AudioFormat(int SampleRate, int Channels, int BitsPerSample);

public sealed record AudioBlock(
    Timestamp PresentationTime,
    AudioSource Source,
    ReadOnlyMemory<byte> PcmBytes,
    AudioFormat Format);

public interface IAudioCapture : IAsyncDisposable
{
    event Action<AudioBlock>? BlockArrived;
    event Action<Exception>? Failed;

    Task StartAsync(AudioCaptureOptions options, CancellationToken ct = default);
    Task StopAsync();
    bool IsRunning { get; }
}

public sealed record AudioCaptureOptions(
    bool CaptureSystem = true,
    bool CaptureMicrophone = false,
    string? MicrophoneDeviceId = null,
    int TargetSampleRate = 48000,
    int TargetChannels = 2);
