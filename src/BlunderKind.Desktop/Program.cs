using Avalonia;
using BlunderKind.Engine;
using BlunderKind.UI;

namespace BlunderKind.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--stockfish-smoke")
            return RunStockfishSmoke(args);

        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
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
