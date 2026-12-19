using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using static BlunderKind.UI.UiText;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private static readonly FilePickerFileType _backupFileType = new(Translate("BackupFileType"))
    {
        Patterns = ["*.bkbackup"],
        MimeTypes = ["application/octet-stream"]
    };

    private IStorageFile? _pendingBackup;
    private bool _transferringBackup;

    private void RefreshBackupSettings()
    {
        IStorageProvider? storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        SettingsPage.BackupSettings.IsVisible = Model.SupportsBackups && storage is not null;
        SettingsPage.ExportBackupButton.IsEnabled = !_transferringBackup && !_savingAppearance && storage?.CanSave == true;
        SettingsPage.ChooseBackupButton.IsEnabled = !_transferringBackup && !_savingAppearance && storage?.CanOpen == true;
        SettingsPage.ApplyBackupButton.IsEnabled = SettingsPage.CancelBackupButton.IsEnabled = !_transferringBackup && !_savingAppearance;
    }

    private async void ExportBackup_Click(object? sender, RoutedEventArgs e)
    {
        if (!SettingsPage.ExportBackupButton.IsEnabled || TopLevel.GetTopLevel(this)?.StorageProvider is not { CanSave: true } storage)
            return;

        DiscardBackupSelection();
        SetBackupTransferActive(true);
        SettingsPage.BackupStatus.Text = "";
        try
        {
            using IStorageFile? file = await storage.SaveFilePickerAsync(new()
            {
                Title = Translate("BackupSaveTitle"),
                SuggestedFileName = $"BlunderKind-{DateTime.Now:yyyy-MM-dd}",
                DefaultExtension = "bkbackup",
                FileTypeChoices = [_backupFileType]
            });
            if (file is null)
                return;
            if (!file.Name.EndsWith(".bkbackup", StringComparison.OrdinalIgnoreCase))
            {
                SettingsPage.BackupStatus.Text = Translate("BackupExtensionRequired");
                return;
            }

            await using (Stream destination = await file.OpenWriteAsync())
                await Model.WriteBackupAsync(destination);

            SettingsPage.BackupStatus.Text = Translate("BackupSavedTo", file.Name);
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            SettingsPage.BackupStatus.Text = Translate("BackupSaveFailed");
        }
        finally
        {
            SetBackupTransferActive(false);
        }
    }

    private async void ChooseBackup_Click(object? sender, RoutedEventArgs e)
    {
        if (!SettingsPage.ChooseBackupButton.IsEnabled || TopLevel.GetTopLevel(this)?.StorageProvider is not { CanOpen: true } storage)
            return;

        DiscardBackupSelection();
        SetBackupTransferActive(true);
        SettingsPage.BackupStatus.Text = "";
        try
        {
            IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new()
            {
                Title = Translate("BackupOpenTitle"),
                FileTypeFilter = [_backupFileType]
            });
            if (files.Count == 0)
                return;

            _pendingBackup = files[0];
            SettingsPage.BackupStatus.Text = Translate("BackupRestoreConfirm", files[0].Name);
            SettingsPage.BackupConfirmation.IsVisible = true;
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            SettingsPage.BackupStatus.Text = Translate("BackupOpenFailed");
        }
        finally
        {
            SetBackupTransferActive(false);
        }

        if (_pendingBackup is not null)
            SettingsPage.CancelBackupButton.Focus();
    }

    private async void ApplyBackup_Click(object? sender, RoutedEventArgs e)
    {
        if (!SettingsPage.ApplyBackupButton.IsEnabled || _pendingBackup is null)
            return;

        using IStorageFile backup = _pendingBackup;
        _pendingBackup = null;
        SettingsPage.BackupConfirmation.IsVisible = false;
        SetBackupTransferActive(true);
        SettingsPage.BackupStatus.Text = Translate("BackupRestoreProgress");
        try
        {
            await using Stream source = await backup.OpenReadAsync();
            await Model.RestoreBackupAsync(source);
            _homeDestination = null;
            _homeDestinationButton = null;
            LoadAppearanceSettings();
            SettingsPage.BackupStatus.Text = Model.Notice ?? Translate("BackupRestored");
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            SettingsPage.BackupStatus.Text = error is InvalidDataException ? BackupValidationMessage(error.Message) : Translate("BackupRestoreFailed");
        }
        finally
        {
            SetBackupTransferActive(false);
            SettingsPage.ChooseBackupButton.Focus();
        }
    }

    private static string BackupValidationMessage(string message) => message switch
    {
        "This backup format is incompatible with this version of BlunderKind." => Translate("BackupIncompatible"),
        "Choose a backup created by BlunderKind." => Translate("BackupNotBlunderKind"),
        "The backup is damaged." => Translate("BackupDamaged"),
        "The backup has missing profile or game data." => Translate("BackupMissingData"),
        "The backup has an invalid profile." => Translate("BackupInvalidProfile"),
        "The backup has no active profile." => Translate("BackupNoActiveProfile"),
        _ => message
    };

    private void CancelBackup_Click(object? sender, RoutedEventArgs e)
    {
        DiscardBackupSelection();
        SettingsPage.BackupStatus.Text = "";
        SettingsPage.ChooseBackupButton.Focus();
    }

    private void DiscardBackupSelection()
    {
        _pendingBackup?.Dispose();
        _pendingBackup = null;
        SettingsPage.BackupConfirmation.IsVisible = false;
    }

    private void SetBackupTransferActive(bool active)
    {
        _transferringBackup = active;
        SettingsPage.IsEnabled = !active;
        RefreshBackupSettings();
    }
}
