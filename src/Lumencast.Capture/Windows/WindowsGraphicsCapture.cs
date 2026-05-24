using System.Runtime.Versioning;
using Lumencast.Core.Geometry;

namespace Lumencast.Capture.Windows;

/// <summary>
/// Production capture implementation using Windows.Graphics.Capture.
///
/// Skeleton: the interop surface is sketched below. To wire up:
///
///   1. Add a reference to the CsWinRT-projected Windows SDK; the relevant types are
///      Windows.Graphics.Capture.GraphicsCaptureItem, Direct3D11CaptureFramePool,
///      GraphicsCaptureSession, and Windows.Graphics.DirectX.Direct3D11.IDirect3DDevice.
///
///   2. Create an IDirect3DDevice from a D3D11 device chosen via DXGI adapter selection
///      (LUID of the capture surface's adapter — see RISKS R2 for the cross-adapter caveat).
///
///   3. For a Monitor capture: GraphicsCaptureItem.CreateFromMonitor(HMONITOR). For a Window:
///      CreateFromWindow(HWND). For a Region: capture the bounding monitor and crop in the
///      Composer (Windows.Graphics.Capture has no native region capture).
///
///   4. Create the frame pool with PixelFormat.B8G8R8A8UIntNormalized and a buffer count of 2.
///      Subscribe to FrameArrived; in the handler, call TryGetNextFrame and wrap the D3D surface
///      in a CapturedFrame that exposes a shared handle.
///
///   5. Apply DPI-aware coordinate transforms before publishing frames downstream.
///
/// The reason the implementation is a skeleton in this commit is that the WinRT capture flow is
/// long and tightly coupled to the host XAML island's CoreWindow; we want the contract published
/// to other modules before the wiring lands.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class WindowsGraphicsCapture : IScreenCapture
{
    private bool _active;

    public event Action<ICapturedFrame>? FrameArrived;
    public event Action<Exception>? CaptureFailed;

    public bool IsActive => _active;

    public Task StartAsync(CaptureSource source, CancellationToken ct = default)
    {
        // TODO: Build GraphicsCaptureItem from source.Handle (HMONITOR/HWND) or fall back to
        // monitor-of-region for CaptureSourceKind.Region.
        // TODO: Acquire IDirect3DDevice for the same adapter as the capture surface.
        // TODO: Create Direct3D11CaptureFramePool; subscribe to FrameArrived.
        // TODO: Start GraphicsCaptureSession; set IsCursorCaptureEnabled = false (we render the
        // cursor ourselves so we can smooth and stylise it).
        _active = true;
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        // TODO: Stop session, dispose frame pool, release device.
        _active = false;
        return Task.CompletedTask;
    }

    public Task PauseAsync()
    {
        // TODO: Detach from the frame pool but keep the session alive to minimise resume latency.
        _active = false;
        return Task.CompletedTask;
    }

    public Task ResumeAsync()
    {
        _active = true;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _active = false;
        return ValueTask.CompletedTask;
    }
}
