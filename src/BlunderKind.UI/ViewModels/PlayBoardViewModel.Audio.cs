using System.Diagnostics;
using BlunderKind.Domain;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    public bool SupportsGameplaySounds => _playSound is not null;

    public bool GameplaySoundsMuted => Appearance?.GameplaySoundsMuted == true;

    private string? OutcomeSound => _game.Outcome switch
    {
        { Reason: ChessEndReason.Checkmate } => "mate.wav",
        { Winner: null } => "draw.wav",
        _ => null
    };

    private void PlayMoveSound(ChessMove move, string notation)
    {
        string sound = OutcomeSound ?? (move.Uci.Length == 5 ? "promo.wav"
            : notation.StartsWith("O-O", StringComparison.Ordinal) ? "castle.wav"
            : notation.Contains('x') ? "capture.wav"
            : _game.IsInCheck ? "check.wav"
            : IsWhiteTurn ? "wmove.wav" : "bmove.wav");
        PlaySound(sound);
    }

    private void PlayOutcomeSound()
    {
        if (OutcomeSound is { } sound)
            PlaySound(sound);
    }

    private void PlaySound(string file)
    {
        if (_playSound is null || GameplaySoundsMuted)
            return;

        try
        {
            _playSound(file);
        }
        catch (Exception error)
        {
            Trace.TraceError(error.ToString());
        }
    }
}
