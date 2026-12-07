using BlunderKind.Application;
using BlunderKind.Domain;
using Xunit;

namespace BlunderKind.Application.Tests;

public sealed class GameSettingsTests
{
    [Theory]
    [InlineData(ComputerColorChoice.White, 1, ChessColor.White)]
    [InlineData(ComputerColorChoice.Black, 0, ChessColor.Black)]
    [InlineData(ComputerColorChoice.Random, 0, ChessColor.White)]
    [InlineData(ComputerColorChoice.Random, 1, ChessColor.Black)]
    public void ForNewGame_ComputerColor_StoresTheResolvedSide(
        ComputerColorChoice choice, int draw, ChessColor expected)
    {
        GameSettings settings = GameSettings.ForNewGame(ChessTimeControl.Untimed, true, choice, null, new ConstantRandom(draw));

        Assert.Equal(expected, settings.PlayerColor);
    }

    private sealed class ConstantRandom(int value) : Random
    {
        public override int Next(int maxValue) => value;
    }
}
