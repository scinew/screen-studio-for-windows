using Lumencast.Core.Geometry;
using Lumencast.Core.Time;

namespace Lumencast.Capture;

public enum CaptureSourceKind { Monitor, Window, Region }

public sealed record CaptureSource(
    CaptureSourceKind Kind,
    nint Handle,          // HMONITOR or HWND, ignored for Region
    Rect? Region,
    int RequestedFps,
    string DisplayName)
{
    public static CaptureSource Monitor(nint hmonitor, int fps, string name) =>
        new(CaptureSourceKind.Monitor, hmonitor, null, fps, name);

    public static CaptureSource Window(nint hwnd, int fps, string name) =>
        new(CaptureSourceKind.Window, hwnd, null, fps, name);

    public static CaptureSource Region(Rect region, int fps, string name) =>
        new(CaptureSourceKind.Region, 0, region, fps, name);
}

/// <summary>
/// Captured frame metadata. The actual GPU surface lives in a Direct3D11 texture exposed through
/// <see cref="GetSharedHandle"/>; consumers (preview and intermediate writer) open the shared
/// handle on their own device to avoid CPU-side copies.
/// </summary>
public interface ICapturedFrame : IDisposable
{
    Timestamp PresentationTime { get; }
    int Width { get; }
    int Height { get; }
    nint GetSharedHandle();
}

public interface IScreenCapture : IAsyncDisposable
{
    event Action<ICapturedFrame>? FrameArrived;
    event Action<Exception>? CaptureFailed;

    Task StartAsync(CaptureSource source, CancellationToken ct = default);
    Task StopAsync();
    Task PauseAsync();
    Task ResumeAsync();
    bool IsActive { get; }
}
