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

    [Fact]
    public void CompleteTurn_CustomFischerClock_AppliesTheConfiguredBaseAndIncrement()
    {
        TestTime time = new();
        ChessClock clock = new(ChessTimeControl.Custom, ChessColor.White, time: time,
            custom: new CustomClockSettings(192, incrementSeconds: 7));
        clock.Start();
        time.Advance(4);

        clock.CompleteTurn();

        Assert.Equal(TimeSpan.FromSeconds(195), clock.Reading.White);
        Assert.Equal(TimeSpan.FromSeconds(192), clock.Reading.Black);
    }

    [Fact]
    public void Pause_CustomDelay_ResumesWithTheUnusedDelay()
    {
        TestTime time = new();
        CustomClockSettings settings = new(125, delaySeconds: 8);
        ChessClock clock = new(ChessTimeControl.Custom, ChessColor.Black, time: time, custom: settings);
        clock.Start();
        time.Advance(3);
        clock.Pause();
        ChessClock resumed = new(ChessTimeControl.Custom, ChessColor.Black, clock.Reading, time, settings);

        resumed.Start();
        time.Advance(7);

        Assert.Equal(TimeSpan.FromSeconds(123), resumed.Reading.Black);
        Assert.Equal(TimeSpan.FromSeconds(125), resumed.Reading.White);
    }

    [Fact]
    public void SeparateClocks_PlayerBlack_KeepBonusesWithTheirSideAcrossResume()
    {
        TestTime time = new();
        CustomClockSettings player = new(600, incrementSeconds: 5);
        CustomClockSettings computer = new(300, delaySeconds: 3);
        ChessClock clock = new(ChessTimeControl.Custom, ChessColor.White, time: time, custom: player,
            other: computer, primaryColor: ChessColor.Black);
        clock.Start();
        time.Advance(5);
        clock.CompleteTurn();
        time.Advance(8);
        clock.CompleteTurn();
        clock.Pause();
        ChessClock resumed = new(ChessTimeControl.Custom, ChessColor.White, clock.Reading, time, player,
            computer, ChessColor.Black);

        Assert.Equal(TimeSpan.FromSeconds(298), resumed.Reading.White);
        Assert.Equal(TimeSpan.FromSeconds(597), resumed.Reading.Black);
        Assert.Equal(TimeSpan.FromSeconds(3), resumed.Reading.DelayLeft);
        resumed.Start();
        time.Advance(4);
        Assert.Equal(TimeSpan.FromSeconds(297), resumed.Reading.White);
    }

    [Theory]
    [InlineData(ChessColor.White)]
    [InlineData(ChessColor.Black)]
    public void ClassicalTournament_MoveForty_PerSideTimeAndIncrementSurviveResume(ChessColor first)
    {
        TestTime time = new();
        ChessClock clock = new(ChessTimeControl.ClassicalTournament, first, time: time);
        Assert.Equal(TimeSpan.FromMinutes(90), clock.Reading.White);
        Assert.Equal(TimeSpan.FromMinutes(90), clock.Reading.Black);
        clock.Start();
        for (int ply = 0; ply < 78; ply++)
        {
            time.Advance(1);
            clock.CompleteTurn();
        }

        ChessColor second = clock.Turn == ChessColor.White ? ChessColor.Black : ChessColor.White;
        Assert.Equal(TimeSpan.FromSeconds(5361), clock.Reading.White);
        Assert.Equal(TimeSpan.FromSeconds(5361), clock.Reading.Black);
        ChessClock beforeBoundary = new(ChessTimeControl.ClassicalTournament, first, clock.Reading, time);
        beforeBoundary.Start();
        time.Advance(1);
        beforeBoundary.CompleteTurn();

        Assert.Equal(TimeSpan.FromSeconds(7160), first == ChessColor.White ? beforeBoundary.Reading.White : beforeBoundary.Reading.Black);
        Assert.Equal(TimeSpan.FromSeconds(5361), second == ChessColor.White ? beforeBoundary.Reading.White : beforeBoundary.Reading.Black);
        ChessClock afterBoundary = new(ChessTimeControl.ClassicalTournament, second, beforeBoundary.Reading, time);
        afterBoundary.Start();
        time.Advance(1);
        afterBoundary.CompleteTurn();
        Assert.Equal(TimeSpan.FromSeconds(7160), afterBoundary.Reading.White);
        Assert.Equal(TimeSpan.FromSeconds(7160), afterBoundary.Reading.Black);

        time.Advance(1);
        afterBoundary.CompleteTurn();
        time.Advance(1);
        afterBoundary.CompleteTurn();

        Assert.Equal(TimeSpan.FromSeconds(7189), afterBoundary.Reading.White);
        Assert.Equal(TimeSpan.FromSeconds(7189), afterBoundary.Reading.Black);
    }

    [Fact]
    public void ClassicalTournament_FlagsOnMoveForty_ReceivesNoExtraTime()
    {
        TestTime time = new();
        ClockReading reading = new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10), TimeSpan.Zero) { TournamentPlies = 78 };
        ChessClock clock = new(ChessTimeControl.ClassicalTournament, ChessColor.White, reading, time);
        clock.Start();
        time.Advance(1);

        clock.CompleteTurn();

        Assert.True(clock.HasFlagged);
        Assert.Equal(78, clock.Reading.TournamentPlies);
        Assert.Equal(TimeSpan.Zero, clock.Reading.White);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(10801, 0, 0)]
    [InlineData(60, 121, 0)]
    [InlineData(60, 2, 3)]
    public void CustomClockSettings_InvalidValues_AreRejected(int initial, int increment, int delay)
    {
        Assert.ThrowsAny<ArgumentException>(() => new CustomClockSettings(initial, increment, delay));
    }

    private sealed class TestTime : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _ticks;

        public void Advance(int seconds) => _ticks += TimeSpan.FromSeconds(seconds).Ticks;
    }
}
