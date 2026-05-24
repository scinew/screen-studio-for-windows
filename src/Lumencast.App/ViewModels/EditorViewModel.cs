using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using Lumencast.Project;
using Lumencast.Project.Editing;
using Lumencast.Project.Model;

namespace Lumencast.App.ViewModels;

public sealed partial class EditorViewModel : ObservableObject
{
    private ProjectStore? _store;

    [ObservableProperty] private bool _isPlaying;

    public ProjectModel? Project => _store?.Project;

    public void LoadProject(string projectDirectory)
    {
        _store = ProjectStore.Load(projectDirectory);
    }

    public void AttachPreview(SwapChainPanel panel)
    {
        // TODO: hand the SwapChainPanel to the renderer so the preview composes into it. The
        // renderer creates an ID3D11Device + IDXGISwapChain1 on demand and assigns it to the
        // panel via ISwapChainPanelNative::SetSwapChain.
    }

    public void DetachPreview()
    {
        // TODO: pause render pump, release swap-chain reference from the panel.
    }

    public void SetZoomStrength(double v)
    {
        if (_store == null) return;
        var current = _store.Project.SmartZoom.Strength;
        _store.Execute(new SetCompositionFieldCommand<double>(
            "Auto-zoom strength",
            _ => current,
            (c, x) => _store.Project.SmartZoom.Strength = x,
            v));
    }

    public void SetPadding(double v) => UpdateComposition("Padding", c => c.PaddingPct, (c, x) => c.PaddingPct = x, v);
    public void SetCornerRadius(double v) => UpdateComposition("Corner radius", c => c.CornerRadiusPct, (c, x) => c.CornerRadiusPct = x, v);
    public void SetShowCursor(bool v) => UpdateComposition("Show cursor", c => c.ShowCursor, (c, x) => c.ShowCursor = x, v);
    public void SetShowClicks(bool v) => UpdateComposition("Click effects", c => c.ShowClickEffects, (c, x) => c.ShowClickEffects = x, v);

    private void UpdateComposition<T>(string field, Func<CompositionSettings, T> getter, Action<CompositionSettings, T> setter, T value)
    {
        if (_store == null) return;
        _store.Execute(new SetCompositionFieldCommand<T>(field, getter, setter, value));
    }

    public void TogglePlayback() => IsPlaying = !IsPlaying;
    public void Undo() => _store?.Undo();
    public void Redo() => _store?.Redo();

    public async Task ExportAsync()
    {
        if (_store == null) return;
        // TODO: open export dialog, build EncoderSettings, enqueue an ExportJob on the
        // ExportQueue and bind progress to a status row in the inspector.
        await Task.CompletedTask;
    }
}
