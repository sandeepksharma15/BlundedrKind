using System.Diagnostics;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.UI;

internal sealed class PlayBoardViewModel
{
    #region Fields

    private readonly Func<IChessGame> _createBoard;
    private readonly IChessGameStore _store;
    private readonly List<ComputerEngine> _engines;
    private readonly Func<CancellationToken, Task<ComputerEngine>>? _installStockfish;
    private readonly List<string> _moves = [];
    private readonly List<string> _played = [];
    private LocalChessGame _game;
    private GameSettings _settings = new(ChessTimeControl.Untimed, false);
    private Guid _id = Guid.NewGuid();
    private ChessClock? _clock;
    private CancellationTokenSource? _search;
    private Task _engineJob = Task.CompletedTask;
    private long _lastCheckpoint = Stopwatch.GetTimestamp();
    private bool _active;
    private bool _initialized;
    private bool _engineFailed;
    private bool _engineMatchPaused;
    private IReadOnlyList<ChessMove> _legalMoves = [];
    private ChessMove[] _promotionMoves = [];
    private char[] _pieces = [];
    private ChessColor _turn;

    #endregion

    #region Constructors

    public PlayBoardViewModel(Func<IChessGame> createBoard, IChessGameStore store, IReadOnlyList<ComputerEngine> engines,
        Func<CancellationToken, Task<ComputerEngine>>? installStockfish)
    {
        _createBoard = createBoard;
        _store = store;
        _engines = [.. engines];
        _installStockfish = installStockfish;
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

    public bool IsProfilesOpen { get; private set; }

    public LocalProfile? Profile { get; private set; }

    public IReadOnlyList<LocalProfile> Profiles { get; private set; } = [];

    public string? ProfileError { get; private set; }

    public bool IsLoading { get; private set; }

    public bool IsFlipped { get; private set; }

    public IReadOnlyList<ComputerEngine> Engines => _engines;

    public bool CanInstallStockfish => _installStockfish is not null && !CanPlayComputer;

    public bool CanPlayComputer => FindEngine(ComputerEngine.StockfishId) is not null;

    public bool CanRetryComputer => _engineFailed && TurnEngine is not null && !_engineMatchPaused;

    public bool CanPauseEngineMatch => _settings.EngineMatch is not null && !IsFinished;

    public bool IsEngineMatchPaused => _engineMatchPaused;

    public bool CanClaimDraw => !_engineFailed && !IsComputerTurn
        && (_game.CanClaimDraw(DrawClaim.ThreefoldRepetition) || _game.CanClaimDraw(DrawClaim.FiftyMoves));

    public bool IsFinished => _game.Outcome is not null;

    public bool IsComputerTurn => !IsFinished && (_settings.EngineMatch is not null
        || _settings.ComputerOpponent && _turn != _settings.PlayerColor);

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
        { Reason: ChessEndReason.DeadPosition } => "Draw by dead position",
        { Reason: ChessEndReason.ThreefoldRepetition } => "Draw by threefold repetition",
        { Reason: ChessEndReason.FivefoldRepetition } => "Draw by fivefold repetition",
        { Reason: ChessEndReason.FiftyMoveRule } => "Draw by the 50-move rule",
        { Reason: ChessEndReason.SeventyFiveMoveRule } => "Draw by the 75-move rule",
        { Reason: ChessEndReason.Timeout, Winner: ChessColor.White } => "White wins on time",
        { Reason: ChessEndReason.Timeout, Winner: ChessColor.Black } => "Black wins on time",
        { Reason: ChessEndReason.Timeout } => "Draw on time",
        { } => "Game over",
        _ when _engineMatchPaused => "Match paused",
        _ when _engineFailed => "Computer play paused",
        _ when IsComputerTurn => $"{TurnEngine?.Name} is thinking",
        _ when _game.IsInCheck => $"{TurnName} to move · in check",
        _ => $"{TurnName} to move"
    };

    public string Hint => _game.Outcome is { Reason: ChessEndReason.Timeout, Winner: null }
        ? "The opponent cannot checkmate from this position."
        : IsFinished ? "Start a new game to play again."
        : _settings.EngineMatch is not null ? $"{TurnName} to move."
        : IsComputerTurn ? $"You play {_settings.PlayerColor}."
        : SelectedSquare is null ? "Select a piece to see its legal moves."
        : $"Choose a destination for {SelectedSquare}.";

    public bool IsStarting { get; private set; } = true;

    public bool IsSettingsOpen { get; private set; }

    public AppearanceSettings? Appearance { get; private set; }

    private ComputerEngine? TurnEngine => FindEngine(_settings.EngineMatch is { } match
        ? (IsWhiteTurn ? match.WhiteEngineId : match.BlackEngineId)
        : ComputerEngine.StockfishId);

