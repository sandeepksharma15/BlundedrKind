using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class SettingsView : ScrollViewer
{
    public SettingsView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}