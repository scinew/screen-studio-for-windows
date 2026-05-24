using Microsoft.UI.Xaml.Controls;
using Lumencast.App.ViewModels;

namespace Lumencast.App.Views;

public sealed partial class RecordingView : Page
{
    public RecordingViewModel ViewModel { get; }

    public RecordingView()
    {
        InitializeComponent();
        ViewModel = (RecordingViewModel)App.Services.GetService(typeof(RecordingViewModel))!;
        SourceCombo.ItemsSource = ViewModel.AvailableSources;
    }

    private void OnSourceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SourceCombo.SelectedItem is CaptureSourceItem item)
        {
            ViewModel.SelectedSource = item;
        }
    }

    private async void OnStart(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var fps = FpsCombo.SelectedIndex == 0 ? 30 : 60;
        var projectDir = await ViewModel.StartRecordingAsync(SystemAudio.IsOn, MicAudio.IsOn, fps);
        if (projectDir != null)
        {
            Frame.Navigate(typeof(EditorView), projectDir);
        }
    }

    private void OnCancel(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        Frame.GoBack();
    }
}
