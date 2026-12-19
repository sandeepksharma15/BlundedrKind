using BlunderKind.Application;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    private bool _restoringBackup;

    public bool SupportsBackups => _store is IChessDataBackup;

    public async Task WriteBackupAsync(Stream destination)
    {
        if (!await PersistAsync())
            throw new IOException("The current game could not be saved.");

        await ((IChessDataBackup)_store).WriteBackupAsync(destination);
    }

    public async Task RestoreBackupAsync(Stream source)
    {
        _restoringBackup = IsLoading = true;
        PauseTurn();
        CancelGameReview();
        Publish();
        try
        {
            await Task.WhenAll(_engineJob, _blunderAlertJob, _reviewFinished, _practiceJob, _drawOfferJob, _destinationJob);
            await ((IChessDataBackup)_store).RestoreBackupAsync(source);
            ResetSessionForProfile();
            IsHome = true;
            Profile = null;
            Profiles = [];
            SavedGames = [];
            CustomOpponents = [];
            Appearance = null;

            try
            {
                LocalProfileSelection selection = await _store.ReadProfilesAsync();
                Profiles = selection.Profiles;
                Profile = selection.Active;
                Appearance = await _store.ReadAppearanceAsync();
                SavedGames = await _store.ReadUnfinishedAsync(selection.Active.Id);
                CustomOpponents = await _store.ReadCustomOpponentsAsync(selection.Active.Id);
                if (SavedGames.Count > 0)
                    Restore(SavedGames[0]);
            }
            catch (Exception error)
            {
                ReportStorageError(Translate("BackupRestartRequired"), error);
            }
        }
        finally
        {
            _restoringBackup = IsLoading = false;
            Publish();
        }
    }
}
