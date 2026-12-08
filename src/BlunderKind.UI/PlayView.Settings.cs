using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private readonly Dictionary<string, Bitmap> _artwork = [];
    private readonly Dictionary<string, IBrush> _tileBrushes = [];
    private ThemeCatalog? _themes;
    private BoardTheme? _boardTheme;
    private PieceTheme? _pieceTheme;
    private bool _savingAppearance;
    private CancellationTokenSource? _checkingEngines;
    private CancellationTokenSource? _downloadingStockfish;

    private ThemeCatalog Themes => _themes ??= ThemeCatalog.Load();

    private void ConfigureSettings()
    {
        BoardThemeChoice.ItemsSource = Themes.Boards;
        PieceThemeChoice.ItemsSource = Themes.PieceSets;
        BoardThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();
        PieceThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();
    }

    private void RefreshEngineSettings()
    {
        EngineAvailability.Text = Model.Engines.Count == 0 ? "No engines are installed."
            : $"Available: {string.Join(", ", Model.Engines.Select(engine => engine.Name))}";
        DownloadStockfishButton.IsVisible = Model.CanInstallStockfish || _downloadingStockfish is not null;
        DownloadStockfishButton.Content = _downloadingStockfish is null ? "Download Stockfish" : "Cancel download";
        DownloadStockfishButton.IsEnabled = _checkingEngines is null;
        CheckEnginesButton.IsEnabled = _checkingEngines is null && _downloadingStockfish is null;
        EngineUpdateHelp.Text = Model.CanInstallStockfish
            ? "Download Stockfish 19 from its official release (about 81 MB)."
            : OperatingSystem.IsAndroid()
                ? Model.CanPlayComputer ? "Engine updates come with the app."
                    : "Install the BlunderKind APK with engines to play Stockfish on Android."
                : "Bundled engines are updated with the app. If you configured your own Stockfish, update that executable separately.";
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
        AppearanceMessage.IsVisible = false;
    }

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
        if (SettingsPage.IsVisible == Model.IsSettingsOpen)
            return;

        SettingsPage.IsVisible = Model.IsSettingsOpen;
        if (Model.IsSettingsOpen)
        {
            BoardThemeChoice.SelectedItem = Themes.Board(Model.Appearance);
            PieceThemeChoice.SelectedItem = Themes.Pieces(Model.Appearance);
            AppearanceMessage.IsVisible = false;
            SettingsPage.Offset = default;
        }
    }

    private void CloseSettings_Click(object? sender, RoutedEventArgs e) => CloseSettings();

    private void CloseSettings()
    {
        if (_savingAppearance)
            return;

        _checkingEngines?.Cancel();
        _downloadingStockfish?.Cancel();
        Model.SetSettingsOpen(false);
        (Model.IsHome ? HomeSettingsButton : SettingsButton).Focus();
    }

    private async void SaveAppearance_Click(object? sender, RoutedEventArgs e)
    {
        if (_savingAppearance || BoardThemeChoice.SelectedItem is not BoardTheme board
            || PieceThemeChoice.SelectedItem is not PieceTheme pieces)
            return;

        _savingAppearance = true;
        CloseSettingsButton.IsEnabled = SaveAppearanceButton.IsEnabled = false;
        BoardThemeChoice.IsEnabled = PieceThemeChoice.IsEnabled = false;
        try
        {
            await Model.SaveAppearanceAsync(new(board.Id, pieces.Id));
            AppearanceMessage.Text = "Appearance saved.";
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
            AppearanceMessage.Text = "Appearance could not be saved. Try again.";
        }
        finally
        {
            _savingAppearance = false;
            CloseSettingsButton.IsEnabled = SaveAppearanceButton.IsEnabled = true;
            BoardThemeChoice.IsEnabled = PieceThemeChoice.IsEnabled = true;
            AppearanceMessage.IsVisible = true;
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