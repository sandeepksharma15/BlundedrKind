using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace BlunderKind.Android;

[Activity(
    Label = "BlunderKind",
    Theme = "@style/Theme.AppCompat.DayNight.NoActionBar",
    MainLauncher = true,
    Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
