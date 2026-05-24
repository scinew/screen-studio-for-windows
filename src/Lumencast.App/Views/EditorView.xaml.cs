using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Lumencast.App.ViewModels;

namespace Lumencast.App.Views;

public sealed partial class EditorView : Page
{
    public EditorViewModel ViewModel { get; }

    public EditorView()
    {
        InitializeComponent();
        ViewModel = (EditorViewModel)App.Services.GetService(typeof(EditorViewModel))!;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        if (e.Parameter is string projectDir)
        {
            ViewModel.LoadProject(projectDir);
            ViewModel.AttachPreview(PreviewPanel);
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.DetachPreview();
    }

    private void OnZoomStrengthChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => ViewModel.SetZoomStrength(e.NewValue);

    private void OnPaddingChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => ViewModel.SetPadding(e.NewValue);

    private void OnCornerChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => ViewModel.SetCornerRadius(e.NewValue);

    private void OnShowCursorToggled(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        => ViewModel.SetShowCursor(ShowCursor.IsOn);

    private void OnShowClicksToggled(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        => ViewModel.SetShowClicks(ShowClicks.IsOn);

    private void OnPlayPause(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        ViewModel.TogglePlayback();
        PlayIcon.Glyph = ViewModel.IsPlaying ? "" : "";
    }

    private void OnUndo(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) => ViewModel.Undo();
    private void OnRedo(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) => ViewModel.Redo();

    private async void OnExport(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        await ViewModel.ExportAsync();
    }
}
