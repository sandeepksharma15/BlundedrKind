using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Rules.Tests;

public sealed class MaterialOddsTests
{
    [Theory]
    [InlineData(OddsPiece.Pawn, ChessColor.White, "a2", "KQkq")]
    [InlineData(OddsPiece.Knight, ChessColor.White, "b1", "KQkq")]
    [InlineData(OddsPiece.Bishop, ChessColor.White, "c1", "KQkq")]
    [InlineData(OddsPiece.Rook, ChessColor.White, "a1", "Kkq")]
    [InlineData(OddsPiece.Queen, ChessColor.White, "d1", "KQkq")]
    [InlineData(OddsPiece.Pawn, ChessColor.Black, "a7", "KQkq")]
    [InlineData(OddsPiece.Knight, ChessColor.Black, "b8", "KQkq")]
    [InlineData(OddsPiece.Bishop, ChessColor.Black, "c8", "KQkq")]
    [InlineData(OddsPiece.Rook, ChessColor.Black, "a8", "KQk")]
    [InlineData(OddsPiece.Queen, ChessColor.Black, "d8", "KQkq")]
    public void CreateStartingFen_RemovesOnlyTheGivingSidesPiece(OddsPiece piece, ChessColor side, string square, string castling)
    {
        MaterialOdds odds = new(piece, side);
        ChessGame board = ChessGame.FromFen(odds.CreateStartingFen());
        ChessPosition position = board.Position;
        char[] expected = new ChessGame().Position.ReadPieces();
        int index = ('8' - square[1]) * 8 + (square[0] - 'a');
        expected[index] = '\0';

        Assert.Equal(square, odds.MissingSquare);
        Assert.Equal(expected, position.ReadPieces());
        Assert.Equal(castling, position.Fen.Split(' ')[2]);
        Assert.Equal(ChessColor.White, position.SideToMove);
        Assert.Equal(1, position.FullmoveNumber);
        Assert.True(board.TryPlay(new ChessMove("e2e4")));
        Assert.True(board.TryPlay(new ChessMove("e7e5")));
    }
}
