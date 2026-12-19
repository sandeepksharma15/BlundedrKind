using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private sealed record PersonalityStyleOption(OpponentStyle Style)
    {
        public override string ToString() => LessonText.Translate(Style.ToString());
    }

    private StockfishOpponent? _personalityDraft;
    private bool _savingPersonality;

    private void ConfigurePersonalityEditor()
    {
        DecisionOverlay.PersonalityAvatar.ItemsSource = StockfishOpponent.All;
        DecisionOverlay.PersonalityStyle.ItemsSource = Enum.GetValues<OpponentStyle>().Select(style => new PersonalityStyleOption(style)).ToArray();
        DecisionOverlay.PersonalityAvatar.SelectionChanged += (_, _) =>
        {
            if (DecisionOverlay.PersonalityAvatar.SelectedItem is StockfishOpponent portrait)
                DecisionOverlay.PersonalityPortrait.Source = OpponentPortrait(portrait);
        };
        DecisionOverlay.PersonalityStyle.SelectionChanged += (_, _) =>
        {
            if (DecisionOverlay.PersonalityStyle.SelectedItem is PersonalityStyleOption style)
                DecisionOverlay.PersonalityStyleHelp.Text = DescribeOpponentStyle(style.Style);
        };
        GameOptions.DuplicatePersonalityButton.Click += (_, _) => OpenPersonalityEditor(duplicate: true);
        GameOptions.EditPersonalityButton.Click += (_, _) => OpenPersonalityEditor(duplicate: false);
        DecisionOverlay.SavePersonalityButton.Click += async (_, _) => await SavePersonalityAsync();
    }

    private void OpenPersonalityEditor(bool duplicate)
    {
        StockfishOpponent source = _selectedOpponent;
        string portraitId = source.PortraitId ?? source.Id;
        _personalityDraft = duplicate ? source with
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = Translate("PersonalityCopyName", source.Name[..Math.Min(30, source.Name.Length)]),
            PortraitId = portraitId,
            LegacySkillLevel = null
        } : source;

        _newGameScrollOffset = DecisionOverlay.DecisionScroll.Offset;
        DecisionOverlay.PersonalityName.Text = _personalityDraft.Name;
        DecisionOverlay.PersonalityElo.Text = source.EstimatedElo > 0 ? source.EstimatedElo.ToString(CultureInfo.InvariantCulture) : string.Empty;
        DecisionOverlay.PersonalityAvatar.SelectedItem = StockfishOpponent.Find(portraitId) ?? StockfishOpponent.All[0];
        DecisionOverlay.PersonalityStyle.SelectedItem = new PersonalityStyleOption(source.Style);
        DecisionOverlay.PersonalityError.IsVisible = false;
        GameOptions.IsVisible = false;
        DecisionOverlay.PersonalityEditor.IsVisible = true;
        DecisionOverlay.ConfirmNewGameButton.IsVisible = false;
        DecisionOverlay.SavePersonalityButton.IsVisible = true;
        DecisionOverlay.DecisionTitle.Text = Translate(duplicate ? "PersonalityDuplicate" : "PersonalityEdit");
        DecisionOverlay.DecisionMessage.Text = Translate("PersonalityEditorHelp");
        LayoutNewGame(Bounds.Width);
        DecisionOverlay.DecisionScroll.ScrollToHome();
        DecisionOverlay.PersonalityAvatar.Focus();
    }

    private async Task SavePersonalityAsync()
    {
        if (_savingPersonality || _personalityDraft is not { } draft
            || DecisionOverlay.PersonalityAvatar.SelectedItem is not StockfishOpponent avatar
            || DecisionOverlay.PersonalityStyle.SelectedItem is not PersonalityStyleOption style)
            return;

        string name = DecisionOverlay.PersonalityName.Text?.Trim() ?? string.Empty;
        if (name.Length is < 1 or > 40 || name.Any(char.IsControl))
        {
            ShowPersonalityError("PersonalityNameError");
            return;
        }

        int elo = 0;
        string? eloText = DecisionOverlay.PersonalityElo.Text;
        if (!string.IsNullOrWhiteSpace(eloText) && (!NewGameClockView.TryReadNumber(eloText, 4000, out elo) || elo == 0))
        {
            ShowPersonalityError("PersonalityEloError");
            return;
        }

        StockfishOpponent opponent = draft with { Name = name, EstimatedElo = elo, PortraitId = avatar.Id, Style = style.Style };
        _savingPersonality = true;
        DecisionOverlay.SavePersonalityButton.IsEnabled = false;
        DecisionOverlay.CancelDecisionButton.IsEnabled = false;
        DecisionOverlay.PersonalityEditor.IsEnabled = false;
        try
        {
            await Model.SaveCustomOpponentAsync(opponent);
            if (_personalityDraft == draft)
            {
                SelectNewGameOpponent(opponent);
                ClosePersonalityEditor();
            }
        }
        catch (Exception error)
        {
            Trace.TraceError(error.ToString());
            if (_personalityDraft == draft)
                ShowPersonalityError("PersonalitySaveError");
        }
        finally
        {
            _savingPersonality = false;
            DecisionOverlay.SavePersonalityButton.IsEnabled = true;
            DecisionOverlay.CancelDecisionButton.IsEnabled = true;
            DecisionOverlay.PersonalityEditor.IsEnabled = true;
        }
    }

    private void ShowPersonalityError(string key)
    {
        DecisionOverlay.PersonalityError.Text = Translate(key);
        DecisionOverlay.PersonalityError.IsVisible = true;
    }

    private void ClosePersonalityEditor()
    {
        ResetPersonalityEditor();
        ReturnFromNewGameEditor();
    }

    private void ResetPersonalityEditor()
    {
        _personalityDraft = null;
        DecisionOverlay.PersonalityEditor.IsVisible = false;
        DecisionOverlay.SavePersonalityButton.IsVisible = false;
    }

    private Bitmap OpponentPortrait(StockfishOpponent opponent) => Artwork($"Opponents/{opponent.PortraitId ?? opponent.Id}.jpg");

    private static string OpponentRating(StockfishOpponent opponent) => opponent.PortraitId is not null
        ? opponent.EstimatedElo > 0 ? Translate("PersonalitySuggestedAndUnrated", opponent.EstimatedElo) : Translate("PersonalityUnrated")
        : Translate("NewGameOpponentRating", opponent.EstimatedElo);
}
