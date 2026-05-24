using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Lumencast.App.Services;
using Lumencast.Capture;

namespace Lumencast.App.ViewModels;

public sealed record CaptureSourceItem(CaptureSourceKind Kind, nint Handle, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed partial class RecordingViewModel : ObservableObject
{
    private readonly RecorderCoordinator _coordinator;

    public ObservableCollection<CaptureSourceItem> AvailableSources { get; } = new();

    [ObservableProperty]
    private CaptureSourceItem? _selectedSource;

    public RecordingViewModel(RecorderCoordinator coordinator)
    {
        _coordinator = coordinator;
        EnumerateSources();
    }

    private void EnumerateSources()
    {
        // TODO: enumerate via EnumDisplayMonitors + EnumWindows. For now, add a single placeholder
        // so the UI shows something during dev.
        AvailableSources.Add(new CaptureSourceItem(CaptureSourceKind.Monitor, 0, "Primary display"));
    }

    public Task<string?> StartRecordingAsync(bool systemAudio, bool mic, int fps)
    {
        if (SelectedSource == null) return Task.FromResult<string?>(null);
        return _coordinator.StartRecordingAsync(SelectedSource, systemAudio, mic, fps);
    }
}