    private string TurnName => IsWhiteTurn ? "White" : "Black";

    private bool CanUseBoard => Profile is not null && !IsLoading && !IsFinished && !IsComputerTurn
        && !IsPromotionPending && !IsNewGamePending && !IsSavedGamesOpen && !IsProfilesOpen && !IsSettingsOpen;

    #endregion

    #region Methods

    public async Task InitializeAsync()
    {
        if (_initialized || IsLoading)
            return;

        Task minimumSplashTime = Task.Delay(TimeSpan.FromSeconds(2.5));
        _initialized = true;
        IsLoading = true;
        Publish();
        try
        {
            LocalProfileSelection selection = await _store.ReadProfilesAsync();
            Profiles = selection.Profiles;
            Profile = selection.Active;
            SavedGames = await _store.ReadUnfinishedAsync(Profile.Id);
            if (SavedGames.FirstOrDefault() is { } latest)
                Restore(latest);
            Appearance = await _store.ReadAppearanceAsync();
        }
        catch (Exception error)
        {
            ReportStorageError("Saved games and settings could not be loaded.", error);
        }
        finally
        {
            await minimumSplashTime;
            IsStarting = false;
            IsLoading = false;
            RunCurrentTurn();
            Publish();
        }
    }

    public void SetSettingsOpen(bool open)
    {
        IsSettingsOpen = open;
        if (open)
            PauseTurn();
        else
            RunCurrentTurn();

        Publish();
    }

    public async Task InstallStockfishAsync(CancellationToken cancellationToken)
    {
        if (_installStockfish is null || CanPlayComputer)
            return;

        ComputerEngine engine = await _installStockfish(cancellationToken);
        if (!CanPlayComputer)
        {
            _engines.Insert(0, engine);
            Publish();
        }
    }

    public async Task SaveAppearanceAsync(AppearanceSettings appearance)
    {
        await _store.SaveAppearanceAsync(appearance);
        Appearance = appearance;
        Publish();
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
        return Task.WhenAll(PersistAsync(), _engineJob);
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
        if (IsLoading && IsProfilesOpen)
            return;

        if (IsNewGamePending)
            IsNewGamePending = false;
        else if (IsSavedGamesOpen)
            IsSavedGamesOpen = false;
        else if (IsProfilesOpen)
            IsProfilesOpen = false;
        else if (IsPromotionPending)
            _promotionMoves = [];
        else
            SelectedSquare = null;

        Publish();
    }

    public void RequestNewGame()
    {
        if (IsLoading || Profile is null)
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
        _engineMatchPaused = false;
        if (settings.EngineMatch is not null)
            IsFlipped = false;
        else if (settings.ComputerOpponent)
            IsFlipped = settings.PlayerColor == ChessColor.Black;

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
        if (IsLoading || Profile is not { } profile)
            return;

        IsSavedGamesOpen = true;
        SavedGames = [];
        Publish();
        try
        {
            await PersistAsync();
            IReadOnlyList<ChessGameSave> saves = await _store.ReadUnfinishedAsync(profile.Id);
            if (IsSavedGamesOpen && Profile?.Id == profile.Id)
                SavedGames = saves;
        }
        catch (Exception error)
        {
            ReportStorageError("Saved games could not be loaded.", error);
        }

        Publish();
    }

