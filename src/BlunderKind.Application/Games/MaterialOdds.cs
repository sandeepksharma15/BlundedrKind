using System.Text.Json.Serialization;
using BlunderKind.Domain;

namespace BlunderKind.Application;

public enum OddsPiece
{
    Pawn,
    Knight,
    Bishop,
    Rook,
    Queen
}

public sealed record MaterialOdds(OddsPiece Piece, ChessColor GivingSide)
{
    [JsonIgnore]
    public string Label => $"{GivingSide} gives {Piece.ToString().ToLowerInvariant()} odds";

    [JsonIgnore]
    public string MissingSquare
    {
        get
        {
            char file = Piece switch
            {
                OddsPiece.Pawn or OddsPiece.Rook => 'a',
                OddsPiece.Knight => 'b',
                OddsPiece.Bishop => 'c',
                OddsPiece.Queen => 'd',
                _ => throw new ArgumentOutOfRangeException(nameof(Piece))
            };
            char rank = Piece == OddsPiece.Pawn ? '2' : '1';
            if (GivingSide == ChessColor.Black)
                rank = (char)('8' - (rank - '1'));

            return string.Concat(file, rank);
        }
    }

    public string CreateStartingFen()
    {
        string reducedRank = Piece switch
        {
            OddsPiece.Knight => "R1BQKBNR",
            OddsPiece.Bishop => "RN1QKBNR",
            OddsPiece.Rook => "1NBQKBNR",
            OddsPiece.Queen => "RNB1KBNR",
            OddsPiece.Pawn => "RNBQKBNR",
            _ => throw new ArgumentOutOfRangeException(nameof(Piece))
        };

        string pawns = Piece == OddsPiece.Pawn ? "1PPPPPPP" : "PPPPPPPP";
        return GivingSide switch
        {
            ChessColor.White => $"rnbqkbnr/pppppppp/8/8/8/8/{pawns}/{reducedRank} w {(Piece == OddsPiece.Rook ? "Kkq" : "KQkq")} - 0 1",
            ChessColor.Black => $"{reducedRank.ToLowerInvariant()}/{pawns.ToLowerInvariant()}/8/8/8/8/PPPPPPPP/RNBQKBNR w {(Piece == OddsPiece.Rook ? "KQk" : "KQkq")} - 0 1",
            _ => throw new ArgumentOutOfRangeException(nameof(GivingSide))
        };
    }
}
