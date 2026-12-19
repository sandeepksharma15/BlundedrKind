using System.Text.Json.Serialization;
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
    Custom,
    BlitzWithIncrement,
    RapidWithIncrement,
    LongRapidWithIncrement,
    ClassicalTournament
}

public sealed record ClockReading(TimeSpan White, TimeSpan Black, TimeSpan DelayLeft)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int TournamentPlies { get; init; }
}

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

    private const int _tournamentMovesInFirstPeriod = 40;
    private const int _tournamentExtraSeconds = 30 * 60;
    private const int _tournamentIncrementSeconds = 30;
    private readonly TimeProvider _time;
    private readonly CustomClockSettings _white;
    private readonly CustomClockSettings _black;
    private readonly bool _classicalTournament;
    private ClockReading _remaining;
    private long? _startedAt;
    private ChessColor _turn;

    #endregion

    #region Constructors

    public ChessClock(ChessTimeControl control, ChessColor turn, ClockReading? reading = null,
        TimeProvider? time = null, CustomClockSettings? custom = null, CustomClockSettings? other = null,
        ChessColor primaryColor = ChessColor.White)
    {
        CustomClockSettings primary = control switch
        {
            ChessTimeControl.Bullet => new(60),
            ChessTimeControl.Blitz => new(300, 3),
            ChessTimeControl.Rapid => new(600),
            ChessTimeControl.Classical => new(1800),
            ChessTimeControl.RapidWithDelay => new(900, delaySeconds: 5),
            ChessTimeControl.BlitzWithIncrement => new(180, 2),
            ChessTimeControl.RapidWithIncrement => new(600, 5),
            ChessTimeControl.LongRapidWithIncrement => new(900, 10),
            ChessTimeControl.ClassicalTournament => new(90 * 60),
            ChessTimeControl.Custom => custom ?? throw new ArgumentNullException(nameof(custom)),
            _ => throw new ArgumentOutOfRangeException(nameof(control))
        };

        _time = time ?? TimeProvider.System;
        _classicalTournament = control == ChessTimeControl.ClassicalTournament;
        other = control == ChessTimeControl.Custom ? other ?? primary : primary;
        _white = primaryColor == ChessColor.White ? primary : other;
        _black = primaryColor == ChessColor.Black ? primary : other;
        _turn = turn;
        _remaining = reading ?? new ClockReading(TimeSpan.FromSeconds(_white.InitialSeconds), TimeSpan.FromSeconds(_black.InitialSeconds),
            TimeSpan.FromSeconds((turn == ChessColor.White ? _white : _black).DelaySeconds));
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

        if (_classicalTournament && HasFlagged)
            return;

        int bonus = _turn == ChessColor.White ? _white.IncrementSeconds : _black.IncrementSeconds;
        if (_classicalTournament)
        {
            int moveNumber = _remaining.TournamentPlies / 2 + 1;
            bonus = moveNumber == _tournamentMovesInFirstPeriod ? _tournamentExtraSeconds
                : moveNumber > _tournamentMovesInFirstPeriod ? _tournamentIncrementSeconds : 0;
            _remaining = _remaining with { TournamentPlies = _remaining.TournamentPlies + 1 };
        }

        TimeSpan addedTime = TimeSpan.FromSeconds(bonus);
        _remaining = _turn == ChessColor.White
            ? _remaining with { White = _remaining.White + addedTime,
                DelayLeft = TimeSpan.FromSeconds(_black.DelaySeconds) }
            : _remaining with { Black = _remaining.Black + addedTime,
                DelayLeft = TimeSpan.FromSeconds(_white.DelaySeconds) };
        _turn = _turn == ChessColor.White ? ChessColor.Black : ChessColor.White;

        if (running)
            Start();
    }

    private static TimeSpan Nonnegative(TimeSpan time) => time < TimeSpan.Zero ? TimeSpan.Zero : time;

    #endregion
}
