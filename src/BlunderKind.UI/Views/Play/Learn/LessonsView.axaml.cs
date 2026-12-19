using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class LessonsView : ScrollViewer
{
    public LessonsView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ScrollViewer);
}