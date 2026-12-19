using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class MatchBoardView : ScrollViewer
{
    public MatchBoardView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}