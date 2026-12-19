using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using BlunderKind.Domain;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    #region Fields

    private sealed record VariationBoard(StackPanel Panel, Border Frame, Image[] Pieces, BoardArrows Arrows,
        ChessMove Candidate, ChessMove? Reply);

    private readonly List<VariationBoard> _variationBoards = [];
    private bool _showBothVariations;
    private double _variationBoardSize;
    private int _selectedVariation;

    #endregion

    #region Methods

    private void AddVariationBoard(int index, string evaluation, IReadOnlyList<(ChessMove Move, string Notation)> moves)
    {
        StackPanel panel = new() { Spacing = 5 };
        TextBlock title = new()
        {
            Text = Translate("EngineLineEvaluation", index + 1, evaluation),
            TextWrapping = TextWrapping.Wrap,
            FontWeight = FontWeight.SemiBold
        };
        AutomationProperties.SetAutomationId(title, $"variation-evaluation-{index + 1}");
        panel.Children.Add(title);

        UniformGrid tiles = new() { Rows = 8, Columns = 8 };
        Image[] pieces = new Image[64];
        for (int square = 0; square < pieces.Length; square++)
        {
            Image piece = new() { Stretch = Stretch.Uniform, Margin = new Thickness(1.5) };
            pieces[square] = piece;
            tiles.Children.Add(new Border { Child = piece });
        }

        BoardArrows arrows = new() { IsHitTestVisible = false, ClipToBounds = true };
        Grid board = new();
        board.Children.Add(tiles);
        board.Children.Add(arrows);
        Border frame = new()
        {
            Background = Brush.Parse("#35251A"),
            BorderBrush = _accent,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(3),
            CornerRadius = new CornerRadius(5),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = board
        };
        panel.Children.Add(frame);

        (ChessMove candidate, string candidateNotation) = moves[0];
        ChessMove? reply = moves.Count > 1 ? moves[1].Move : null;
        TextBlock caption = new()
        {
            Text = reply.HasValue ? $"1 {candidateNotation}   2 {moves[1].Notation}" : Translate("NoReplyInLine", candidateNotation),
            Foreground = _parchment,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12
        };
        AutomationProperties.SetAutomationId(caption, $"variation-moves-{index + 1}");
        panel.Children.Add(caption);

        _variationBoards.Add(new(panel, frame, pieces, arrows, candidate, reply));
        PlayScroll.VariationBoards.Children.Add(panel);
    }

    private void ClearVariationBoards()
    {
        _variationBoards.Clear();
        PlayScroll.VariationBoards.Children.Clear();
    }

    private void SizeVariationBoards(bool wide, double sidebarWidth)
    {
        bool showBoth = wide && sidebarWidth >= 270;
        double available = sidebarWidth - 28;
        double size = Math.Clamp(showBoth ? (available - 10) / 2 : available, 0, showBoth ? 210 : 220);
        if (_showBothVariations == showBoth && _variationBoardSize == size)
            return;

        _showBothVariations = showBoth;
        _variationBoardSize = size;
        LayoutVariationBoards();
    }

    private void LayoutVariationBoards()
    {
        int count = _variationBoards.Count;
        bool showBoth = _showBothVariations && count > 1;
        PlayScroll.VariationBoards.IsVisible = PlayScroll.PracticeAnalysisPanel.IsVisible && count > 0;
        PlayScroll.VariationPicker.IsVisible = PlayScroll.VariationBoards.IsVisible && !showBoth && count > 1;
        PlayScroll.VariationBoards.ColumnDefinitions = [with(showBoth ? "*,*" : "*")];
        int selected = Math.Min(_selectedVariation, count - 1);
        PlayScroll.FirstVariationButton.Classes.Set("primary", selected == 0);
        PlayScroll.SecondVariationButton.Classes.Set("primary", selected == 1);
        for (int index = 0; index < count; index++)
        {
            VariationBoard variation = _variationBoards[index];
            variation.Panel.IsVisible = showBoth || index == selected;
            Grid.SetColumn(variation.Panel, showBoth ? index : 0);
            variation.Frame.Width = variation.Frame.Height = _variationBoardSize;
        }
    }

    private void Variation_Click(object? sender, RoutedEventArgs e)
    {
        _selectedVariation = sender is Button { Tag: "1" } ? 1 : 0;
        LayoutVariationBoards();
    }

    private void PaintVariationBoards()
    {
        if (_variationBoards.Count == 0 || !PlayScroll.PracticeAnalysisPanel.IsVisible || _boardTheme is not { } theme)
            return;

        IBrush light = TileBrush(theme.Light);
        IBrush dark = TileBrush(theme.Dark);
        foreach (VariationBoard variation in _variationBoards)
        {
            for (int square = 0; square < variation.Pieces.Length; square++)
            {
                Image image = variation.Pieces[square];
                image.Source = PieceImage(Model.PieceAt(SquareName(square)));
                if (image.Parent is Border tile)
                    tile.Background = (square / 8 + square % 8) % 2 == 0 ? light : dark;
            }

            variation.Arrows.SetVariation(Model.IsFlipped, variation.Candidate.Uci, variation.Reply?.Uci);
        }
    }

    #endregion
}
