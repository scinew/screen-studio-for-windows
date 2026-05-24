using Lumencast.Core.Time;

namespace Lumencast.Export;

public enum VideoCodec { H264, H265 }

public sealed record EncoderSettings(
    int Width,
    int Height,
    int Fps,
    VideoCodec Codec,
    int VideoBitrateKbps,
    int AudioBitrateKbps,
    int AudioSampleRate,
    int AudioChannels,
    string OutputPath);

public interface IVideoEncoder : IAsyncDisposable
{
    Task BeginAsync(EncoderSettings settings, CancellationToken ct = default);
    Task PushVideoFrameAsync(nint d3d11Texture, Timestamp presentationTime, CancellationToken ct = default);
    Task PushAudioAsync(ReadOnlyMemory<byte> pcm, Timestamp presentationTime, CancellationToken ct = default);
    Task FinaliseAsync(CancellationToken ct = default);
}
