using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class HomeHubView : ScrollViewer
{
    public HomeHubView()
    {
        InitializeComponent();
        HomeVersion.Text = $"v{typeof(HomeHubView).Assembly.GetName().Version?.ToString(3)}";
    }

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}