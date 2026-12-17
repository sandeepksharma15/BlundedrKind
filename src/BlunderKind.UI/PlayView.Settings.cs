using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private static readonly LastMoveIndicatorOption[] _lastMoveIndicatorOptions =
    [
        new(LastMoveIndicator.SquaresAndArrow, Translate("SquaresAndArrow")),
        new(LastMoveIndicator.Squares, Translate("ColoredSquares")),
        new(LastMoveIndicator.Arrow, Translate("Arrow")),
        new(LastMoveIndicator.Circles, Translate("FadedCircles"))
    ];

    private static readonly PieceInputOption[] _pieceInputOptions =
    [
        new(PieceInputMode.ClickAndDrag, Translate("ClickTapOrDrag")),
        new(PieceInputMode.ClickOrTap, Translate("ClickOrTapOnly")),
        new(PieceInputMode.DragOnly, Translate("DragOnly"))
    ];

    private readonly Dictionary<string, Bitmap> _artwork = [];
    private readonly Dictionary<string, IBrush> _tileBrushes = [];
    private ThemeCatalog? _themes;
    private BoardTheme? _boardTheme;
    private PieceTheme? _pieceTheme;
    private bool _savingAppearance;
    private CancellationTokenSource? _checkingEngines;
    private CancellationTokenSource? _downloadingStockfish;
    private CancellationTokenSource? _addingEngine;

    private ThemeCatalog Themes => _themes ??= ThemeCatalog.Load();

    private void ConfigureSettings()
    {
        BoardThemeChoice.ItemsSource = Themes.Boards;
        PieceThemeChoice.ItemsSource = Themes.PieceSets;
        LastMoveIndicatorChoice.ItemsSource = _lastMoveIndicatorOptions;
        MuteGameplaySounds.IsVisible = Model.SupportsGameplaySounds;
        PieceInputChoice.ItemsSource = _pieceInputOptions;
        PieceInputChoice.SelectionChanged += (_, _) => AppearanceEdited();
        AnimatePieceMoves.IsCheckedChanged += (_, _) => AppearanceEdited();
        MuteGameplaySounds.IsCheckedChanged += (_, _) => AppearanceEdited();
        LastMoveIndicatorChoice.SelectionChanged += (_, _) => AppearanceEdited();
        BoardThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();
        PieceThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();
    }

    private void RefreshEngineSettings()
    {
        EngineAvailability.Text = Model.Engines.Count == 0 ? Translate("NoEnginesAreInstalled")
            : $"Available: {string.Join(", ", Model.Engines.Select(engine => engine.Name))}";
        DownloadStockfishButton.IsVisible = Model.CanInstallStockfish || _downloadingStockfish is not null;
        DownloadStockfishButton.Content = _downloadingStockfish is null ? Translate("DownloadStockfish") : Translate("CancelDownload");
        DownloadStockfishButton.IsEnabled = _checkingEngines is null && _addingEngine is null;
        CheckEnginesButton.IsEnabled = _checkingEngines is null && _downloadingStockfish is null && _addingEngine is null;
        AddEngineButton.IsVisible = Model.CanAddEngine;
        AddEngineButton.IsEnabled = CheckEnginesButton.IsEnabled;
        EngineExecutablePath.IsVisible = Model.CanAddEngine && OperatingSystem.IsLinux();
        EngineExecutablePath.IsEnabled = AddEngineButton.IsEnabled;
        AddEngineButton.Content = EngineExecutablePath.IsVisible ? Translate("AddUCIEngine") : Translate("BrowseForUciEngine");
        GetBerserkLink.IsVisible = OperatingSystem.IsWindows() && Model.CanAddEngine && Model.FindEngine(ComputerEngine.BerserkId) is null;
        EngineUpdateHelp.Text = OperatingSystem.IsAndroid()
            ? "Install or update the BlunderKind APK with engines to get Stockfish and Berserk."
            : Model.CanInstallStockfish ? "Download Stockfish 19 (about 81 MB) or add a trusted UCI executable."
                : Model.CanAddEngine ? "Add a trusted UCI executable and keep it in its original folder."
                : "Engine availability depends on your installation.";
    }

    private void ApplyAppearance()
    {
        BoardTheme board = Themes.Board(Model.Appearance);
        if (board != _boardTheme)
        {
            _boardTheme = board;
            IBrush light = TileBrush(board.Light);
            IBrush dark = TileBrush(board.Dark);
            for (int index = 0; index < _squares.Length; index++)
                _squares[index].Button.Background = (index / 8 + index % 8) % 2 == 0 ? light : dark;
        }

        PieceTheme pieces = Themes.Pieces(Model.Appearance);
        if (pieces != _pieceTheme)
        {
            _pieceTheme = pieces;
            BrandPiece.Source = PieceImage('n');
        }
    }

    private void RefreshThemePreview()
    {
        if (BoardThemeChoice.SelectedItem is not BoardTheme board || PieceThemeChoice.SelectedItem is not PieceTheme pieces)
            return;

        PreviewLight.Background = PreviewLightSecond.Background = TileBrush(board.Light);
        PreviewDark.Background = PreviewDarkSecond.Background = TileBrush(board.Dark);
        PreviewBlack.Source = PieceImage(pieces, 'n');
        PreviewWhite.Source = PieceImage(pieces, 'N');
        AppearanceEdited();
    }

    private void AppearanceEdited()
    {
        AppearanceMessage.IsVisible = false;
        UpdateAppearanceSave();
    }

    private void UpdateAppearanceSave()
    {
        SaveAppearanceButton.IsEnabled = Model.IsSettingsOpen && !_savingAppearance
            && BoardThemeChoice.SelectedItem is BoardTheme board && PieceThemeChoice.SelectedItem is PieceTheme pieces
            && LastMoveIndicatorChoice.SelectedItem is LastMoveIndicatorOption indicator
            && PieceInputChoice.SelectedItem is PieceInputOption input
            && (board != Themes.Board(Model.Appearance) || pieces != Themes.Pieces(Model.Appearance)
                || indicator.Value != CurrentLastMoveIndicator || input.Value != CurrentPieceInput
                || (AnimatePieceMoves.IsChecked == true) != PieceSlidesEnabled
                || (MuteGameplaySounds.IsChecked == true) != Model.GameplaySoundsMuted);
    }

    private LastMoveIndicator CurrentLastMoveIndicator
        => Model.Appearance?.LastMoveIndicator ?? LastMoveIndicator.SquaresAndArrow;

    private PieceInputMode CurrentPieceInput => Model.Appearance?.PieceInput ?? PieceInputMode.ClickAndDrag;

    private bool PieceSlidesEnabled => Model.Appearance?.AnimatePieceMoves == true;

    private Bitmap? PieceImage(char piece) => _pieceTheme is { } theme && piece != '\0' ? PieceImage(theme, piece) : null;

    private Bitmap PieceImage(PieceTheme theme, char piece)
        => Artwork(theme.Artwork(char.IsUpper(piece) ? "white" : "black", PieceKind(piece)));

    private IBrush TileBrush(string path)
    {
        if (!_tileBrushes.TryGetValue(path, out IBrush? brush))
        {
            brush = new ImageBrush { Source = Artwork(path), Stretch = Stretch.Fill };
            _tileBrushes.Add(path, brush);
        }

        return brush;
    }

    private Bitmap Artwork(string path)
    {
        if (!_artwork.TryGetValue(path, out Bitmap? bitmap))
        {
            using Stream stream = AssetLoader.Open(ThemeCatalog.ArtworkUri(path));
            bitmap = new Bitmap(stream);
            _artwork.Add(path, bitmap);
        }

        return bitmap;
    }

    private void Settings_Click(object? sender, RoutedEventArgs e)
    {
        Model.SetSettingsOpen(true);
        CloseSettingsButton.Focus();
    }

    private void OpenEngineSettings_Click(object? sender, RoutedEventArgs e)
    {
        Model.Cancel();
        Settings_Click(sender, e);
        Dispatcher.UIThread.Post(() =>
        {
            if (Model.IsSettingsOpen)
                (DownloadStockfishButton.IsVisible ? DownloadStockfishButton : CheckEnginesButton).BringIntoView();
        }, DispatcherPriority.Background);
    }

    private void RefreshSettings()
    {
        RefreshEngineSettings();
        RefreshBackupSettings();
        if (SettingsPage.IsVisible == Model.IsSettingsOpen)
            return;

        SettingsPage.IsVisible = Model.IsSettingsOpen;
        if (Model.IsSettingsOpen)
        {
            LoadAppearanceSettings();
            BackupStatus.Text = "";
            SettingsPage.Offset = default;
        }
        else
        {
            DiscardBackupSelection();
        }
    }

    private void LoadAppearanceSettings()
    {
        BoardThemeChoice.SelectedItem = Themes.Board(Model.Appearance);
        PieceThemeChoice.SelectedItem = Themes.Pieces(Model.Appearance);
        LastMoveIndicatorChoice.SelectedItem = _lastMoveIndicatorOptions.First(option => option.Value == CurrentLastMoveIndicator);
        MuteGameplaySounds.IsChecked = Model.GameplaySoundsMuted;
        PieceInputChoice.SelectedItem = _pieceInputOptions.First(option => option.Value == CurrentPieceInput);
        AnimatePieceMoves.IsChecked = PieceSlidesEnabled;
        AppearanceMessage.IsVisible = false;
        UpdateAppearanceSave();
    }

    private void CloseSettings_Click(object? sender, RoutedEventArgs e) => CloseSettings();

    private async void SettingsHome_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingAppearance || _transferringBackup)
            return;

        _homeDestination = null;
        _homeDestinationButton = null;
        HomePage.Offset = default;
        await Model.OpenHomeAsync();
        CloseSettings();
        FocusHomeAction();
    }

    private void CloseSettings()
    {
        if (_savingAppearance || _transferringBackup)
            return;

        _checkingEngines?.Cancel();
        _downloadingStockfish?.Cancel();
        _addingEngine?.Cancel();
        Model.SetSettingsOpen(false);
        (Model.IsHome ? HomeSettingsButton : SettingsButton).Focus();
    }

    private async void SaveAppearance_Click(object? sender, RoutedEventArgs e)
    {
        if (!SaveAppearanceButton.IsEnabled || BoardThemeChoice.SelectedItem is not BoardTheme board
            || PieceThemeChoice.SelectedItem is not PieceTheme pieces
            || LastMoveIndicatorChoice.SelectedItem is not LastMoveIndicatorOption indicator
            || PieceInputChoice.SelectedItem is not PieceInputOption input)
            return;

        _savingAppearance = true;
        RefreshBackupSettings();
        CloseSettingsButton.IsEnabled = SettingsHomeButton.IsEnabled = SaveAppearanceButton.IsEnabled = false;
        AppearanceMessage.IsVisible = false;
        SetAppearanceControlsEnabled(false);
        try
        {
            await Model.SaveAppearanceAsync(new(board.Id, pieces.Id)
            {
                LastMoveIndicator = indicator.Value,
                GameplaySoundsMuted = MuteGameplaySounds.IsChecked == true,
                PieceInput = input.Value,
                AnimatePieceMoves = AnimatePieceMoves.IsChecked == true
            });
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            AppearanceMessage.Text = Translate("AppearanceSaveError");
            AppearanceMessage.IsVisible = true;
        }
        finally
        {
            _savingAppearance = false;
            RefreshBackupSettings();
            CloseSettingsButton.IsEnabled = SettingsHomeButton.IsEnabled = true;
            SetAppearanceControlsEnabled(true);
            UpdateAppearanceSave();
        }
    }

    private void SetAppearanceControlsEnabled(bool enabled)
    {
        BoardThemeChoice.IsEnabled = PieceThemeChoice.IsEnabled = LastMoveIndicatorChoice.IsEnabled = enabled;
        PieceInputChoice.IsEnabled = AnimatePieceMoves.IsEnabled = MuteGameplaySounds.IsEnabled = enabled;
    }

    private sealed record PieceInputOption(PieceInputMode Value, string Label)
    {
        public override string ToString() => Label;
    }

    private async void AddEngine_Click(object? sender, RoutedEventArgs e)
    {
        if (!AddEngineButton.IsEnabled)
            return;

        using CancellationTokenSource registration = new();
        _addingEngine = registration;
        RefreshEngineSettings();
        try
        {
            string? path = EngineExecutablePath.IsVisible ? EngineExecutablePath.Text?.Trim() : null;
            if (EngineExecutablePath.IsVisible)
            {
                if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path))
                {
                    EngineUpdateMessage.Text = "Enter the full path to the UCI executable.";
                    return;
                }
            }
            else
            {
                if (TopLevel.GetTopLevel(this)?.StorageProvider is not { CanOpen: true } storage)
                    return;

                IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "Choose a trusted UCI engine",
                    FileTypeFilter = OperatingSystem.IsWindows()
                        ? [new FilePickerFileType("Windows engine") { Patterns = ["*.exe"] }]
                        : [FilePickerFileTypes.All]
                });
                path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
            }

            if (path is null || registration.IsCancellationRequested)
                return;

            EngineUpdateMessage.Text = "Checking the engine’s UCI support…";
            ComputerEngine engine = await Model.AddEngineAsync(path, registration.Token);
            EngineExecutablePath.Text = null;
            EngineUpdateMessage.Text = $"{engine.Name} is ready to play.";
        }
        catch (OperationCanceledException) when (registration.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            EngineUpdateMessage.Text = "This executable could not be started as a UCI engine.";
        }
        finally
        {
            _addingEngine = null;
            RefreshEngineSettings();
        }
    }

    private async void DownloadStockfish_Click(object? sender, RoutedEventArgs e)
    {
        if (_downloadingStockfish is { } activeDownload)
        {
            activeDownload.Cancel();
            return;
        }

        if (!Model.CanInstallStockfish || _checkingEngines is not null)
            return;

        using CancellationTokenSource download = new();
        _downloadingStockfish = download;
        RefreshEngineSettings();
        EngineUpdateMessage.Text = "Downloading and verifying Stockfish…";
        try
        {
            await Model.InstallStockfishAsync(download.Token);
            EngineUpdateMessage.Text = "Stockfish is ready. Choose Play against Stockfish in New game.";
        }
        catch (OperationCanceledException) when (download.IsCancellationRequested)
        {
            EngineUpdateMessage.Text = "Stockfish download cancelled.";
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            EngineUpdateMessage.Text = "Stockfish could not be installed. Check your connection and available storage, then try again.";
        }
        finally
        {
            _downloadingStockfish = null;
            RefreshEngineSettings();
        }
    }

    private sealed record LastMoveIndicatorOption(LastMoveIndicator Value, string Label)
    {
        public override string ToString() => Label;
    }

    private async void CheckEngines_Click(object? sender, RoutedEventArgs e)
    {
        if (_checkingEngines is not null || _downloadingStockfish is not null)
            return;

        using CancellationTokenSource check = new();
        _checkingEngines = check;
        RefreshEngineSettings();
        EngineUpdateMessage.Text = "Checking official releases…";
        try
        {
            string[] results = await Task.WhenAll(
                EngineRelease.Stockfish.CheckAsync(Model.FindEngine(ComputerEngine.StockfishId), check.Token),
                EngineRelease.Berserk.CheckAsync(Model.FindEngine(ComputerEngine.BerserkId), check.Token));
            EngineUpdateMessage.Text = string.Join(Environment.NewLine, results);
        }
        catch (OperationCanceledException) when (check.IsCancellationRequested)
        {
            EngineUpdateMessage.Text = string.Empty;
        }
        finally
        {
            _checkingEngines = null;
            RefreshEngineSettings();
        }
    }
}