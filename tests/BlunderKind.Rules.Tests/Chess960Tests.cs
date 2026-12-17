using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Rules.Tests;

public sealed class Chess960Tests
{
    [Fact]
    public void NumberedStartsHaveUniqueBackRanksAndValidCastlingRights()
    {
        HashSet<string> ranks = [];
        for (int index = 0; index < Chess960Start.PositionCount; index++)
        {
            string fen = Chess960Start.CreateFen(index);
            IChessGame board = ChessGame.LoadPosition(fen);
            string rank = new(board.Position.ReadPieces()[56..]);
            Assert.True(ranks.Add(rank));
            Assert.NotEqual(rank.IndexOf('B') % 2, rank.LastIndexOf('B') % 2);
            Assert.InRange(rank.IndexOf('K'), rank.IndexOf('R') + 1, rank.LastIndexOf('R') - 1);
            Assert.Equal(fen, board.Position.Fen);
        }

        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w HAha - 0 1", Chess960Start.CreateFen(518));
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/8/R5KR w HA - 0 12", "g1h1", "O-O", "4k3/8/8/8/8/8/8/R4RK1 b - - 1 12")]
    [InlineData("4k3/8/8/8/8/8/8/RK4R1 w GA - 0 1", "b1a1", "O-O-O", "4k3/8/8/8/8/8/8/2KR2R1 b - - 1 1")]
    [InlineData("5kr1/8/8/8/8/8/8/4K3 b g - 2 3", "f8g8", "O-O", "5rk1/8/8/8/8/8/8/4K3 w - - 3 4")]
    public void CastlingMovesBothPiecesAndPreservesMoveCounters(string fen, string uci, string san, string expected)
    {
        IChessGame board = ChessGame.LoadPosition(fen);
        ChessMove move = new(uci);

        Assert.Contains(move, board.GetLegalMoves());
        Assert.True(board.TryPreview(move, out ChessPosition? preview));
        Assert.Equal(expected, preview!.Fen);
        Assert.Equal(fen, board.Position.Fen);
        Assert.Equal(move, board.TryPlaySan(san));
        Assert.Equal(san, board.LastMoveNotation);
        Assert.Equal(expected, board.Position.Fen);
    }

    [Theory]
    [InlineData("1r2k3/8/8/8/8/8/8/R3K3 w A - 0 1", "e1a1", true)]
    [InlineData("2r1k3/8/8/8/8/8/8/R3K3 w A - 0 1", "e1a1", false)]
    [InlineData("7k/8/8/8/8/8/8/rR2K3 w B - 0 1", "e1b1", false)]
    [InlineData("4k3/8/8/8/8/8/8/R2NK3 w A - 0 1", "e1a1", false)]
    public void CastlingChecksTheKingPathAndFinalPosition(string fen, string uci, bool legal)
    {
        IChessGame board = ChessGame.LoadPosition(fen);
        Assert.Equal(legal, board.TryPlay(new(uci)));
    }

    [Fact]
    public void RookMoveAndCaptureRemoveTheCorrectRights()
    {
        IChessGame board = ChessGame.LoadPosition("r3k2r/8/8/8/8/8/8/R3K2R w HAha - 0 1");

        Assert.True(board.TryPlay(new("a1a8")));
        Assert.Equal("Hh", board.Position.Fen.Split(' ')[2]);
        Assert.Contains(" Hh ", board.Position.RepetitionKey);
    }

    [Fact]
    public void Chess960CastlesRoundTripThroughAnalysisPgn()
    {
        const string fen = "4k3/8/8/8/8/8/8/R5KR w HA - 0 12";
        IChessGame board = ChessGame.LoadPosition(fen);
        Assert.True(board.TryPlay(new("g1h1")));

        AnalysisStudy study = AnalysisStudy.FromPgn(ChessGame.LoadPosition, board.ToPgn());
        Assert.Equal(fen, study.ReadSetup().Fen);
        Assert.Equal(board.Position.Fen, Assert.Single(study.Root.Variations).Position.Fen);
        Assert.Contains("[Variant \"Chess960\"]", study.ToPgn());
    }
}
