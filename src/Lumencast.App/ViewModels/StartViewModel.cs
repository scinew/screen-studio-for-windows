using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Lumencast.App.ViewModels;

public sealed record RecentProjectItem(string Name, string ProjectDirectory, DateTimeOffset ModifiedAt)
{
    public string DisplayTime => ModifiedAt.ToLocalTime().ToString("g");
}

public sealed partial class StartViewModel : ObservableObject
{
    public ObservableCollection<RecentProjectItem> RecentProjects { get; } = new();

    public StartViewModel()
    {
        // TODO: discover recent projects from %LOCALAPPDATA%\Lumencast\recents.json.
    }
}