    public void ResumeGame(ChessGameSave saved)
    {
        if (!IsSavedGamesOpen || IsLoading || !SavedGames.Any(game => game.Id == saved.Id))
            return;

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

    public void OpenProfiles()
    {
        if (IsLoading || Profile is null)
            return;

        ProfileError = null;
        IsProfilesOpen = true;
        Publish();
    }

    public Task CreateProfileAsync(string name) => SwitchProfileAsync(async () =>
    {
        LocalProfile profile = await _store.CreateProfileAsync(name);
        Profiles = Profiles.Append(profile).OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        return profile;
    });

    public Task SelectProfileAsync(LocalProfile profile)
    {
        if (profile.Id != Profile?.Id)
            return SwitchProfileAsync(() => Task.FromResult(profile));

        Cancel();
        return Task.CompletedTask;
    }

    private async Task SwitchProfileAsync(Func<Task<LocalProfile>> select)
    {
        if (IsLoading || !IsProfilesOpen)
            return;

        IsLoading = true;
        ProfileError = null;
        PauseTurn();
        Publish();
        try
        {
            if (!await PersistAsync())
            {
                ProfileError = "The current game could not be saved. Your profile has not changed.";
                return;
            }

            LocalProfile selected = await select();
            IReadOnlyList<ChessGameSave> saves = await _store.ReadUnfinishedAsync(selected.Id);
            await _store.SelectProfileAsync(selected.Id);

            Profile = selected;
            SavedGames = saves;
            ResetSessionForProfile();
            if (saves.FirstOrDefault() is { } latest)
            {
                try
                {
                    Restore(latest);
                }
                catch (Exception error)
                {
                    ReportStorageError("The most recent game could not be resumed. Other saved games are available.", error);
                }
            }
        }
        catch (ArgumentException error)
        {
            ProfileError = error.Message.Split('\n', 2)[0].TrimEnd();
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            ProfileError = "The profile could not be opened.";
        }
        finally
        {
            IsLoading = false;
            RunCurrentTurn();
            Publish();
        }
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

    public void ToggleEngineMatchPause()
    {
        if (!CanPauseEngineMatch)
            return;

        _engineMatchPaused = !_engineMatchPaused;
        if (_engineMatchPaused)
            PauseTurn();
        else
            RunCurrentTurn();

        _ = PersistAsync();
        Publish();
    }

    public ComputerEngine? FindEngine(string id) => Engines.FirstOrDefault(engine => engine.Id == id);

    public string DescribeGameMode(GameSettings settings)
    {
        if (settings.EngineMatch is { } match)
            return $"{EngineName(match.WhiteEngineId)} vs {EngineName(match.BlackEngineId)}";

        return settings.ComputerOpponent ? $"Stockfish · You play {settings.PlayerColor}" : "Local two-player";
    }

    private string EngineName(string id) => FindEngine(id)?.Name ?? (id == ComputerEngine.StockfishId ? "Stockfish" : id);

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
        if (!_legalMoves.Contains(move))
            return;

        bool wasRunning = _clock?.IsRunning == true;
        _clock?.Pause();
        if (CheckFlag())
            return;

        if (!_game.TryPlay(move))
        {
            if (wasRunning)
                _clock?.Start();

            return;
        }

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
        if (!_active || Profile is null || IsLoading || IsSettingsOpen || IsFinished || _engineFailed || _engineMatchPaused || CheckFlag())
            return;

        ComputerEngine? engine = IsComputerTurn ? TurnEngine : null;
        if (IsComputerTurn && engine is null)
        {
            FailComputer(null);
            return;
        }

        _clock?.Start();
        if (engine is not null && _search is null)
            _engineJob = PlayComputerAsync(engine, _engineJob);
    }

    private async Task PlayComputerAsync(ComputerEngine engine, Task previousJob)
    {
        using CancellationTokenSource search = new();
        _search = search;
        try
        {
            await previousJob;
            search.Token.ThrowIfCancellationRequested();
            if (_settings.EngineMatch is not null && _clock is null)
                await Task.Delay(TimeSpan.FromMilliseconds(600), search.Token);

            string reply = await engine.FindMove(_played.ToArray(), search.Token);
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
                FailComputer(engine);
            }
        }
        finally
        {
            if (_search == search)
                _search = null;
        }
    }

    private void FailComputer(ComputerEngine? engine)
    {
        _engineFailed = true;
        _clock?.Pause();
        Notice = engine is null ? $"The engine for {TurnName} is unavailable on this device."
            : $"{engine.Name} could not move. Select Retry engine to try again.";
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
        _engineMatchPaused = saved.EngineMatchPaused && _settings.EngineMatch is not null;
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
        IsProfilesOpen = false;
        _engineFailed = false;
        SelectedSquare = null;
        LastMove = null;
        _promotionMoves = [];
    }

    private void ResetSessionForProfile()
    {
        _game = new(_createBoard());
        _id = Guid.NewGuid();
        _settings = new(ChessTimeControl.Untimed, false);
        _engineMatchPaused = false;
        _clock = null;
        _played.Clear();
        _moves.Clear();
        IsFlipped = false;
        Notice = null;
        ResetBoardUi();
        ReadPosition();
    }

    private async Task<bool> PersistAsync()
    {
        if (Profile is not { } profile || _played.Count == 0 && _clock is null
            && !_settings.ComputerOpponent && _settings.EngineMatch is null)
        {
            return true;
        }

        _lastCheckpoint = Stopwatch.GetTimestamp();
        ChessGameSave save = new(_id, DateTimeOffset.UtcNow, _settings, _played.ToArray(),
            _clock?.Reading, _game.Outcome, IsFlipped, _engineMatchPaused);
        try
        {
            await _store.SaveAsync(profile.Id, save);
            return true;
        }
        catch (Exception error)
        {
            ReportStorageError("The game could not be saved.", error);
            Publish();
            return false;
        }
    }

    private void ReportStorageError(string message, Exception error)
    {
        Debug.WriteLine(error);
        Notice = message;
    }

    private static ChessClock? CreateClock(GameSettings settings, ChessColor turn, ClockReading? reading = null)
        => settings.TimeControl == ChessTimeControl.Untimed
            ? null : new ChessClock(settings.TimeControl, turn, reading, custom: settings.CustomClock);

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
