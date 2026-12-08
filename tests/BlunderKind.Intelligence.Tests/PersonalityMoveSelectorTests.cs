using BlunderKind.Application;
using BlunderKind.Domain;
using Xunit;

namespace BlunderKind.Intelligence.Tests;

public sealed class PersonalityMoveSelectorTests
{
    [Theory]
    [InlineData("rafe-ember", "d2d4")]
    [InlineData("calder-slate", "e1g1")]
    public void Choose_CloseScores_UsesTheOpponentsStyle(string id, string expectedMove)
    {
        StockfishOpponent opponent = StockfishOpponent.Find(id)! with { Variation = 1 };
        char[] pieces = new char[64];
        Place(pieces, "e1", 'K');
        Place(pieces, "h1", 'R');
        Place(pieces, "d2", 'P');
        ComputerMoveCandidates search = new("d2d4", [new("d2d4", 24, null), new("e1g1", 20, null)]);
        ChessMove[] legalMoves = [new("d2d4"), new("e1g1")];

        string chosen = PersonalityMoveSelector.Choose(opponent, search, pieces, legalMoves, new Random(0));

        Assert.Equal(expectedMove, chosen);
    }

    [Theory]
    [InlineData("pippin-thimble", "f3e5")]
    [InlineData("lady-vesper", "d2d4")]
    public void Choose_RiskyCapture_RespectsTheOpponentsTolerance(string id, string expectedMove)
    {
        StockfishOpponent opponent = StockfishOpponent.Find(id)! with { Variation = 1 };
        char[] pieces = new char[64];
        Place(pieces, "d2", 'P');
        Place(pieces, "f3", 'N');
        Place(pieces, "e5", 'q');
        ChessMove[] legalMoves = [new("d2d4"), new("f3e5")];
        ComputerMoveCandidates search = new("d2d4", [new("d2d4", 55, null), new("f3e5", -95, null)]);

        string chosen = PersonalityMoveSelector.Choose(opponent, search, pieces, legalMoves, new Random(0));

        Assert.Equal(expectedMove, chosen);
    }

    [Fact]
    public void Choose_ForcedMate_PreservesTheEngineMove()
    {
        StockfishOpponent opponent = StockfishOpponent.Find("mira-moss")!;
        ComputerMoveCandidates search = new("h7h8q", [new("h7h8q", 0, 1), new("g6g7", 60, null)]);

        string chosen = PersonalityMoveSelector.Choose(opponent, search, new char[64], [new("h7h8q"), new("g6g7")], new Random(0));

        Assert.Equal("h7h8q", chosen);
    }

    private static void Place(char[] pieces, string square, char piece) => pieces[('8' - square[1]) * 8 + square[0] - 'a'] = piece;
}