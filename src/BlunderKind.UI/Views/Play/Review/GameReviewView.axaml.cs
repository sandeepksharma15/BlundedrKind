using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class GameReviewView : ScrollViewer
{
    public GameReviewView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}