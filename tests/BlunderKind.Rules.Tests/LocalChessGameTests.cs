using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Rules.Tests;

public sealed class LocalChessGameTests
{
    private static readonly string[] KnightCycle = ["g1f3", "g8f6", "f3g1", "f6g8"];
    private const string RookEndgame = "8/8/8/3k4/8/8/5R2/K7 w - - ";

    [Fact]
    public void TryClaimDraw_ThirdOccurrence_IsClaimable()
    {
        LocalChessGame game = new(new ChessGame());
        PlayCycles(game, 2);

        Assert.Null(game.Outcome);
        Assert.True(game.CanClaimDraw(DrawClaim.ThreefoldRepetition));
        Assert.Null(game.Outcome);
        Assert.True(game.TryClaimDraw(DrawClaim.ThreefoldRepetition));

        Assert.Equal(ChessEndReason.ThreefoldRepetition, game.Outcome?.Reason);
        Assert.False(game.TryPlay(new ChessMove("e2e4")));
    }

    [Fact]
    public void TryClaimDraw_IntendedRepetitionMove_DoesNotChangePosition()
    {
        LocalChessGame game = new(new ChessGame());
        PlayCycles(game, 1);
        foreach (string move in KnightCycle[..^1])
            Assert.True(game.TryPlay(new ChessMove(move)));

        ChessPosition before = game.Position;
        Assert.False(game.TryClaimDraw(DrawClaim.ThreefoldRepetition));
        Assert.True(game.TryClaimDraw(DrawClaim.ThreefoldRepetition, new ChessMove("f6g8")));

        Assert.Equal(before, game.Position);
        Assert.Equal(ChessEndReason.ThreefoldRepetition, game.Outcome?.Reason);
    }

    [Fact]
    public void TryPlay_FifthOccurrence_EndsGameAutomatically()
    {
        LocalChessGame game = new(new ChessGame());
        PlayCycles(game, 3);
        Assert.Null(game.Outcome);

        PlayCycles(game, 1);

        Assert.Equal(ChessEndReason.FivefoldRepetition, game.Outcome?.Reason);
    }

    [Fact]
    public void TryClaimDraw_AtFiftyMoves_IsClaimable()
    {
        LocalChessGame game = new(ChessGame.FromFen(RookEndgame + "99 51"));
        Assert.False(game.TryClaimDraw(DrawClaim.FiftyMoves));

        Assert.True(game.TryPlay(new ChessMove("f2f3")));

        Assert.Null(game.Outcome);
        Assert.Equal("Rf3", game.LastMoveNotation);
        Assert.True(game.TryClaimDraw(DrawClaim.FiftyMoves));
        Assert.Equal(ChessEndReason.FiftyMoveRule, game.Outcome?.Reason);
    }

    [Fact]
    public void TryClaimDraw_IntendedFiftiethMove_DoesNotChangePosition()
    {
        LocalChessGame game = new(ChessGame.FromFen(RookEndgame + "99 51"));
        ChessPosition before = game.Position;

        Assert.False(game.TryClaimDraw(DrawClaim.FiftyMoves, new ChessMove("a1a3")));
        Assert.True(game.TryClaimDraw(DrawClaim.FiftyMoves, new ChessMove("f2f3")));

        Assert.Equal(before, game.Position);
        Assert.Equal(ChessEndReason.FiftyMoveRule, game.Outcome?.Reason);
    }

    [Fact]
    public void TryPlay_AtSeventyFiveMoves_EndsGameAutomatically()
    {
        LocalChessGame game = new(ChessGame.FromFen(RookEndgame + "149 76"));

        Assert.True(game.TryPlay(new ChessMove("f2f3")));

        Assert.Equal(ChessEndReason.SeventyFiveMoveRule, game.Outcome?.Reason);
    }

    [Fact]
    public void TryPlay_CheckmateAtSeventyFiveMoves_TakesPrecedence()
    {
        LocalChessGame game = new(ChessGame.FromFen(
            "rnbqkbnr/ppppp2p/5p2/6p1/3PP3/8/PPP2PPP/RNBQKBNR w KQkq - 149 76"));

        Assert.True(game.TryPlay(new ChessMove("d1h5")));

        Assert.Equal(new ChessOutcome(ChessEndReason.Checkmate, ChessColor.White), game.Outcome);
    }

    [Theory]
    [InlineData("7k/8/8/8/8/8/8/K1R5 b - - 0 1", ChessColor.Black, ChessColor.White)]
    [InlineData("7k/8/8/8/8/8/8/K1R5 w - - 0 1", ChessColor.White, null)]
    public void FlagOnTime_TurnExpires_ChecksForBareOpponentKing(string fen, ChessColor side, ChessColor? winner)
    {
        LocalChessGame game = new(ChessGame.FromFen(fen));

        Assert.True(game.FlagOnTime(side));

        Assert.Equal(new ChessOutcome(ChessEndReason.Timeout, winner), game.Outcome);
    }

    private static void PlayCycles(LocalChessGame game, int count)
    {
        for (int cycle = 0; cycle < count; cycle++)
        {
            foreach (string move in KnightCycle)
                Assert.True(game.TryPlay(new ChessMove(move)));
        }
    }
}
