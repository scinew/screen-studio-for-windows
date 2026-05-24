using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;

namespace Lumencast.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = "Lumencast";
        ExtendsContentIntoTitleBar = true;
        SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
        ContentFrame.Navigate(typeof(Views.StartView));
    }
}
