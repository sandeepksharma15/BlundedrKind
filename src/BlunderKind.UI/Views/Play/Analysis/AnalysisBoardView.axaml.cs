using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class AnalysisBoardView : ScrollViewer
{
    public AnalysisBoardView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}