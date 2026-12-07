using BlunderKind.Application;
using BlunderKind.Domain;
using Xunit;

namespace BlunderKind.Application.Tests;

public sealed class ChessClockTests
{
    [Fact]
    public void CompleteTurn_Blitz_AddsIncrementToTheMover()
    {
        TestTime time = new();
        ChessClock clock = new(ChessTimeControl.Blitz, ChessColor.White, time: time);
        clock.Start();
        time.Advance(4);

        clock.CompleteTurn();
        time.Advance(2);

        Assert.Equal(ChessColor.Black, clock.Turn);
        Assert.Equal(TimeSpan.FromSeconds(299), clock.Reading.White);
        Assert.Equal(TimeSpan.FromSeconds(298), clock.Reading.Black);
    }

    [Fact]
    public void Pause_DelayPreservesUnusedTimeAndDoesNotChargeWhilePaused()
    {
        TestTime time = new();
        ChessClock clock = new(ChessTimeControl.RapidWithDelay, ChessColor.Black, time: time);
        clock.Start();
        time.Advance(2);
        clock.Pause();
        ClockReading saved = clock.Reading;
        time.Advance(20);

        ChessClock resumed = new(ChessTimeControl.RapidWithDelay, ChessColor.Black, saved, time);
        resumed.Start();
        time.Advance(4);

        Assert.Equal(TimeSpan.FromSeconds(3), saved.DelayLeft);
        Assert.Equal(TimeSpan.FromSeconds(899), resumed.Reading.Black);
        Assert.Equal(TimeSpan.FromMinutes(15), resumed.Reading.White);
    }

    [Fact]
    public void Reading_ClockRunsOut_ClampsAtZero()
    {
        TestTime time = new();
        ChessClock clock = new(ChessTimeControl.Bullet, ChessColor.White, time: time);
        clock.Start();
        time.Advance(65);

        Assert.True(clock.HasFlagged);
        Assert.Equal(TimeSpan.Zero, clock.Reading.White);
    }

    private sealed class TestTime : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _ticks;

        public void Advance(int seconds) => _ticks += TimeSpan.FromSeconds(seconds).Ticks;
    }
}
