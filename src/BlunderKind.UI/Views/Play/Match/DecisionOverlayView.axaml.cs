using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class DecisionOverlayView : Grid
{
    public DecisionOverlayView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(Grid);
}