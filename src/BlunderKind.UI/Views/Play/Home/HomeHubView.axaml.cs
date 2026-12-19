using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class HomeHubView : ScrollViewer
{
    public HomeHubView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}