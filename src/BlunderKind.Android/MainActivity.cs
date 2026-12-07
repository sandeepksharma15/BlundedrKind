using Android.App;
using Android.Content.PM;
#if DEBUG || PACKAGING_DIAGNOSTICS
using Android.OS;
using Android.Util;
#endif
using Avalonia.Android;
using BlunderKind.UI;
#if DEBUG || PACKAGING_DIAGNOSTICS
using BlunderKind.Application;
using BlunderKind.Engine;
using BlunderKind.Rules;
#endif

namespace BlunderKind.Android;

[Activity(
    Label = "BlunderKind",
    Theme = "@style/Theme.AppCompat.DayNight.NoActionBar",
    MainLauncher = true,
    Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    protected override void OnResume()
    {
        base.OnResume();
        (global::Avalonia.Application.Current as App)?.ActivateGame();
    }

    protected override void OnPause()
    {
        if (global::Avalonia.Application.Current is App app)
            _ = app.SuspendGameAsync();

        base.OnPause();
    }

#if DEBUG || PACKAGING_DIAGNOSTICS
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (savedInstanceState is null && Intent?.GetBooleanExtra("adjudicationSmoke", false) == true)
            _ = Task.Run(RunAdjudicationSmoke);

        if (savedInstanceState is null && Intent?.GetBooleanExtra("rulesSmoke", false) == true)
            _ = Task.Run(RunRulesSmoke);

        if (savedInstanceState is null && Intent?.GetBooleanExtra("stockfishSmoke", false) == true)
        {
            string? nativeDirectory = ApplicationInfo?.NativeLibraryDir;
            _ = Task.Run(() => RunStockfishSmokeAsync(nativeDirectory));
        }
    }

    private static void RunAdjudicationSmoke()
    {
        const string tag = "BlunderKind.Adjudication";
        try
        {
            Log.Info(tag, $"PASS: {LocalChessGameSmoke.VerifyAdjudication(ChessGame.FromFen)}");
        }
        catch (Exception error)
        {
            Log.Error(tag, $"FAIL: {error}");
        }
    }

    private static void RunRulesSmoke()
    {
        const string tag = "BlunderKind.Rules";
        try
        {
            Log.Info(tag, $"PASS: {LocalChessGameSmoke.Verify(new ChessGame())}");
        }
        catch (Exception error)
        {
            Log.Error(tag, $"FAIL: {error}");
        }
    }

    private static async Task RunStockfishSmokeAsync(string? nativeDirectory)
    {
        const string tag = "BlunderKind.Stockfish";
        try
        {
            if (string.IsNullOrEmpty(nativeDirectory))
                throw new InvalidOperationException("Android did not provide a native library directory.");

            string enginePath = Path.Combine(nativeDirectory, "libstockfish.so");
            await StockfishSmoke.VerifyAsync(enginePath, line => Log.Info(tag, line));
        }
        catch (Exception error)
        {
            Log.Error(tag, $"FAIL: {error}");
        }
    }
#endif
}
