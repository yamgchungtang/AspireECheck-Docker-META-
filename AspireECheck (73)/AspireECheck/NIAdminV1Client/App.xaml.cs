using System.Windows;
using Telerik.Windows.Controls;

namespace NIAdminV1Client;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Telerik.UI.for.Wpf.NetCore (the "full suite" package currently referenced in
        // NIAdminV1Client.csproj) does NOT bundle an implicit default style the way the modular
        // "...for.Wpf.Xaml" packages do. Without explicitly setting a theme, RadGridView (and every
        // other Telerik control) has no visual template at all: it still binds data correctly
        // (ItemsSource/rows are populated) but renders as empty space - nothing is drawn. Setting
        // StyleManager.ApplicationTheme once here, before any window is created, applies a theme to
        // every Telerik control app-wide with no per-XAML resource merging required.
        StyleManager.ApplicationTheme = new Windows11Theme();

        base.OnStartup(e);
    }
}
