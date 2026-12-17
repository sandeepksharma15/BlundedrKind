using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Intelligence;
using BlunderKind.Rules;
using Xunit;

namespace BlunderKind.Intelligence.Tests;

public sealed class LocalComputerOpponentTests
{
    [Fact]
    public async Task FindMove_ReplayedHistory_ReturnsALegalReply()
    {
        ComputerEngine engine = LocalComputerOpponent.Create(() => new ChessGame(), ChessGame.LoadPosition);
        string[] moves = ["e2e4", "e7e5", "g1f3"];
        ChessGame game = new();
        foreach (string move in moves)
            Assert.True(game.TryPlay(new(move)));

        string reply = await engine.FindMove(moves, TestContext.Current.CancellationToken);

        Assert.Contains(new ChessMove(reply), game.GetLegalMoves());
    }

    [Theory]
    [InlineData("7k/5Q2/6K1/8/8/8/8/8 w - - 0 1", ChessColor.White)]
    [InlineData("8/8/8/8/8/6k1/5q2/7K b - - 0 1", ChessColor.Black)]
    public async Task FindMove_ForcedMateInOne_DeliversCheckmate(string fen, ChessColor winner)
    {
        ComputerEngine engine = LocalComputerOpponent.Create(() => new ChessGame(), ChessGame.LoadPosition);
        ComputerEngine custom = engine.FromPosition!(fen);
        IChessGame game = ChessGame.LoadPosition(fen);

        string reply = await custom.FindMove([], TestContext.Current.CancellationToken);

        Assert.Equal(engine.Id, custom.Id);
        Assert.True(game.TryPlay(new(reply)));
        Assert.Equal(new ChessOutcome(ChessEndReason.Checkmate, winner), game.BoardOutcome);
    }

    [Fact]
    public async Task FindMove_Chess960CastlingInHistory_ContinuesFromTheResultingPosition()
    {
        const string fen = "4k3/8/8/8/8/8/8/R5KR w HA - 0 12";
        ComputerEngine engine = LocalComputerOpponent.Create(() => new ChessGame(), ChessGame.LoadPosition).FromPosition!(fen);
        IChessGame game = ChessGame.LoadPosition(fen);
        Assert.True(game.TryPlay(new("g1h1")));

        string reply = await engine.FindMove(["g1h1"], TestContext.Current.CancellationToken);

        Assert.Contains(new ChessMove(reply), game.GetLegalMoves());
    }

    [Fact]
    public async Task FindMove_CancelledWhileSearching_AllowsAFreshSearch()
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        using CancellationTokenSource interrupted = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        ComputerEngine engine = LocalComputerOpponent.Create(() => new ChessGame(), fen =>
        {
            interrupted.Cancel();
            return ChessGame.LoadPosition(fen);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => engine.FindMove([], interrupted.Token));
        string reply = await engine.FindMove([], cancellation);

        Assert.Contains(new ChessMove(reply), new ChessGame().GetLegalMoves());
    }
}
