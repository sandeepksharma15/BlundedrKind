using BlunderKind.Domain;

namespace BlunderKind.Application;

public enum ChessTimeControl
{
    Untimed,
    Bullet,
    Blitz,
    Rapid,
    Classical,
    RapidWithDelay,
    Custom
}

public sealed record ClockReading(TimeSpan White, TimeSpan Black, TimeSpan DelayLeft);

public sealed record CustomClockSettings
{
    public const int MaximumMinutes = 180;
    public const int MaximumBonusSeconds = 120;

    public CustomClockSettings(int initialSeconds, int incrementSeconds = 0, int delaySeconds = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(initialSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(initialSeconds, MaximumMinutes * 60);
        ArgumentOutOfRangeException.ThrowIfNegative(incrementSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(delaySeconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(incrementSeconds, MaximumBonusSeconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(delaySeconds, MaximumBonusSeconds);
        if (incrementSeconds > 0 && delaySeconds > 0)
            throw new ArgumentException("Choose either increment or delay.");

        InitialSeconds = initialSeconds;
        IncrementSeconds = incrementSeconds;
        DelaySeconds = delaySeconds;
    }

    public int InitialSeconds { get; }

    public int IncrementSeconds { get; }

    public int DelaySeconds { get; }
}

public sealed class ChessClock
{
    #region Fields

    private readonly TimeProvider _time;
    private readonly TimeSpan _increment;
    private readonly TimeSpan _delay;
    private ClockReading _remaining;
    private long? _startedAt;
    private ChessColor _turn;

    #endregion

    #region Constructors

    public ChessClock(ChessTimeControl control, ChessColor turn, ClockReading? reading = null,
        TimeProvider? time = null, CustomClockSettings? custom = null)
    {
        (int seconds, int increment, int delay) = control switch
        {
            ChessTimeControl.Bullet => (60, 0, 0),
            ChessTimeControl.Blitz => (300, 3, 0),
            ChessTimeControl.Rapid => (600, 0, 0),
            ChessTimeControl.Classical => (1800, 0, 0),
            ChessTimeControl.RapidWithDelay => (900, 0, 5),
            ChessTimeControl.Custom when custom is not null => (custom.InitialSeconds, custom.IncrementSeconds, custom.DelaySeconds),
            ChessTimeControl.Custom => throw new ArgumentNullException(nameof(custom)),
            _ => throw new ArgumentOutOfRangeException(nameof(control))
        };

        _time = time ?? TimeProvider.System;
        _increment = TimeSpan.FromSeconds(increment);
        _delay = TimeSpan.FromSeconds(delay);
        _turn = turn;
        TimeSpan start = TimeSpan.FromSeconds(seconds);
        _remaining = reading ?? new ClockReading(start, start, _delay);
    }

    #endregion

    #region Properties

    public ChessColor Turn => _turn;

    public bool IsRunning => _startedAt is not null;

    public ClockReading Reading
    {
        get
        {
            if (_startedAt is not long started)
                return _remaining;

            TimeSpan elapsed = _time.GetElapsedTime(started);
            TimeSpan charged = Nonnegative(elapsed - _remaining.DelayLeft);
            ClockReading balance = _remaining with { DelayLeft = Nonnegative(_remaining.DelayLeft - elapsed) };
            return _turn == ChessColor.White
                ? balance with { White = Nonnegative(balance.White - charged) }
                : balance with { Black = Nonnegative(balance.Black - charged) };
        }
    }

    public bool HasFlagged => _turn == ChessColor.White ? Reading.White == TimeSpan.Zero : Reading.Black == TimeSpan.Zero;

    #endregion

    #region Methods

    public void Start() => _startedAt ??= _time.GetTimestamp();

    public void Pause()
    {
        _remaining = Reading;
        _startedAt = null;
    }

    public void CompleteTurn()
    {
        bool running = IsRunning;
        Pause();

        _remaining = _turn == ChessColor.White
            ? _remaining with { White = _remaining.White + _increment, DelayLeft = _delay }
            : _remaining with { Black = _remaining.Black + _increment, DelayLeft = _delay };
        _turn = _turn == ChessColor.White ? ChessColor.Black : ChessColor.White;

        if (running)
            Start();
    }

    private static TimeSpan Nonnegative(TimeSpan time) => time < TimeSpan.Zero ? TimeSpan.Zero : time;

    #endregion
}
