using System.Diagnostics;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

internal sealed class PlayBoardViewModel
{
    #region Fields

    private readonly Func<IChessGame> _createBoard;
    private readonly IChessGameStore _store;
    private readonly FindComputerMove? _opponent;
    private readonly List<string> _moves = [];
    private readonly List<string> _played = [];
    private LocalChessGame _game;
    private GameSettings _settings = new(ChessTimeControl.Untimed, false);
    private Guid _id = Guid.NewGuid();
    private ChessClock? _clock;
    private CancellationTokenSource? _search;
    private long _lastCheckpoint = Stopwatch.GetTimestamp();
    private bool _active;
    private bool _initialized;
    private bool _engineFailed;
    private IReadOnlyList<ChessMove> _legalMoves = [];
    private ChessMove[] _promotionMoves = [];
    private char[] _pieces = [];
    private ChessColor _turn;

    #endregion

    #region Constructors

    public PlayBoardViewModel(Func<IChessGame> createBoard, IChessGameStore store, FindComputerMove? opponent)
    {
        _createBoard = createBoard;
        _store = store;
        _opponent = opponent;
        _game = new(_createBoard());
        ReadPosition();
    }

    #endregion

    #region Properties

    public event EventHandler? Changed;

    public event EventHandler? ClockChanged;

    public string? SelectedSquare { get; private set; }

    public ChessMove? LastMove { get; private set; }

    public bool IsPromotionPending => _promotionMoves.Length != 0;

    public bool IsNewGamePending { get; private set; }

    public bool IsSavedGamesOpen { get; private set; }

    public bool IsLoading { get; private set; }

    public bool IsFlipped { get; private set; }

    public bool CanPlayComputer => _opponent is not null;

    public bool CanRetryComputer => _engineFailed && _opponent is not null;

    public bool CanClaimDraw => !_engineFailed && !IsComputerTurn
        && (_game.CanClaimDraw(DrawClaim.ThreefoldRepetition) || _game.CanClaimDraw(DrawClaim.FiftyMoves));

    public bool IsFinished => _game.Outcome is not null;

    public bool IsComputerTurn => !IsFinished && _settings.ComputerOpponent && _turn == ChessColor.Black;

    public ClockReading? Clock => _clock?.Reading;

    public bool IsWhiteTurn => _turn == ChessColor.White;

    public GameSettings Settings => _settings;

    public Guid GameId => _id;

    public string? Notice { get; private set; }

    public IReadOnlyList<ChessGameSave> SavedGames { get; private set; } = [];

    public IReadOnlyList<string> Moves => _moves;

    public string Status => _game.Outcome switch
    {
        { Reason: ChessEndReason.Checkmate, Winner: ChessColor.White } => "White wins by checkmate",
        { Reason: ChessEndReason.Checkmate, Winner: ChessColor.Black } => "Black wins by checkmate",
        { Reason: ChessEndReason.Stalemate } => "Draw by stalemate",
        { Reason: ChessEndReason.DeadPosition } => "Draw by insufficient material",
        { Reason: ChessEndReason.ThreefoldRepetition } => "Draw by threefold repetition",
        { Reason: ChessEndReason.FivefoldRepetition } => "Draw by fivefold repetition",
        { Reason: ChessEndReason.FiftyMoveRule } => "Draw by the 50-move rule",
        { Reason: ChessEndReason.SeventyFiveMoveRule } => "Draw by the 75-move rule",
        { Reason: ChessEndReason.Timeout, Winner: ChessColor.White } => "White wins on time",
        { Reason: ChessEndReason.Timeout, Winner: ChessColor.Black } => "Black wins on time",
        { Reason: ChessEndReason.Timeout } => "Draw on time",
        { } => "Game over",
        _ when _engineFailed => "Computer play paused",
        _ when IsComputerTurn => "Stockfish is thinking",
        _ when _game.IsInCheck => $"{TurnName} to move · in check",
        _ => $"{TurnName} to move"
    };

    public string Hint => IsFinished ? "Start a new game to play again."
        : IsComputerTurn ? "You play White."
        : SelectedSquare is null ? "Select a piece to see its legal moves."
        : $"Choose a destination for {SelectedSquare}.";

    public string TurnGlyph => IsWhiteTurn ? "♔" : "♚";

    private string TurnName => IsWhiteTurn ? "White" : "Black";

    private bool CanUseBoard => !IsLoading && !IsFinished && !IsComputerTurn
        && !IsPromotionPending && !IsNewGamePending && !IsSavedGamesOpen;

    #endregion

    #region Methods

    public async Task InitializeAsync()
    {
        if (_initialized || IsLoading)
            return;

        _initialized = true;
        IsLoading = true;
        Publish();
        try
        {
            SavedGames = await _store.ReadUnfinishedAsync();
            if (SavedGames.FirstOrDefault() is { } latest)
                Restore(latest);
        }
        catch (Exception error)
        {
            ReportStorageError("Saved games could not be loaded.", error);
        }
        finally
        {
            IsLoading = false;
            RunCurrentTurn();
            Publish();
        }
    }

