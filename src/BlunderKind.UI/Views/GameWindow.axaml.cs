using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace BlunderKind.UI;

public sealed partial class GameWindow : Window
{
    public GameWindow()
    {
        InitializeComponent();
        WindowState = WindowState.Maximized;
    }

    private void Minimize_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object? sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && MaximizeButton is { } button)
        {
            bool maximized = WindowState == WindowState.Maximized;
            button.Content = maximized ? "❐" : "□";
            AutomationProperties.SetName(button, maximized ? "Restore window" : "Maximize");
        }
    }
}