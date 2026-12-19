using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private IReadOnlyList<LocalProfile>? _shownProfiles;
    private Guid? _shownActiveProfile;

    private void RefreshProfiles()
    {
        DecisionOverlay.ProfileOptions.IsEnabled = !Model.IsLoading;
        DecisionOverlay.CancelDecisionButton.IsEnabled = !Model.IsLoading;
        DecisionOverlay.ProfileOptions.ProfileError.Text = Model.ProfileError;
        DecisionOverlay.ProfileOptions.ProfileError.IsVisible = Model.ProfileError is not null;
        RefreshAvatarEditor();

        if (ReferenceEquals(_shownProfiles, Model.Profiles) && _shownActiveProfile == Model.Profile?.Id)
            return;

        _shownProfiles = Model.Profiles;
        _shownActiveProfile = Model.Profile?.Id;
        DecisionOverlay.ProfileOptions.ProfileChoices.Children.Clear();
        foreach (LocalProfile profile in _shownProfiles)
        {
            string label = profile.Id == Model.Profile?.Id ? $"{profile.Name} (active)" : profile.Name;
            Button choice = new()
            {
                Content = new TextBlock { Text = label, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left
            };
            choice.Classes.Add("tool");
            AutomationProperties.SetName(choice, label);
            AutomationProperties.SetAutomationId(choice, $"profile-{profile.Id:N}");
            choice.Click += async (_, _) => await Model.SelectProfileAsync(profile);
            DecisionOverlay.ProfileOptions.ProfileChoices.Children.Add(choice);
        }
    }

    private void Profiles_Click(object? sender, RoutedEventArgs e) => Model.OpenProfiles();

    private async void CreateProfile_Click(object? sender, RoutedEventArgs e)
        => await Model.CreateProfileAsync(DecisionOverlay.ProfileOptions.ProfileName.Text ?? string.Empty);
}