    public void Activate()
    {
        _active = true;
        RunCurrentTurn();
    }

    public Task SuspendAsync()
    {
        _active = false;
        PauseTurn();
        return PersistAsync();
    }

    public void Tick()
    {
        if (CheckFlag() || _clock?.IsRunning != true)
            return;

        ClockChanged?.Invoke(this, EventArgs.Empty);
        if (Stopwatch.GetElapsedTime(_lastCheckpoint) >= TimeSpan.FromSeconds(5))
            _ = PersistAsync();
    }

    public char PieceAt(string square) => _pieces[('8' - square[1]) * 8 + square[0] - 'a'];

    public bool IsCheckedKing(char piece) => _game.IsInCheck && piece == (IsWhiteTurn ? 'K' : 'k');

    public bool CanStartDrag(string square)
        => CanUseBoard && _legalMoves.Any(move => move.Uci.StartsWith(square, StringComparison.Ordinal));

    public void BeginDrag(string square)
    {
        if (!CanStartDrag(square))
            return;

        SelectedSquare = square;
        Publish();
    }

    public bool IsDestination(string square)
        => !IsComputerTurn && SelectedSquare is { } selected
            && _legalMoves.Any(move => move.Uci.StartsWith(selected, StringComparison.Ordinal)
                && move.Uci.AsSpan(2, 2).SequenceEqual(square));

    public void SelectSquare(string square)
    {
        if (!CanUseBoard || CheckFlag())
            return;

        if (SelectedSquare is { } selected)
        {
            string coordinates = selected + square;
            ChessMove[] candidates = _legalMoves
                .Where(move => move.Uci.StartsWith(coordinates, StringComparison.Ordinal))
                .ToArray();

            if (candidates.Length == 1)
            {
                Play(candidates[0]);
                return;
            }

            if (candidates.Length > 1)
            {
                _promotionMoves = candidates;
                Publish();
                return;
            }
        }

        SelectedSquare = SelectedSquare != square
            && _legalMoves.Any(move => move.Uci.StartsWith(square, StringComparison.Ordinal))
            ? square : null;
        Publish();
    }

    public void Promote(char piece)
    {
        foreach (ChessMove move in _promotionMoves)
        {
            if (move.Uci[^1] == piece)
            {
                Play(move);
                return;
            }
        }
    }

    public void Cancel()
    {
        if (IsNewGamePending)
            IsNewGamePending = false;
        else if (IsSavedGamesOpen)
            IsSavedGamesOpen = false;
        else if (IsPromotionPending)
            _promotionMoves = [];
        else
            SelectedSquare = null;

        Publish();
    }

    public void RequestNewGame()
    {
        if (IsLoading)
            return;

        IsNewGamePending = true;
        Publish();
    }

    public void StartNewGame(GameSettings settings)
    {
        PauseTurn();
        _ = PersistAsync();
        _id = Guid.NewGuid();
        _settings = settings;
        _game = new(_createBoard());
        _clock = CreateClock(settings, _game.Position.SideToMove);
        _played.Clear();
        ResetBoardUi();
        Notice = null;
        _moves.Clear();
        ReadPosition();
        RunCurrentTurn();
        _ = PersistAsync();
        Publish();
    }

    public async Task OpenSavedGamesAsync()
    {
        IsSavedGamesOpen = true;
        SavedGames = [];
        Publish();
        try
        {
            await PersistAsync();
            SavedGames = await _store.ReadUnfinishedAsync();
        }
        catch (Exception error)
        {
            ReportStorageError("Saved games could not be loaded.", error);
        }

        Publish();
    }

    public void ResumeGame(ChessGameSave saved)
    {
        if (saved.Id == _id)
        {
            Cancel();
            return;
        }

        PauseTurn();
        _ = PersistAsync();
        try
        {
            Restore(saved);
            Notice = null;
            _ = PersistAsync();
        }
        catch (Exception error)
        {
            ReportStorageError("This game could not be resumed.", error);
            IsSavedGamesOpen = false;
        }

        RunCurrentTurn();
        Publish();
    }

    public void Flip()
    {
        IsFlipped = !IsFlipped;
        _ = PersistAsync();
        Publish();
    }

    public void RetryComputer()
    {
        _engineFailed = false;
        Notice = null;
        RunCurrentTurn();
        Publish();
    }

    public void ClaimDraw()
    {
        if (CheckFlag() || !_game.TryClaimDraw(DrawClaim.ThreefoldRepetition) && !_game.TryClaimDraw(DrawClaim.FiftyMoves))
            return;

        SelectedSquare = null;
        _legalMoves = [];
        PauseTurn();
        _ = PersistAsync();
        Publish();
    }

