using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using BlunderKind.Application;
using BlunderKind.Engine;
using BlunderKind.Persistence;
using BlunderKind.Rules;
using BlunderKind.UI;

namespace BlunderKind.Android;

[Application]
public sealed class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(nint handle, JniHandleOwnership transfer)
        : base(handle, transfer)
    {
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        string path = Path.Combine(ApplicationInfo?.NativeLibraryDir ?? string.Empty, "libstockfish.so");
        ComputerEngine[] engines = File.Exists(path)
            ? [new(ComputerEngine.StockfishId, "Stockfish",
                (moves, cancellationToken) => StockfishOpponent.FindMoveAsync(path, moves, cancellationToken))]
            : [];
        string root = FilesDir?.AbsolutePath ?? throw new InvalidOperationException("Android storage is unavailable.");
        SqliteChessGameStore store = new(Path.Combine(root, "chess-games.db"));
        return base.CustomizeAppBuilder(builder)
            .AfterSetup(configured => ((App)configured.Instance!).ConfigureGame(() => new ChessGame(), store, engines));
    }
}
