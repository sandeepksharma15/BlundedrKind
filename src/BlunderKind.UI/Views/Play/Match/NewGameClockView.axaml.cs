using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class NewGameClockView : StackPanel
{
    public NewGameClockView()
    {
        InitializeComponent();
        Bonus.ItemsSource = new[] { Translate("None"), Translate("FischerIncrement"), Translate("Delay") };
        Bonus.SelectionChanged += (_, _) => BonusAmount.IsVisible = Bonus.SelectedIndex > 0;
    }

    protected override Type StyleKeyOverride => typeof(StackPanel);

    internal bool IsDropDownOpen => Bonus.IsDropDownOpen;

    internal void SetAutomationIds(string prefix)
    {
        AutomationProperties.SetAutomationId(Minutes, $"{prefix}custom-minutes");
        AutomationProperties.SetAutomationId(Seconds, $"{prefix}custom-seconds");
        AutomationProperties.SetAutomationId(Bonus, $"{prefix}bonus-type");
        AutomationProperties.SetAutomationId(BonusSeconds, $"{prefix}bonus-seconds");
    }

    internal void Load(CustomClockSettings clock)
    {
        Minutes.Text = (clock.InitialSeconds / 60).ToString(CultureInfo.InvariantCulture);
        Seconds.Text = (clock.InitialSeconds % 60).ToString(CultureInfo.InvariantCulture);
        Bonus.SelectedIndex = clock.IncrementSeconds > 0 ? 1 : clock.DelaySeconds > 0 ? 2 : 0;
        BonusSeconds.Text = Math.Max(clock.IncrementSeconds, clock.DelaySeconds).ToString(CultureInfo.InvariantCulture);
    }

    internal bool TryRead([NotNullWhen(true)] out CustomClockSettings? clock, out string? error)
    {
        clock = null;
        if (!TryReadNumber(Minutes.Text, CustomClockSettings.MaximumMinutes, out int minutes)
            || !TryReadNumber(Seconds.Text, 59, out int seconds)
            || minutes * 60 + seconds is < 1 or > CustomClockSettings.MaximumMinutes * 60)
        {
            error = Translate("SetABaseTimeBetween1SecondAnd180Minutes");
            return false;
        }

        int extra = 0;
        if (Bonus.SelectedIndex > 0 && !TryReadNumber(BonusSeconds.Text, CustomClockSettings.MaximumBonusSeconds, out extra))
        {
            error = Translate("Enter0To120SecondsOfExtraTime");
            return false;
        }

        clock = new(minutes * 60 + seconds, Bonus.SelectedIndex == 1 ? extra : 0, Bonus.SelectedIndex == 2 ? extra : 0);
        error = null;
        return true;
    }

    internal static bool TryReadNumber(string? text, int maximum, out int value)
        => int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= maximum;
}
