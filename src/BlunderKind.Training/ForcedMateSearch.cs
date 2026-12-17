using System.Diagnostics;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.Training;

public enum MateSearchStatus
{
    Found,
    NoMateWithinLimit,
    SearchInterrupted
}

public sealed record MateSearchResult(MateSearchStatus Status, IReadOnlyList<string> Line);

/// <summary>Proves a mate from a standalone position by checking every legal defense.</summary>
public sealed class ForcedMateSearch(Func<string, IChessGame> loadPosition)
{
    public const int MaximumMoves = 6;
    private const int _positionLimit = 30_000;
    private static readonly TimeSpan _timeLimit = TimeSpan.FromSeconds(8);

    public MateSearchResult Solve(string fen, int maximumMoves, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumMoves, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumMoves, MaximumMoves);
        cancellationToken.ThrowIfCancellationRequested();

        ChessPosition start = new AnalysisStudy(loadPosition, fen).Root.Position;
        string[] fields = start.Fen.Split(' ');
        fields[1] = start.SideToMove == ChessColor.White ? "b" : "w";
        fields[3] = "-";
        if (loadPosition(string.Join(' ', fields)).IsInCheck)
            throw new FormatException("The side waiting to move cannot already be in check.");

        long started = Stopwatch.GetTimestamp();
        int visited = 0;
        ChessMove[] path = new ChessMove[2 * maximumMoves - 1];

        for (int moves = 1; moves <= maximumMoves; moves++)
        {
            try
            {
                string[]? line = FindLine(0, 2 * moves - 1);
                if (line is not null)
                    return new(MateSearchStatus.Found, line);
            }
            catch (SearchLimitReached)
            {
                return new(MateSearchStatus.SearchInterrupted, []);
            }
        }

        return new(MateSearchStatus.NoMateWithinLimit, []);

        string[]? FindLine(int ply, int remaining)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (++visited > _positionLimit || Stopwatch.GetElapsedTime(started) >= _timeLimit)
                throw new SearchLimitReached();

            LocalChessGame game = new(loadPosition(start.Fen));
            for (int index = 0; index < ply; index++)
            {
                if (!game.TryPlay(path[index]))
                    throw new InvalidOperationException("A search move could not be replayed.");
            }

            if (game.Outcome is { } outcome)
                return outcome.Reason == ChessEndReason.Checkmate && outcome.Winner == start.SideToMove ? [] : null;
            if (remaining == 0)
                return null;

            bool attacking = ply % 2 == 0;
            if (!attacking && (game.CanClaimDraw(DrawClaim.ThreefoldRepetition) || game.CanClaimDraw(DrawClaim.FiftyMoves)))
                return null;

            string[]? longestDefense = null;
            foreach (ChessMove move in game.GetLegalMoves())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!attacking && ((ply >= 7 && game.TryClaimDraw(DrawClaim.ThreefoldRepetition, move))
                    || (game.Position.HalfmoveClock >= 99 && game.TryClaimDraw(DrawClaim.FiftyMoves, move))))
                {
                    return null;
                }

                path[ply] = move;
                string[]? continuation = FindLine(ply + 1, remaining - 1);
                if (attacking && continuation is not null)
                    return [move.Uci, .. continuation];
                if (!attacking)
                {
                    if (continuation is null)
                        return null;

                    if (longestDefense is null || continuation.Length >= longestDefense.Length)
                        longestDefense = [move.Uci, .. continuation];
                }
            }

            return longestDefense;
        }
    }

    private sealed class SearchLimitReached : Exception;
}
