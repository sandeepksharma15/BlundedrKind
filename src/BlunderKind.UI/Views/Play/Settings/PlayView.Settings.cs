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
        SettingsPage.BoardThemeChoice.ItemsSource = Themes.Boards;
        SettingsPage.PieceThemeChoice.ItemsSource = Themes.PieceSets;
        SettingsPage.LastMoveIndicatorChoice.ItemsSource = _lastMoveIndicatorOptions;
        SettingsPage.MuteGameplaySounds.IsVisible = Model.SupportsGameplaySounds;
        SettingsPage.PieceInputChoice.ItemsSource = _pieceInputOptions;
        SettingsPage.PieceInputChoice.SelectionChanged += (_, _) => AppearanceEdited();
        SettingsPage.AnimatePieceMoves.IsCheckedChanged += (_, _) => AppearanceEdited();
        SettingsPage.AttackHeatmapToggle.IsCheckedChanged += (_, _) => AppearanceEdited();
        SettingsPage.HangingPiecesToggle.IsCheckedChanged += (_, _) => AppearanceEdited();
        SettingsPage.MuteGameplaySounds.IsCheckedChanged += (_, _) => AppearanceEdited();
        SettingsPage.LastMoveIndicatorChoice.SelectionChanged += (_, _) => AppearanceEdited();
        SettingsPage.BoardThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();
        SettingsPage.PieceThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();
    }

    private void RefreshEngineSettings()
    {
        SettingsPage.EngineAvailability.Text = Model.Engines.Count == 0 ? Translate("NoEnginesAreInstalled")
            : Translate("EnginesAvailable", string.Join(", ", Model.Engines.Select(engine => engine.Name)));
        SettingsPage.DownloadStockfishButton.IsVisible = Model.CanInstallStockfish || _downloadingStockfish is not null;
        SettingsPage.DownloadStockfishButton.Content = _downloadingStockfish is null ? Translate("DownloadStockfish") : Translate("CancelDownload");
        SettingsPage.DownloadStockfishButton.IsEnabled = _checkingEngines is null && _addingEngine is null;
        SettingsPage.CheckEnginesButton.IsEnabled = _checkingEngines is null && _downloadingStockfish is null && _addingEngine is null;
        SettingsPage.AddEngineButton.IsVisible = Model.CanAddEngine;
        SettingsPage.AddEngineButton.IsEnabled = SettingsPage.CheckEnginesButton.IsEnabled;
        SettingsPage.EngineExecutablePath.IsVisible = Model.CanAddEngine && OperatingSystem.IsLinux();
        SettingsPage.EngineExecutablePath.IsEnabled = SettingsPage.AddEngineButton.IsEnabled;
        SettingsPage.AddEngineButton.Content = SettingsPage.EngineExecutablePath.IsVisible ? Translate("AddUCIEngine") : Translate("BrowseForUciEngine");
        SettingsPage.GetBerserkLink.IsVisible = OperatingSystem.IsWindows() && Model.CanAddEngine && Model.FindEngine(ComputerEngine.BerserkId) is null;
        SettingsPage.EngineUpdateHelp.Text = OperatingSystem.IsAndroid()
            ? Translate("EngineInstallAndroid")
            : Model.CanInstallStockfish ? Translate("EngineInstallWindows")
                : Model.CanAddEngine ? Translate("EngineInstallLocal")
                : Translate("EngineInstallHelp");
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
            Header.BrandPiece.Source = PieceImage('n');
        }
    }

    private void RefreshThemePreview()
    {
        if (SettingsPage.BoardThemeChoice.SelectedItem is not BoardTheme board || SettingsPage.PieceThemeChoice.SelectedItem is not PieceTheme pieces)
            return;

        SettingsPage.PreviewLight.Background = SettingsPage.PreviewLightSecond.Background = TileBrush(board.Light);
        SettingsPage.PreviewDark.Background = SettingsPage.PreviewDarkSecond.Background = TileBrush(board.Dark);
        SettingsPage.PreviewBlack.Source = PieceImage(pieces, 'n');
        SettingsPage.PreviewWhite.Source = PieceImage(pieces, 'N');
        AppearanceEdited();
    }

    private void AppearanceEdited()
    {
        SettingsPage.AppearanceMessage.IsVisible = false;
        UpdateAppearanceSave();
    }

    private void UpdateAppearanceSave()
    {
        SettingsPage.SaveAppearanceButton.IsEnabled = Model.IsSettingsOpen && !_savingAppearance
            && SettingsPage.BoardThemeChoice.SelectedItem is BoardTheme board && SettingsPage.PieceThemeChoice.SelectedItem is PieceTheme pieces
            && SettingsPage.LastMoveIndicatorChoice.SelectedItem is LastMoveIndicatorOption indicator
            && SettingsPage.PieceInputChoice.SelectedItem is PieceInputOption input
            && (board != Themes.Board(Model.Appearance) || pieces != Themes.Pieces(Model.Appearance)
                || indicator.Value != CurrentLastMoveIndicator || input.Value != CurrentPieceInput
                || (SettingsPage.AnimatePieceMoves.IsChecked == true) != PieceSlidesEnabled
                || (SettingsPage.MuteGameplaySounds.IsChecked == true) != Model.GameplaySoundsMuted
                || (SettingsPage.AttackHeatmapToggle.IsChecked == true) != AttackHeatmapEnabled
                || (SettingsPage.HangingPiecesToggle.IsChecked == true) != HangingPiecesEnabled);
    }

    private LastMoveIndicator CurrentLastMoveIndicator
        => Model.Appearance?.LastMoveIndicator ?? LastMoveIndicator.SquaresAndArrow;

    private PieceInputMode CurrentPieceInput => Model.Appearance?.PieceInput ?? PieceInputMode.ClickAndDrag;

    private bool PieceSlidesEnabled => Model.Appearance?.AnimatePieceMoves == true;
    private bool AttackHeatmapEnabled => Model.Appearance?.ShowAttackHeatmap == true;
    private bool HangingPiecesEnabled => Model.Appearance?.ShowHangingPieces == true;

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
        SettingsPage.CloseSettingsButton.Focus();
    }

    private void OpenEngineSettings_Click(object? sender, RoutedEventArgs e)
    {
        Model.Cancel();
        Settings_Click(sender, e);
        Dispatcher.UIThread.Post(() =>
        {
            if (Model.IsSettingsOpen)
                (SettingsPage.DownloadStockfishButton.IsVisible ? SettingsPage.DownloadStockfishButton : SettingsPage.CheckEnginesButton).BringIntoView();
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
            SettingsPage.BackupStatus.Text = "";
            SettingsPage.Offset = default;
        }
        else
        {
            DiscardBackupSelection();
        }
    }

    private void LoadAppearanceSettings()
    {
        SettingsPage.BoardThemeChoice.SelectedItem = Themes.Board(Model.Appearance);
        SettingsPage.PieceThemeChoice.SelectedItem = Themes.Pieces(Model.Appearance);
        SettingsPage.LastMoveIndicatorChoice.SelectedItem = _lastMoveIndicatorOptions.First(option => option.Value == CurrentLastMoveIndicator);
        SettingsPage.MuteGameplaySounds.IsChecked = Model.GameplaySoundsMuted;
        SettingsPage.PieceInputChoice.SelectedItem = _pieceInputOptions.First(option => option.Value == CurrentPieceInput);
        SettingsPage.AnimatePieceMoves.IsChecked = PieceSlidesEnabled;
        SettingsPage.AttackHeatmapToggle.IsChecked = AttackHeatmapEnabled;
        SettingsPage.HangingPiecesToggle.IsChecked = HangingPiecesEnabled;
        SettingsPage.AppearanceMessage.IsVisible = false;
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
        (Model.IsHome ? HomePage.HomeSettingsButton : Header.SettingsButton).Focus();
    }

    private async void SaveAppearance_Click(object? sender, RoutedEventArgs e)
    {
        if (!SettingsPage.SaveAppearanceButton.IsEnabled || SettingsPage.BoardThemeChoice.SelectedItem is not BoardTheme board
            || SettingsPage.PieceThemeChoice.SelectedItem is not PieceTheme pieces
            || SettingsPage.LastMoveIndicatorChoice.SelectedItem is not LastMoveIndicatorOption indicator
            || SettingsPage.PieceInputChoice.SelectedItem is not PieceInputOption input)
            return;

        _savingAppearance = true;
        RefreshBackupSettings();
        SettingsPage.CloseSettingsButton.IsEnabled = SettingsPage.SettingsHomeButton.IsEnabled = SettingsPage.SaveAppearanceButton.IsEnabled = false;
        SettingsPage.AppearanceMessage.IsVisible = false;
        SetAppearanceControlsEnabled(false);
        try
        {
            await Model.SaveAppearanceAsync(new(board.Id, pieces.Id)
            {
                LastMoveIndicator = indicator.Value,
                GameplaySoundsMuted = SettingsPage.MuteGameplaySounds.IsChecked == true,
                PieceInput = input.Value,
                AnimatePieceMoves = SettingsPage.AnimatePieceMoves.IsChecked == true,
                ShowAttackHeatmap = SettingsPage.AttackHeatmapToggle.IsChecked == true,
                ShowHangingPieces = SettingsPage.HangingPiecesToggle.IsChecked == true
            });
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            SettingsPage.AppearanceMessage.Text = Translate("AppearanceSaveError");
            SettingsPage.AppearanceMessage.IsVisible = true;
        }
        finally
        {
            _savingAppearance = false;
            RefreshBackupSettings();
            SettingsPage.CloseSettingsButton.IsEnabled = SettingsPage.SettingsHomeButton.IsEnabled = true;
            SetAppearanceControlsEnabled(true);
            UpdateAppearanceSave();
        }
    }

    private void SetAppearanceControlsEnabled(bool enabled)
    {
        SettingsPage.BoardThemeChoice.IsEnabled = SettingsPage.PieceThemeChoice.IsEnabled = SettingsPage.LastMoveIndicatorChoice.IsEnabled = enabled;
        SettingsPage.PieceInputChoice.IsEnabled = SettingsPage.AnimatePieceMoves.IsEnabled = SettingsPage.MuteGameplaySounds.IsEnabled = enabled;
        SettingsPage.AttackHeatmapToggle.IsEnabled = SettingsPage.HangingPiecesToggle.IsEnabled = enabled;
    }

    private sealed record PieceInputOption(PieceInputMode Value, string Label)
    {
        public override string ToString() => Label;
    }

    private async void AddEngine_Click(object? sender, RoutedEventArgs e)
    {
        if (!SettingsPage.AddEngineButton.IsEnabled)
            return;

        using CancellationTokenSource registration = new();
        _addingEngine = registration;
        RefreshEngineSettings();
        try
        {
            string? path = SettingsPage.EngineExecutablePath.IsVisible ? SettingsPage.EngineExecutablePath.Text?.Trim() : null;
            if (SettingsPage.EngineExecutablePath.IsVisible)
            {
                if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path))
                {
                    SettingsPage.EngineUpdateMessage.Text = Translate("EngineFullPathRequired");
                    return;
                }
            }
            else
            {
                if (TopLevel.GetTopLevel(this)?.StorageProvider is not { CanOpen: true } storage)
                    return;

                IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = Translate("EnginePickerTitle"),
                    FileTypeFilter = OperatingSystem.IsWindows()
                        ? [new FilePickerFileType(Translate("EnginePickerWindows")) { Patterns = ["*.exe"] }]
                        : [FilePickerFileTypes.All]
                });
                path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
            }

            if (path is null || registration.IsCancellationRequested)
                return;

            SettingsPage.EngineUpdateMessage.Text = Translate("EngineCheckingUci");
            ComputerEngine engine = await Model.AddEngineAsync(path, registration.Token);
            SettingsPage.EngineExecutablePath.Text = null;
            SettingsPage.EngineUpdateMessage.Text = Translate("EngineReady", engine.Name);
        }
        catch (OperationCanceledException) when (registration.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            SettingsPage.EngineUpdateMessage.Text = Translate("EngineStartFailed");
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
        SettingsPage.EngineUpdateMessage.Text = Translate("StockfishDownloadProgress");
        try
        {
            await Model.InstallStockfishAsync(download.Token);
            SettingsPage.EngineUpdateMessage.Text = Translate("StockfishDownloadComplete");
        }
        catch (OperationCanceledException) when (download.IsCancellationRequested)
        {
            SettingsPage.EngineUpdateMessage.Text = Translate("StockfishDownloadCancelled");
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            SettingsPage.EngineUpdateMessage.Text = Translate("StockfishInstallFailed");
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
        SettingsPage.EngineUpdateMessage.Text = Translate("EngineCheckingReleases");
        try
        {
            string[] results = await Task.WhenAll(
                EngineRelease.Stockfish.CheckAsync(Model.FindEngine(ComputerEngine.StockfishId), check.Token),
                EngineRelease.Berserk.CheckAsync(Model.FindEngine(ComputerEngine.BerserkId), check.Token));
            SettingsPage.EngineUpdateMessage.Text = string.Join(Environment.NewLine, results);
        }
        catch (OperationCanceledException) when (check.IsCancellationRequested)
        {
            SettingsPage.EngineUpdateMessage.Text = string.Empty;
        }
        finally
        {
            _checkingEngines = null;
            RefreshEngineSettings();
        }
    }
}