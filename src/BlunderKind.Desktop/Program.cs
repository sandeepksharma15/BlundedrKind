using System.Runtime.InteropServices;
using Avalonia;
using BlunderKind.Application;
using BlunderKind.Engine;
using BlunderKind.Persistence;
using BlunderKind.Rules;
using BlunderKind.UI;

namespace BlunderKind.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--adjudication-smoke"])
            return RunAdjudicationSmoke();

        if (args is ["--rules-smoke"])
            return RunRulesSmoke();

        if (args.Length > 0 && args[0] == "--stockfish-smoke")
            return RunStockfishSmoke(args);

        string? configuredStockfish = args is ["--stockfish", var executable] ? executable
            : Environment.GetEnvironmentVariable("BLUNDERKIND_STOCKFISH");
        string root = Environment.GetEnvironmentVariable("BLUNDERKIND_DATA_DIR")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlunderKind");
        StockfishInstaller installer = new(Path.Combine(root, "engines", "stockfish"));
        string stockfish = File.Exists(configuredStockfish) ? configuredStockfish
            : File.Exists(installer.ExecutablePath) ? installer.ExecutablePath
            : Path.Combine(AppContext.BaseDirectory, "stockfish.exe");
        LocalUciEngines localEngines = new(Path.Combine(root, "engines", "registered"));
        IReadOnlyList<ComputerEngine> engines = [.. localEngines.Read()
            .Concat(UciComputerEngines.Discover(stockfish, Path.Combine(AppContext.BaseDirectory, "berserk.exe")))
            .DistinctBy(engine => engine.Id)];
        SqliteChessGameStore store = new(Path.Combine(root, "chess-games.db"));
        Func<CancellationToken, Task<ComputerEngine>>? installStockfish =
            OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64 ? installer.InstallAsync : null;

        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .AfterSetup(builder => ((App)builder.Instance!).ConfigureGame(() => new ChessGame(), ChessGame.LoadPosition,
                store, engines, installStockfish, localEngines.RegisterAsync,
                OperatingSystem.IsWindows() ? WindowsGameplayAudio.Play : null))
            .StartWithClassicDesktopLifetime(args);
    }

    private static int RunAdjudicationSmoke()
    {
        try
        {
            Console.WriteLine($"PASS: {LocalChessGameSmoke.VerifyAdjudication(ChessGame.FromFen)}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static int RunRulesSmoke()
    {
        try
        {
            Console.WriteLine($"PASS: {LocalChessGameSmoke.Verify(new ChessGame())}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static int RunStockfishSmoke(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: --stockfish-smoke <path-to-stockfish>");
            return 2;
        }

        try
        {
            StockfishSmoke.VerifyAsync(args[1], Console.WriteLine).GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
