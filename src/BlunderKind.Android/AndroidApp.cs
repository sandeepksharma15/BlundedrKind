using Android.App;
using Android.Runtime;
using Avalonia.Android;
using BlunderKind.UI;

namespace BlunderKind.Android;

[Application]
public sealed class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(nint handle, JniHandleOwnership transfer)
        : base(handle, transfer)
    {
    }
}
