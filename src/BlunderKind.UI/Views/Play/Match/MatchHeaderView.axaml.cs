using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class MatchHeaderView : Border
{
    public MatchHeaderView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(Border);
}