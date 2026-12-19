using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using BlunderKind.Application;
using BlunderKind.Domain;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private static readonly StockfishStrengthOption _standardStockfish = new("StockfishStandard");
    private static readonly StockfishStrengthOption _customStrength = new("CustomStrength");
    private CancellationTokenSource? _eloProbe;
    private int _preferredElo = StockfishEloSettings.DefaultTarget;
    private string? _pendingStartingFen;

    private static readonly string[] _gameModes =
    [
        Translate("LocalTwoPlayer"), Translate("PlayAgainstStockfish"),
        Translate("ComputerVsComputer"), Translate("PlayAgainstALocalEngine")
    ];

    private enum StartingPositionChoice
    {
        Standard,
        MaterialOdds,
        Opening,
        Chess960
    }

    private enum GameModeChoice
    {
        Local,
        Stockfish,
        EngineMatch,
        LocalEngine
    }

    private static readonly string[] _bonusTypes = [Translate("None"), Translate("FischerIncrement"), Translate("Delay")];

    private void ConfigureNewGameControls()
    {
        DecisionOverlay.GameOptions.StartingPositionPicker.ItemsSource = new[] { Translate("Standard"), Translate("MaterialOdds"), Translate("OpeningPosition"), "Chess960" };
        DecisionOverlay.GameOptions.OpeningPositionPicker.ItemsSource = OpeningPosition.All;
        DecisionOverlay.GameOptions.OpeningPositionPicker.SelectionChanged += (_, _) => RefreshStartingPosition();
        DecisionOverlay.GameOptions.OddsPiecePicker.ItemsSource = Enum.GetValues<OddsPiece>();
        DecisionOverlay.GameOptions.OddsSidePicker.ItemsSource = Enum.GetValues<ChessColor>();
        DecisionOverlay.GameOptions.OddsPiecePicker.ItemTemplate = new FuncDataTemplate<OddsPiece>((piece, _) =>
            new TextBlock { Text = Translate(piece.ToString()) });
        DecisionOverlay.GameOptions.OddsSidePicker.ItemTemplate = new FuncDataTemplate<ChessColor>((color, _) =>
            new TextBlock { Text = ColorName(color) });
        DecisionOverlay.GameOptions.StartingPositionPicker.SelectionChanged += (_, _) => RefreshStartingPosition();
        DecisionOverlay.GameOptions.OddsPiecePicker.SelectionChanged += (_, _) => RefreshStartingPosition();
        DecisionOverlay.GameOptions.OddsSidePicker.SelectionChanged += (_, _) => RefreshStartingPosition();
        DecisionOverlay.GameOptions.PlayRulesPicker.ItemsSource = new[] { Translate("Practice"), Translate("Unassisted") };
        DecisionOverlay.GameOptions.PlayRulesPicker.SelectionChanged += (_, _) => RefreshPlayRulesHelp();
        DecisionOverlay.GameOptions.BonusPicker.ItemsSource = _bonusTypes;
        DecisionOverlay.GameOptions.TimeControlPicker.SelectionChanged += (_, _) => RefreshGameOptions();
        DecisionOverlay.GameOptions.BonusPicker.SelectionChanged += (_, _) => RefreshGameOptions();
        DecisionOverlay.GameOptions.ModePicker.ItemsSource = _gameModes;
        DecisionOverlay.GameOptions.OpponentPicker.ItemsSource = StockfishOpponent.All.Cast<object>().Concat([_standardStockfish, _customStrength]);
        DecisionOverlay.GameOptions.OpponentPicker.SelectionChanged += async (_, _) =>
        {
            RefreshOpponentPreview();
            await RefreshEloOptionsAsync();
        };

        DecisionOverlay.GameOptions.ModePicker.SelectionChanged += (_, _) => RefreshGameOptions();
    }

    private void PlayStudyPosition_Click(object? sender, RoutedEventArgs e)
    {
        if (_study is not { } study)
            return;

        try
        {
            _pendingStartingFen = Model.ValidateCustomStart(study.Current.Position.Fen);
            CloseStudy();
            Model.RequestNewGame();
        }
        catch (FormatException error)
        {
            AnalysisPage.StudyPlayError.Text = LessonText.Translate(error.Message);
            AnalysisPage.StudyPlayError.IsVisible = true;
        }
    }

    private void SetGameOptions()
    {
        DecisionOverlay.GameOptions.Chess960Index.Value = Random.Shared.Next(Chess960Start.PositionCount);
        DecisionOverlay.GameOptions.OddsPiecePicker.SelectedItem = OddsPiece.Knight;
        DecisionOverlay.GameOptions.OddsSidePicker.SelectedItem = ChessColor.Black;
        DecisionOverlay.GameOptions.StartingPositionPicker.SelectedIndex = (int)StartingPositionChoice.Standard;
        DecisionOverlay.GameOptions.OpeningPositionPicker.SelectedItem = OpeningPosition.All[0];
        RefreshStartingPosition();
        ComputerEngine[] engines = [.. Model.Engines];
        DecisionOverlay.GameOptions.WhiteEnginePicker.ItemsSource = engines;
        DecisionOverlay.GameOptions.BlackEnginePicker.ItemsSource = engines;
        GameSettings settings = Model.Settings;
        ComputerEngine[] opponents = [.. engines.Where(engine => engine.Id != ComputerEngine.StockfishId)];
        DecisionOverlay.GameOptions.LocalEnginePicker.ItemsSource = opponents;
        DecisionOverlay.GameOptions.LocalEnginePicker.SelectedItem = opponents.FirstOrDefault(engine => engine.Id == settings.ComputerEngineId)
            ?? (opponents.Length > 0 ? opponents[0] : null);
        DecisionOverlay.GameOptions.PlayRulesPicker.SelectedIndex = settings.EngineMatch is null && settings.Rules == PlayRules.Unassisted ? 1 : 0;
        RefreshPlayRulesHelp();
        DecisionOverlay.GameOptions.TimeControlPicker.SelectedItem = _timeOptions.First(option => option.Control == settings.TimeControl);
        GameModeChoice mode = settings.EngineMatch is not null ? GameModeChoice.EngineMatch
            : !settings.ComputerOpponent ? GameModeChoice.Local
            : settings.ComputerEngineId is not null ? GameModeChoice.LocalEngine : GameModeChoice.Stockfish;
        DecisionOverlay.GameOptions.ModePicker.SelectedIndex = (int)mode;
        DecisionOverlay.GameOptions.OpponentPicker.SelectedItem = null;
        _preferredElo = settings.StockfishElo?.TargetElo ?? StockfishEloSettings.DefaultTarget;
        DecisionOverlay.GameOptions.OpponentPicker.SelectedItem = settings switch
        {
            { StockfishElo: not null } => _customStrength,
            { ComputerOpponent: true } => (object?)StockfishOpponent.Find(settings.OpponentId) ?? _standardStockfish,
            _ => StockfishOpponent.All[0]
        };
        DecisionOverlay.GameOptions.WhiteEnginePicker.SelectedItem = settings.EngineMatch is { } match ? Model.FindEngine(match.WhiteEngineId)
            : (Model.Engines.Count > 0 ? Model.Engines[0] : null);
        DecisionOverlay.GameOptions.BlackEnginePicker.SelectedItem = settings.EngineMatch is { } other ? Model.FindEngine(other.BlackEngineId)
            : (Model.Engines.Count > 0 ? Model.Engines[0] : null);
        if (settings.PlayerColor == ChessColor.Black)
            DecisionOverlay.GameOptions.PlayBlack.IsChecked = true;
        else
            DecisionOverlay.GameOptions.PlayWhite.IsChecked = true;

        CustomClockSettings clock = settings.CustomClock ?? new CustomClockSettings(600);
        DecisionOverlay.GameOptions.CustomMinutes.Text = (clock.InitialSeconds / 60).ToString(CultureInfo.InvariantCulture);
        DecisionOverlay.GameOptions.CustomSeconds.Text = (clock.InitialSeconds % 60).ToString(CultureInfo.InvariantCulture);
        DecisionOverlay.GameOptions.BonusPicker.SelectedIndex = clock.IncrementSeconds > 0 ? 1 : clock.DelaySeconds > 0 ? 2 : 0;
        DecisionOverlay.GameOptions.BonusSeconds.Text = Math.Max(clock.IncrementSeconds, clock.DelaySeconds).ToString(CultureInfo.InvariantCulture);
        DecisionOverlay.GameOptions.NewGameError.IsVisible = false;
        RefreshGameOptions();
    }

    private StartingPositionChoice SelectedStart => _pendingStartingFen is null
        ? (StartingPositionChoice)DecisionOverlay.GameOptions.StartingPositionPicker.SelectedIndex : StartingPositionChoice.Standard;

    private bool WantsMaterialOdds => SelectedStart == StartingPositionChoice.MaterialOdds;

    private bool WantsOpeningPosition => SelectedStart == StartingPositionChoice.Opening;

    private bool WantsChess960 => SelectedStart == StartingPositionChoice.Chess960;

    private void RandomizeChess960_Click(object? sender, RoutedEventArgs e)
        => DecisionOverlay.GameOptions.Chess960Index.Value = Random.Shared.Next(Chess960Start.PositionCount);

    private MaterialOdds? ReadMaterialOdds() => WantsMaterialOdds && DecisionOverlay.GameOptions.OddsPiecePicker.SelectedItem is OddsPiece piece
        && DecisionOverlay.GameOptions.OddsSidePicker.SelectedItem is ChessColor side ? new(piece, side) : null;

    private void RefreshStartingPosition()
    {
        DecisionOverlay.GameOptions.StartingPositionOptions.IsVisible = _pendingStartingFen is null;
        DecisionOverlay.GameOptions.MaterialOddsOptions.IsVisible = WantsMaterialOdds;
        DecisionOverlay.GameOptions.OpeningPositionOptions.IsVisible = WantsOpeningPosition;
        DecisionOverlay.GameOptions.Chess960Options.IsVisible = WantsChess960;
        OpeningStart? opening = WantsOpeningPosition && DecisionOverlay.GameOptions.OpeningPositionPicker.SelectedItem is OpeningPosition selected
            ? Model.ReadOpeningStart(selected) : null;
        DecisionOverlay.GameOptions.OpeningPositionHelp.Text = opening is null ? null
            : Translate("OpeningStartHint", opening.Notation, SideName(opening.Position.SideToMove));
        DecisionOverlay.GameOptions.MaterialOddsHelp.Text = ReadMaterialOdds() is { } odds
            ? Translate("OddsStartHint", DescribeOdds(odds), odds.MissingSquare)
            : null;
    }

    private void RefreshGameOptions()
    {
        DecisionOverlay.GameOptions.CustomClockOptions.IsVisible = DecisionOverlay.GameOptions.TimeControlPicker.SelectedItem is TimeOption { Control: ChessTimeControl.Custom };
        DecisionOverlay.GameOptions.BonusAmount.IsVisible = DecisionOverlay.GameOptions.BonusPicker.SelectedIndex > 0;
        GameModeChoice mode = (GameModeChoice)DecisionOverlay.GameOptions.ModePicker.SelectedIndex;
        bool stockfishAvailable = mode == GameModeChoice.Stockfish && Model.CanPlayComputer;
        bool localEngineAvailable = mode == GameModeChoice.LocalEngine && DecisionOverlay.GameOptions.LocalEnginePicker.SelectedItem is ComputerEngine;
        DecisionOverlay.GameOptions.PlayRulesOptions.IsVisible = mode != GameModeChoice.EngineMatch;
        DecisionOverlay.GameOptions.LocalEngineOptions.IsVisible = localEngineAvailable;
        DecisionOverlay.GameOptions.ColorOptions.IsVisible = stockfishAvailable || localEngineAvailable;
        DecisionOverlay.GameOptions.OpponentOptions.IsVisible = stockfishAvailable;
        DecisionOverlay.GameOptions.EngineOptions.IsVisible = mode == GameModeChoice.EngineMatch && Model.Engines.Count > 0;
        DecisionOverlay.GameOptions.ComputerUnavailable.IsVisible = (mode == GameModeChoice.Stockfish && !Model.CanPlayComputer)
            || (mode == GameModeChoice.EngineMatch && Model.Engines.Count == 0)
            || (mode == GameModeChoice.LocalEngine && !localEngineAvailable);
        DecisionOverlay.GameOptions.EngineSettingsButton.IsVisible = DecisionOverlay.GameOptions.ComputerUnavailable.IsVisible;
        LayoutNewGame(Bounds.Width);
    }

    private void RefreshPlayRulesHelp()
    {
        DecisionOverlay.GameOptions.PlayRulesHelp.Text = DecisionOverlay.GameOptions.PlayRulesPicker.SelectedIndex == 1
            ? Translate("UnassistedHelp")
            : Translate("PracticeHelp");
    }

    private bool TryReadGameOptions([NotNullWhen(true)] out GameSettings? settings)
    {
        settings = null;
        DecisionOverlay.GameOptions.NewGameError.IsVisible = false;
        if (DecisionOverlay.GameOptions.TimeControlPicker.SelectedItem is not TimeOption option)
            return false;

        MaterialOdds? odds = ReadMaterialOdds();
        if (WantsMaterialOdds && odds is null)
        {
            ShowNewGameError(Translate("ChooseAPieceAndTheSideGivingOdds"));
            return false;
        }

        OpeningPosition? opening = WantsOpeningPosition ? DecisionOverlay.GameOptions.OpeningPositionPicker.SelectedItem as OpeningPosition : null;
        if (WantsOpeningPosition && opening is null)
        {
            ShowNewGameError(Translate("ChooseAnOpeningPosition"));
            return false;
        }

        int? chess960Index = null;
        if (WantsChess960)
        {
            if (DecisionOverlay.GameOptions.Chess960Index.Value is not decimal value || value < 0 || value >= Chess960Start.PositionCount
                || value != decimal.Truncate(value))
            {
                ShowNewGameError(Translate("EnterAChess960PositionNumberFrom0To959"));
                return false;
            }

            chess960Index = (int)value;
        }

        string? startingFen = chess960Index is int index ? Chess960Start.CreateFen(index)
            : opening is not null ? Model.ReadOpeningStart(opening).Position.Fen
            : odds?.CreateStartingFen() ?? _pendingStartingFen;
        CustomClockSettings? clock = null;
        if (option.Control == ChessTimeControl.Custom)
        {
            if (!TryReadSeconds(DecisionOverlay.GameOptions.CustomMinutes.Text, CustomClockSettings.MaximumMinutes, out int minutes)
                || !TryReadSeconds(DecisionOverlay.GameOptions.CustomSeconds.Text, 59, out int seconds)
                || minutes * 60 + seconds is < 1 or > CustomClockSettings.MaximumMinutes * 60)
            {
                ShowNewGameError(Translate("SetABaseTimeBetween1SecondAnd180Minutes"));
                return false;
            }

            int bonus = 0;
            if (DecisionOverlay.GameOptions.BonusPicker.SelectedIndex > 0
                && !TryReadSeconds(DecisionOverlay.GameOptions.BonusSeconds.Text, CustomClockSettings.MaximumBonusSeconds, out bonus))
            {
                ShowNewGameError(Translate("Enter0To120SecondsOfExtraTime"));
                return false;
            }

            clock = new(minutes * 60 + seconds,
                incrementSeconds: DecisionOverlay.GameOptions.BonusPicker.SelectedIndex == 1 ? bonus : 0,
                delaySeconds: DecisionOverlay.GameOptions.BonusPicker.SelectedIndex == 2 ? bonus : 0);
        }

        GameModeChoice mode = (GameModeChoice)DecisionOverlay.GameOptions.ModePicker.SelectedIndex;
        if (startingFen is not null && mode == GameModeChoice.Stockfish
            && Model.FindEngine(ComputerEngine.StockfishId) is { FromPosition: null })
        {
            ShowNewGameError(Translate("ThisStockfishBuildCannotPlayFromACustomPosition"));
            return false;
        }

        if (mode == GameModeChoice.EngineMatch)
        {
            if (DecisionOverlay.GameOptions.WhiteEnginePicker.SelectedItem is not ComputerEngine white || DecisionOverlay.GameOptions.BlackEnginePicker.SelectedItem is not ComputerEngine black)
            {
                ShowNewGameError(Model.Engines.Count == 0 ? Translate("NoChessEnginesAreAvailableInThisInstallation")
                    : Translate("ChooseAnEngineForWhiteAndBlack"));
                return false;
            }

            if (startingFen is not null && (white.FromPosition is null || black.FromPosition is null))
            {
                ShowNewGameError(Translate("BothEnginesMustSupportCustomStartingPositions"));
                return false;
            }

            settings = new(option.Control, false, CustomClock: clock, EngineMatch: new(white.Id, black.Id), Rules: PlayRules.Unassisted)
            {
                StartingFen = startingFen,
                Chess960Index = chess960Index,
                Odds = odds,
                OpeningId = opening?.Id
            };
            return true;
        }

        ComputerEngine? localEngine = null;
        if (mode == GameModeChoice.LocalEngine)
        {
            localEngine = DecisionOverlay.GameOptions.LocalEnginePicker.SelectedItem as ComputerEngine;
            if (localEngine is null)
            {
                ShowNewGameError(Translate("LocalEngineMissing"));
                return false;
            }

            if (startingFen is not null && localEngine.FromPosition is null)
            {
                ShowNewGameError(Translate("ThisEngineCannotPlayFromACustomPosition"));
                return false;
            }
        }

        bool stockfish = mode == GameModeChoice.Stockfish;
        if (stockfish && !Model.CanPlayComputer)
        {
            ShowNewGameError(Translate("StockfishIsUnavailableInThisInstallation"));
            return false;
        }

        ComputerColorChoice color = (DecisionOverlay.GameOptions.PlayBlack.IsChecked, DecisionOverlay.GameOptions.PlayRandom.IsChecked) switch
        {
            (true, _) => ComputerColorChoice.Black,
            (_, true) => ComputerColorChoice.Random,
            _ => ComputerColorChoice.White
        };

        StockfishEloSettings? elo = null;
        if (stockfish && ReferenceEquals(DecisionOverlay.GameOptions.OpponentPicker.SelectedItem, _customStrength))
        {
            if (DecisionOverlay.GameOptions.EloPicker.SelectedItem is not int target)
            {
                ShowNewGameError(Translate("SelectAnAvailableEloTargetOrChooseAnotherOpponent"));
                return false;
            }

            elo = new StockfishEloSettings(target);
        }

        string? opponentId = stockfish && DecisionOverlay.GameOptions.OpponentPicker.SelectedItem is StockfishOpponent opponent ? opponent.Id : null;
        settings = GameSettings.ForNewGame(option.Control, stockfish || localEngine is not null, color, clock) with
        {
            StartingFen = startingFen,
            Chess960Index = chess960Index,
            Odds = odds,
            OpeningId = opening?.Id,
            ComputerEngineId = localEngine?.Id,
            OpponentId = opponentId,
            StockfishElo = elo,
            OpponentVersion = opponentId is null ? 0 : StockfishOpponent.CurrentVersion,
            Rules = DecisionOverlay.GameOptions.PlayRulesPicker.SelectedIndex == 1 ? PlayRules.Unassisted : PlayRules.Practice
        };
        return true;
    }

    private async Task RefreshEloOptionsAsync()
    {
        if (DecisionOverlay.GameOptions.EloPicker.SelectedItem is int previous)
            _preferredElo = previous;

        _eloProbe?.Cancel();
        DecisionOverlay.GameOptions.CustomStrengthOptions.IsVisible = ReferenceEquals(DecisionOverlay.GameOptions.OpponentPicker.SelectedItem, _customStrength);
        DecisionOverlay.GameOptions.EloPicker.ItemsSource = null;
        DecisionOverlay.GameOptions.EloPicker.IsEnabled = false;
        if (!DecisionOverlay.GameOptions.CustomStrengthOptions.IsVisible)
            return;

        if (Model.FindEngine(ComputerEngine.StockfishId)?.EloControl is not { } eloControl)
        {
            DecisionOverlay.GameOptions.EloHelp.Text = Translate("ThisStockfishBuildDoesNotOfferCustomStrength");
            return;
        }

        using CancellationTokenSource probe = new();
        _eloProbe = probe;
        DecisionOverlay.GameOptions.EloHelp.Text = Translate("CheckingTheLocalStockfishBuild");
        try
        {
            StockfishEloRange? range = await eloControl.ReadRange(probe.Token);
            if (probe.IsCancellationRequested)
                return;

            const int step = StockfishEloSettings.TargetIncrement;
            int[] targets = [.. Enumerable.Range(StockfishEloSettings.MinimumTarget / step,
                (StockfishEloSettings.MaximumTarget - StockfishEloSettings.MinimumTarget) / step + 1)
                .Select(value => value * step)
                .Where(value => range?.Contains(value) == true)];
            DecisionOverlay.GameOptions.EloPicker.ItemsSource = targets;
            if (targets.Length == 0)
            {
                DecisionOverlay.GameOptions.EloHelp.Text = Translate("ThisStockfishBuildDoesNotOfferASupportedEloTarget");
                return;
            }

            DecisionOverlay.GameOptions.EloPicker.SelectedItem = targets.Contains(_preferredElo) ? _preferredElo : targets[0];
            DecisionOverlay.GameOptions.EloPicker.IsEnabled = true;
            DecisionOverlay.GameOptions.EloHelp.Text = Translate("StockfishStrengthTargetUnratedGame");
        }
        catch (OperationCanceledException) when (probe.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            if (!probe.IsCancellationRequested)
                DecisionOverlay.GameOptions.EloHelp.Text = Translate("StockfishStrengthCheckFailed");
        }
        finally
        {
            if (ReferenceEquals(_eloProbe, probe))
                _eloProbe = null;
        }
    }

    private void RefreshOpponentPreview()
    {
        StockfishOpponent? opponent = DecisionOverlay.GameOptions.OpponentPicker.SelectedItem as StockfishOpponent;
        DecisionOverlay.GameOptions.OpponentPreview.IsVisible = opponent is not null;
        DecisionOverlay.GameOptions.OpponentPreviewPortrait.Source = opponent is null ? null : Artwork($"Opponents/{opponent.Id}.jpg");
        DecisionOverlay.GameOptions.OpponentPreviewName.Text = opponent?.Name;
        DecisionOverlay.GameOptions.OpponentPreviewDifficulty.Text = opponent is null ? null
            : $"{LessonText.DescribeOpponent(opponent)} · {Translate("SuggestedPlayerElo", LessonText.Translate(opponent.SuggestedElo))}";
        DecisionOverlay.GameOptions.OpponentPreviewStyle.Text = opponent is null ? null : DescribeOpponentStyle(opponent.Style);
    }

    private void LayoutNewGame(double width)
    {
        if (width <= 32)
            return;

        bool wide = Model.IsNewGamePending && DecisionOverlay.GameOptions.OpponentOptions.IsVisible && width >= 750;
        DecisionOverlay.DecisionPanel.MaxWidth = wide ? 810 : Model.IsNewGamePending ? 470 : 380;
        DecisionOverlay.DecisionPanel.Width = Math.Min(width - 32, DecisionOverlay.DecisionPanel.MaxWidth);
        DecisionOverlay.GameOptions.NewGameLayout.ColumnDefinitions = [with(wide ? "3*,2*" : "*")];
        DecisionOverlay.GameOptions.NewGameLayout.RowDefinitions = [with(wide ? "Auto" : "Auto,Auto")];
        Grid.SetColumn(DecisionOverlay.GameOptions.MatchRules, wide ? 1 : 0);
        Grid.SetRow(DecisionOverlay.GameOptions.MatchRules, wide ? 0 : 1);
        DecisionOverlay.GameOptions.OpponentPortraitFrame.Width = DecisionOverlay.GameOptions.OpponentPortraitFrame.Height = wide ? 146 : width >= 390 ? 112 : 96;
    }

    private void BrowseOpponent_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string direction } || DecisionOverlay.GameOptions.OpponentPicker.SelectedItem is not StockfishOpponent current)
            return;

        IReadOnlyList<StockfishOpponent> opponents = StockfishOpponent.All;
        int offset = direction == "-1" ? -1 : 1;
        int index = Array.IndexOf([.. opponents], current);
        DecisionOverlay.GameOptions.OpponentPicker.SelectedItem = opponents[(index + offset + opponents.Count) % opponents.Count];
    }

    private static string DescribeOpponentStyle(OpponentStyle style) => LessonText.Translate(style switch
    {
        OpponentStyle.Blunderer => "Considers many moves with a shallow search, leaving room for mistakes.",
        OpponentStyle.Opportunist => "Looks for chances to capture valuable pieces, even when quieter moves are available.",
        OpponentStyle.Gambler => "Pushes forward and heads for the center, accepting more risk.",
        OpponentStyle.Solid => "Brings out knights and bishops and looks for chances to castle.",
        OpponentStyle.Tactician => "Favors promising captures with smaller pieces and looks for promotions.",
        OpponentStyle.Strategist => "Favors central activity and rooks on open files among close alternatives.",
        _ => string.Empty
    });

    private void ShowNewGameError(string message)
    {
        DecisionOverlay.GameOptions.NewGameError.Text = message;
        DecisionOverlay.GameOptions.NewGameError.IsVisible = true;
        DecisionOverlay.DecisionScroll.ScrollToEnd();
    }

    private sealed record StockfishStrengthOption(string ResourceKey)
    {
        public override string ToString() => Translate(ResourceKey);
    }

    private static bool TryReadSeconds(string? text, int maximum, out int value)
        => int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= maximum;

    private static string DescribeTimeControl(GameSettings settings)
    {
        if (settings.TimeControl != ChessTimeControl.Custom || settings.CustomClock is not { } clock)
            return _timeOptions.FirstOrDefault(option => option.Control == settings.TimeControl)?.Label ?? Translate("TimeControl");

        string baseTime = $"{clock.InitialSeconds / 60}:{clock.InitialSeconds % 60:D2}";
        string bonus = clock.IncrementSeconds > 0 ? $" + {clock.IncrementSeconds} sec"
            : clock.DelaySeconds > 0 ? $" + {clock.DelaySeconds} sec delay" : string.Empty;
        return $"{baseTime}{bonus}";
    }
}
