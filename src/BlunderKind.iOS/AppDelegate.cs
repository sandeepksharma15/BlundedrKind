using System.Diagnostics;
using Avalonia;
using Avalonia.iOS;
using BlunderKind.Intelligence;
using BlunderKind.Persistence;
using BlunderKind.Rules;
using BlunderKind.UI;
using Foundation;
using UIKit;

namespace BlunderKind.iOS;

[Register("AppDelegate")]
public sealed partial class AppDelegate : AvaloniaAppDelegate<App>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        string support = NSSearchPath.GetDirectories(NSSearchPathDirectory.ApplicationSupportDirectory,
            NSSearchPathDomain.User, expandTilde: true)[0];
        SqliteChessGameStore store = new(Path.Combine(support, "BlunderKind", "chess-games.db"));
        return base.CustomizeAppBuilder(builder).AfterSetup(configured =>
        {
            App app = (App)configured.Instance!;
            IosGameplayAudio audio = new();
            app.ConfigureGame(() => new ChessGame(), ChessGame.LoadPosition, store,
                [LocalComputerOpponent.Create(() => new ChessGame(), ChessGame.LoadPosition)], playSound: audio.Play);
            NSNotificationCenter.DefaultCenter.AddObserver(UIApplication.DidBecomeActiveNotification, _ => app.ActivateGame());
            NSNotificationCenter.DefaultCenter.AddObserver(UIApplication.WillResignActiveNotification, _ =>
            {
                audio.Stop();
                SaveInBackground(app);
            });
        });
    }

    private static async void SaveInBackground(App app)
    {
        UIApplication application = UIApplication.SharedApplication;
        nint task = UIApplication.BackgroundTaskInvalid;
        task = application.BeginBackgroundTask("Save chess game", EndSave);
        try
        {
            await app.SuspendGameAsync();
        }
        catch (Exception error)
        {
            Trace.TraceError(error.ToString());
        }
        finally
        {
            EndSave();
        }

        void EndSave()
        {
            if (task == UIApplication.BackgroundTaskInvalid)
                return;

            application.EndBackgroundTask(task);
            task = UIApplication.BackgroundTaskInvalid;
        }
    }
}
