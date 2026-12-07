using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Rules.Tests;

public sealed class ChessGameTests
{
    [Theory]
    [InlineData(null, 8902)]
    [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 97862)]
    [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 2812)]
    [InlineData("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 9467)]
    [InlineData("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 62379)]
    [InlineData("r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - - 0 10", 89890)]
    public void GetLegalMoves_ReferencePosition_MatchesPerft(string? fen, int expectedNodes)
    {
        ChessGame board = fen is null ? new() : ChessGame.FromFen(fen);

        int nodes = CountNodes(board, 3);

        Assert.Equal(expectedNodes, nodes);
    }

    [Fact]
    public void TryPlay_Promotion_RequiresAnExplicitPiece()
    {
        ChessGame board = ChessGame.FromFen("7k/P7/8/8/8/8/8/7K w - - 0 1");

        string[] promotions = board.GetLegalMoves().Select(move => move.Uci)
            .Where(uci => uci.StartsWith("a7a8", StringComparison.Ordinal)).Order().ToArray();

        Assert.Equal(["a7a8b", "a7a8n", "a7a8q", "a7a8r"], promotions);
        Assert.False(board.TryPlay(new ChessMove("a7a8")));
        Assert.True(board.TryPlay(new ChessMove("a7a8n")));
        Assert.StartsWith("N6k/", board.Position.Fen);
    }

    [Fact]
    public void Position_EnPassantTarget_OnlyAffectsRepetitionWhenLegal()
    {
        ChessGame legal = ChessGame.FromFen("k7/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
        ChessGame pinned = ChessGame.FromFen("k3r3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
        ChessGame pinnedWithoutTarget = ChessGame.FromFen("k3r3/8/8/3pP3/8/8/8/4K3 w - - 17 20");

        Assert.EndsWith(" d6", legal.Position.RepetitionKey);
        Assert.Equal(pinnedWithoutTarget.Position.RepetitionKey, pinned.Position.RepetitionKey);
        Assert.False(pinned.TryPlay(new ChessMove("e5d6")));
        Assert.True(legal.TryPlay(new ChessMove("e5d6")));
        Assert.StartsWith("k7/8/3P4/8/", legal.Position.Fen);
    }

    [Fact]
    public void Position_CastlingRights_ChangeTheRepetitionKey()
    {
        ChessGame withRights = ChessGame.FromFen("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
        ChessGame withoutRights = ChessGame.FromFen("4k3/8/8/8/8/8/8/R3K2R w - - 0 1");

        Assert.NotEqual(withRights.Position.RepetitionKey, withoutRights.Position.RepetitionKey);
        Assert.Contains(new ChessMove("e1g1"), withRights.GetLegalMoves());
        Assert.DoesNotContain(new ChessMove("e1h1"), withRights.GetLegalMoves());
    }

    [Theory]
    [InlineData("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1", ChessEndReason.Stalemate)]
    [InlineData("7k/8/8/8/8/8/8/K1B5 w - - 0 1", ChessEndReason.DeadPosition)]
    [InlineData("7k/8/8/8/8/8/8/K1NN4 w - - 0 1", null)]
    public void BoardOutcome_Position_ReportsKnownTermination(string fen, ChessEndReason? expected)
    {
        ChessGame game = ChessGame.FromFen(fen);

        Assert.Equal(expected, game.BoardOutcome?.Reason);
    }

    [Fact]
    public void FromPgn_ExportedMainLine_PreservesPositionAndMate()
    {
        ChessGame game = new();
        ChessOutcome result = LocalChessGameSmoke.Verify(game);

        ChessGame replay = ChessGame.FromPgn(game.ToPgn());

        Assert.Equal(game.Position, replay.Position);
        Assert.Equal(result, replay.BoardOutcome);
        Assert.Equal(5, replay.MoveCount);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("7k/88/8/8/8/8/8/K7 w - - 0 1")]
    [InlineData("7k/8/8/8/8/8/8/K7 w - - 2147483648 1")]
    public void FromFen_MalformedNotation_ThrowsFormatException(string fen)
    {
        Assert.Throws<FormatException>(() => ChessGame.FromFen(fen));
    }

    private static int CountNodes(ChessGame board, int depth)
    {
        IReadOnlyList<ChessMove> moves = board.GetLegalMoves();
        if (depth == 1)
            return moves.Count;

        string fen = board.Position.Fen;
        int count = 0;
        foreach (ChessMove move in moves)
        {
            ChessGame next = ChessGame.FromFen(fen);
            Assert.True(next.TryPlay(move), $"Generated move {move.Uci} was rejected from {fen}.");
            count += CountNodes(next, depth - 1);
        }

        return count;
    }
}
