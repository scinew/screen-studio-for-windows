using Microsoft.UI.Xaml.Controls;
using Lumencast.App.ViewModels;

namespace Lumencast.App.Views;

public sealed partial class StartView : Page
{
    public StartViewModel ViewModel { get; }

    public StartView()
    {
        InitializeComponent();
        ViewModel = (StartViewModel)App.Services.GetService(typeof(StartViewModel))!;
        RecentList.ItemsSource = ViewModel.RecentProjects;
    }

    private void OnNewRecording(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        Frame.Navigate(typeof(RecordingView));
    }

    private void OnOpenProject(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        // TODO: open file picker for .lcproj/project.json
    }

    private void OnRecentClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is RecentProjectItem item)
        {
            Frame.Navigate(typeof(EditorView), item.ProjectDirectory);
        }
    }
}
