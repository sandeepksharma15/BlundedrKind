using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Rules.Tests;

public sealed class OpeningPositionTests
{
    [Theory]
    [InlineData("italian", ChessColor.Black, 3, "1. e4 e5 2. Nf3 Nc6 3. Bc4")]
    [InlineData("ruy-lopez", ChessColor.White, 4, "1. e4 e5 2. Nf3 Nc6 3. Bb5 a6")]
    [InlineData("scotch", ChessColor.White, 4, "1. e4 e5 2. Nf3 Nc6 3. d4 exd4")]
    [InlineData("queens-gambit", ChessColor.Black, 2, "1. d4 d5 2. c4")]
    [InlineData("london", ChessColor.Black, 3, "1. d4 d5 2. Nf3 Nf6 3. Bf4")]
    [InlineData("open-sicilian", ChessColor.Black, 4, "1. e4 c5 2. Nf3 d6 3. d4 cxd4 4. Nxd4")]
    [InlineData("french-advance", ChessColor.Black, 3, "1. e4 e6 2. d4 d5 3. e5")]
    [InlineData("caro-kann-advance", ChessColor.White, 4, "1. e4 c6 2. d4 d5 3. e5 Bf5")]
    public void CreateStart_ReplaysTheOpeningAndLeavesAPlayableBoard(string id,
        ChessColor side, int moveNumber, string notation)
    {
        OpeningPosition opening = Assert.Single(OpeningPosition.All, entry => entry.Id == id);
        OpeningStart start = opening.CreateStart(() => new ChessGame());
        LocalChessGame game = new(ChessGame.FromFen(start.Position.Fen));

        Assert.Equal(notation, start.Notation);
        Assert.Equal(side, game.Position.SideToMove);
        Assert.Equal(moveNumber, game.Position.FullmoveNumber);
        Assert.Equal("KQkq", game.Position.Fen.Split(' ')[2]);
        Assert.Null(game.Outcome);
        Assert.NotEmpty(game.GetLegalMoves());
    }

    [Fact]
    public void CreateStart_QueensGambit_CanContinueFromTheOpening()
    {
        OpeningPosition opening = OpeningPosition.Find("queens-gambit")!;
        OpeningStart start = opening.CreateStart(() => new ChessGame());
        ChessGame game = ChessGame.FromFen(start.Position.Fen);

        Assert.True(game.TryPlay(new ChessMove("d5c4")));
        Assert.Equal("dxc4", game.LastMoveNotation);
        Assert.Equal(ChessColor.White, game.Position.SideToMove);
        Assert.Equal(3, game.Position.FullmoveNumber);
    }
}
