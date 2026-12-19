using Avalonia.Controls;

namespace BlunderKind.UI;

public sealed partial class ProfileOptionsView : StackPanel
{
    public ProfileOptionsView() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(StackPanel);
}