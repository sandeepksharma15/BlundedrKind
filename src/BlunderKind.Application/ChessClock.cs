using BlunderKind.Domain;

namespace BlunderKind.Application;

public enum ChessTimeControl
{
    Untimed,
    Bullet,
    Blitz,
    Rapid,
    Classical,
    RapidWithDelay
}

public sealed record ClockReading(TimeSpan White, TimeSpan Black, TimeSpan DelayLeft);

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

    public ChessClock(ChessTimeControl control, ChessColor turn, ClockReading? reading = null, TimeProvider? time = null)
    {
        (int minutes, int increment, int delay) = control switch
        {
            ChessTimeControl.Bullet => (1, 0, 0),
            ChessTimeControl.Blitz => (5, 3, 0),
            ChessTimeControl.Rapid => (10, 0, 0),
            ChessTimeControl.Classical => (30, 0, 0),
            ChessTimeControl.RapidWithDelay => (15, 0, 5),
            _ => throw new ArgumentOutOfRangeException(nameof(control))
        };

        _time = time ?? TimeProvider.System;
        _increment = TimeSpan.FromSeconds(increment);
        _delay = TimeSpan.FromSeconds(delay);
        _turn = turn;
        TimeSpan start = TimeSpan.FromMinutes(minutes);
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
