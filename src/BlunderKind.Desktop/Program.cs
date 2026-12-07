using Avalonia;
using BlunderKind.Application;
using BlunderKind.Engine;
using BlunderKind.Rules;
using BlunderKind.UI;

namespace BlunderKind.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--rules-smoke"])
            return RunRulesSmoke();

        if (args.Length > 0 && args[0] == "--stockfish-smoke")
            return RunStockfishSmoke(args);

        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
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
