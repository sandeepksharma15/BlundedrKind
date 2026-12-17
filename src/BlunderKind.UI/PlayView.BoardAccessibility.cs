using Avalonia.Controls;
using Avalonia.Input;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private void NavigateBoard(Panel board, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None
            || TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not Button { Tag: int index } focused
            || (uint)index >= (uint)board.Children.Count || board.Children[index] != focused)
        {
            return;
        }

        int next = e.Key switch
        {
            Key.Left => index % 8 == 0 ? index : index - 1,
            Key.Right => index % 8 == 7 ? index : index + 1,
            Key.Up => index < 8 ? index : index - 8,
            Key.Down => index >= 56 ? index : index + 8,
            _ => -1
        };
        if (next < 0)
            return;

        if (next != index)
            board.Children[next].Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    private void RefreshLastMoveStatus()
    {
        string? description = null;
        if (Model.LastMove is { } move && Model.Moves.Count > 0)
        {
            string notation = Model.Moves[^1];
            string uci = move.Uci;
            description = notation.StartsWith("O-O-O", StringComparison.Ordinal) ? "Castled queenside"
                : notation.StartsWith("O-O", StringComparison.Ordinal) ? "Castled kingside"
                : uci.Length == 5 ? $"{uci[..2]} to {uci[2..4]}, promoted to {PieceKind(uci[4])}"
                : $"{uci[..2]} to {uci[2..4]}";
        }

        LastMoveStatus.IsVisible = description is not null;
        LastMoveStatus.Text = description is null ? null : $"Last move. {description}.";
    }
}
