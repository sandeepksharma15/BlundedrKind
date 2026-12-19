using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class HomeDestinationView : ScrollViewer
{
    public HomeDestinationView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}