    private void Play(ChessMove move)
    {
        if (CheckFlag() || !_game.TryPlay(move))
            return;

        _clock?.CompleteTurn();
        _played.Add(move.Uci);
        _moves.Add(_game.LastMoveNotation ?? move.Uci);
        LastMove = move;
        SelectedSquare = null;
        _promotionMoves = [];
        ReadPosition();
        if (IsFinished)
            PauseTurn();

        _ = PersistAsync();
        RunCurrentTurn();
        Publish();
    }

    private bool CheckFlag()
    {
        if (IsFinished || _clock?.HasFlagged != true || !_game.FlagOnTime(_clock.Turn))
            return false;

        SelectedSquare = null;
        _promotionMoves = [];
        _legalMoves = [];
        PauseTurn();
        _ = PersistAsync();
        Publish();
        return true;
    }

    private void RunCurrentTurn()
    {
        if (!_active || IsLoading || IsFinished || _engineFailed || CheckFlag())
            return;

        if (IsComputerTurn && _opponent is null)
        {
            FailComputer();
            return;
        }

        _clock?.Start();
        if (IsComputerTurn && _search is null)
            _ = PlayComputerAsync();
    }

    private async Task PlayComputerAsync()
    {
        using CancellationTokenSource search = new();
        _search = search;
        try
        {
            string reply = await _opponent!(_played.ToArray(), search.Token);
            if (_search != search || search.IsCancellationRequested)
                return;

            ChessMove move = new(reply);
            if (!_legalMoves.Contains(move))
                throw new InvalidDataException($"The engine returned an illegal move: {reply}.");

            _search = null;
            Play(move);
        }
        catch (Exception error)
        {
            if (_search == search && !search.IsCancellationRequested)
            {
                Debug.WriteLine(error);
                FailComputer();
            }
        }
        finally
        {
            if (_search == search)
                _search = null;
        }
    }

    private void FailComputer()
    {
        _engineFailed = true;
        _clock?.Pause();
        Notice = _opponent is null ? "This game needs a local Stockfish executable."
            : "Stockfish could not move. Select Retry Stockfish to try again.";
        _ = PersistAsync();
        Publish();
    }

    private void PauseTurn()
    {
        _clock?.Pause();
        CancellationTokenSource? previous = _search;
        _search = null;
        previous?.Cancel();
    }

    private void Restore(ChessGameSave saved)
    {
        LocalChessGame restored = new(_createBoard());
        List<string> notation = [];
        foreach (string uci in saved.Moves)
        {
            if (!restored.TryPlay(new ChessMove(uci)))
                throw new InvalidDataException("The saved game contains an illegal move.");

            notation.Add(restored.LastMoveNotation ?? uci);
        }

        ChessClock? restoredClock = CreateClock(saved.Settings, restored.Position.SideToMove, saved.Clock);
        _game = restored;
        _id = saved.Id;
        _settings = saved.Settings;
        _clock = restoredClock;
        IsFlipped = saved.Flipped;
        ResetBoardUi();
        _played.Clear();
        _played.AddRange(saved.Moves);
        _moves.Clear();
        _moves.AddRange(notation);
        if (_played.Count > 0)
            LastMove = new ChessMove(_played[^1]);

        ReadPosition();
    }

    private void ResetBoardUi()
    {
        IsSavedGamesOpen = false;
        IsNewGamePending = false;
        _engineFailed = false;
        SelectedSquare = null;
        LastMove = null;
        _promotionMoves = [];
    }

    private async Task PersistAsync()
    {
        if (_played.Count == 0 && _clock is null && !_settings.ComputerOpponent)
            return;

        _lastCheckpoint = Stopwatch.GetTimestamp();
        ChessGameSave save = new(_id, DateTimeOffset.UtcNow, _settings, _played.ToArray(), _clock?.Reading, _game.Outcome, IsFlipped);
        try
        {
            await _store.SaveAsync(save);
        }
        catch (Exception error)
        {
            ReportStorageError("The game could not be saved.", error);
            Publish();
        }
    }

    private void ReportStorageError(string message, Exception error)
    {
        Debug.WriteLine(error);
        Notice = message;
    }

    private static ChessClock? CreateClock(GameSettings settings, ChessColor turn, ClockReading? reading = null)
        => settings.TimeControl == ChessTimeControl.Untimed ? null : new ChessClock(settings.TimeControl, turn, reading);

    private void ReadPosition()
    {
        _pieces = new char[64];
        int index = 0;
        ChessPosition position = _game.Position;
        _turn = position.SideToMove;
        ReadOnlySpan<char> placement = position.Fen.AsSpan();
        foreach (char value in placement[..placement.IndexOf(' ')])
        {
            if (value is >= '1' and <= '8')
                index += value - '0';
            else if (value != '/')
                _pieces[index++] = value;
        }

        _legalMoves = _game.GetLegalMoves();
    }

    private void Publish() => Changed?.Invoke(this, EventArgs.Empty);

    #endregion
}
