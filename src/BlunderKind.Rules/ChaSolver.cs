using System.Runtime.InteropServices;
using BlunderKind.Domain;

namespace BlunderKind.Rules;

internal static partial class ChaSolver
{
    private static volatile bool _unavailable;

    public static bool ProvesUnwinnable(string fen, ChessColor color)
    {
        if (_unavailable)
            return false;

        try
        {
            return IsUnwinnable(fen, color == ChessColor.White ? 0 : 1) == 1;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            _unavailable = true;
            return false;
        }
    }

    [LibraryImport("blunderkind_cha", EntryPoint = "blunderkind_is_unwinnable", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int IsUnwinnable(string fen, int color);
}
