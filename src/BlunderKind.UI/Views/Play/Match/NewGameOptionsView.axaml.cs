using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class NewGameOptionsView : StackPanel
{
    public NewGameOptionsView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(StackPanel);
}