using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class IntroductionView : ScrollViewer
{
    public IntroductionView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}