using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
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

    private ThemeCatalog Themes => _themes ??= ThemeCatalog.Load();

    private void ConfigureSettings()
    {
        BoardThemeChoice.ItemsSource = Themes.Boards;
        PieceThemeChoice.ItemsSource = Themes.PieceSets;
        BoardThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();
        PieceThemeChoice.SelectionChanged += (_, _) => RefreshThemePreview();

        EngineAvailability.Text = Model.Engines.Count == 0 ? "No engines are installed."
            : $"Available: {string.Join(", ", Model.Engines.Select(engine => engine.Name))}";
        EngineUpdateHelp.Text = OperatingSystem.IsAndroid()
            ? "Engine updates come with the app."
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

    private void RefreshSettings()
    {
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
        Model.SetSettingsOpen(false);
        SettingsButton.Focus();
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

    private async void CheckEngines_Click(object? sender, RoutedEventArgs e)
    {
        if (_checkingEngines is not null)
            return;

        using CancellationTokenSource check = new();
        _checkingEngines = check;
        CheckEnginesButton.IsEnabled = false;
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
            CheckEnginesButton.IsEnabled = true;
        }
    }
}