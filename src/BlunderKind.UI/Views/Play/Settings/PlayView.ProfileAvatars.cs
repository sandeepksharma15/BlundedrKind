using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using BlunderKind.Application;

namespace BlunderKind.UI;

public sealed partial class PlayView
{
    private sealed record AvatarOption(ProfileAvatarKind Kind, string Label)
    {
        public override string ToString() => Label;
    }

    private static readonly AvatarOption[] _avatarOptions =
    [
        new(ProfileAvatarKind.Default, "Default"),
        new(ProfileAvatarKind.Wizard, "Wizard"),
        new(ProfileAvatarKind.Knight, "Knight"),
        new(ProfileAvatarKind.Rook, "Rook"),
        new(ProfileAvatarKind.Imported, "Imported photo")
    ];

    private const int _avatarPixels = 128;
    private const int _maximumImportBytes = 8 * 1024 * 1024;
    private const int _maximumImportEdge = 4096;

    private Guid? _avatarProfile;
    private CancellationTokenSource? _avatarImport;
    private Bitmap? _avatarDraft;
    private bool _savingAvatar;
    private byte[]? _cachedAvatarPng;
    private Bitmap? _cachedAvatarBitmap;

    private void RefreshAvatarEditor()
    {
        if (Model.Profile is not { } profile)
            return;

        if (_avatarProfile != profile.Id)
        {
            CloseAvatarEditor();
            _avatarProfile = profile.Id;
            DecisionOverlay.ProfileOptions.AvatarProfileName.Text = $"{profile.Name}’s avatar";
            DecisionOverlay.ProfileOptions.AvatarChoice.ItemsSource = _avatarOptions;
            DecisionOverlay.ProfileOptions.AvatarChoice.SelectedItem = _avatarOptions.First(option => option.Kind == profile.Avatar.Kind);
        }

        PaintAvatarPreview();
    }

    private void CloseAvatarEditor()
    {
        CancellationTokenSource? import = _avatarImport;
        _avatarImport = null;
        import?.Cancel();
        _avatarProfile = null;
        DecisionOverlay.ProfileOptions.AvatarPreview.Source = null;
        _avatarDraft?.Dispose();
        _avatarDraft = null;
        DecisionOverlay.ProfileOptions.AvatarStatus.Text = null;
    }

    private void AvatarChoice_Changed(object? sender, SelectionChangedEventArgs e)
    {
        DecisionOverlay.ProfileOptions.AvatarStatus.Text = null;
        PaintAvatarPreview();
    }

    private void AvatarCrop_Changed(object? sender, RangeBaseValueChangedEventArgs e) => PaintAvatarPreview();

    private void PaintAvatarPreview()
    {
        if (_avatarProfile is not { } id || Model.Profile is not { } profile || profile.Id != id
            || DecisionOverlay.ProfileOptions.AvatarChoice.SelectedItem is not AvatarOption choice)
        {
            return;
        }

        bool importing = choice.Kind == ProfileAvatarKind.Imported;
        bool cropping = importing && _avatarDraft is not null;
        DecisionOverlay.ProfileOptions.AvatarOptions.IsEnabled = !_savingAvatar && _avatarImport is null;
        DecisionOverlay.ProfileOptions.AvatarCropControls.IsVisible = cropping;
        ProfileAvatar preview = importing && profile.Avatar.Kind == ProfileAvatarKind.Imported
            ? profile.Avatar : new(choice.Kind);
        DecisionOverlay.ProfileOptions.AvatarPreview.Source = cropping && _avatarDraft is { } draft
            ? new CroppedBitmap(draft, GetCrop(draft))
            : ProfileAvatarSource(preview) ?? PieceImage('K');
        DecisionOverlay.ProfileOptions.SaveAvatarButton.IsEnabled = DecisionOverlay.ProfileOptions.AvatarOptions.IsEnabled && (cropping
            || !importing && choice.Kind != profile.Avatar.Kind);
    }

    private Bitmap? ProfileAvatarSource(ProfileAvatar avatar)
    {
        return avatar.Kind switch
        {
            ProfileAvatarKind.Wizard => Artwork("Startup/wizard.jpg"),
            ProfileAvatarKind.Knight => Artwork("Themes/PieceSets/classic-2d/white-knight.png"),
            ProfileAvatarKind.Rook => Artwork("Themes/PieceSets/classic-2d/white-rook.png"),
            ProfileAvatarKind.Imported when avatar.Png is { } png => GetImportedAvatar(png),
            _ => null
        };
    }

    private Bitmap? GetImportedAvatar(byte[] png)
    {
        if (ReferenceEquals(png, _cachedAvatarPng))
            return _cachedAvatarBitmap;

        _cachedAvatarBitmap?.Dispose();
        _cachedAvatarBitmap = null;
        _cachedAvatarPng = png;
        try
        {
            using MemoryStream stream = new(png, writable: false);
            _cachedAvatarBitmap = new Bitmap(stream);
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
        }

        return _cachedAvatarBitmap;
    }

    private PixelRect GetCrop(Bitmap image)
    {
        PixelSize size = image.PixelSize;
        int side = Math.Max(1, (int)(Math.Min(size.Width, size.Height) / DecisionOverlay.ProfileOptions.AvatarZoom.Value));
        int x = (int)Math.Round((size.Width - side) * DecisionOverlay.ProfileOptions.AvatarHorizontal.Value);
        int y = (int)Math.Round((size.Height - side) * DecisionOverlay.ProfileOptions.AvatarVertical.Value);
        return new(x, y, side, side);
    }

    private async void ImportAvatar_Click(object? sender, RoutedEventArgs e)
    {
        if (_avatarProfile is not { } id || _avatarImport is not null || _savingAvatar
            || TopLevel.GetTopLevel(this)?.StorageProvider is not { CanOpen: true } storage)
        {
            return;
        }

        using CancellationTokenSource import = new();
        _avatarImport = import;
        DecisionOverlay.ProfileOptions.AvatarStatus.Text = null;
        PaintAvatarPreview();
        try
        {
            IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose a profile photo",
                FileTypeFilter = [new FilePickerFileType("PNG or JPEG") { Patterns = ["*.png", "*.jpg", "*.jpeg"], MimeTypes = ["image/png", "image/jpeg"] }]
            });
            if (files.Count == 0)
                return;

            using IStorageFile file = files[0];
            import.Token.ThrowIfCancellationRequested();
            await using Stream input = await file.OpenReadAsync();
            using MemoryStream bytes = new();
            byte[] buffer = new byte[8192];
            int read;
            while ((read = await input.ReadAsync(buffer, import.Token)) != 0)
            {
                if (bytes.Length + read > _maximumImportBytes)
                    throw new InvalidDataException("Choose a photo smaller than 8 MB.");

                bytes.Write(buffer, 0, read);
            }

            if (_avatarProfile != id || import.IsCancellationRequested)
                return;

            bytes.Position = 0;
            Bitmap draft = new(bytes);
            if (Math.Max(draft.PixelSize.Width, draft.PixelSize.Height) > _maximumImportEdge)
            {
                draft.Dispose();
                throw new InvalidDataException("Choose a photo no larger than 4096 pixels on either side.");
            }

            _avatarDraft?.Dispose();
            _avatarDraft = draft;
            DecisionOverlay.ProfileOptions.AvatarZoom.Value = 1;
            DecisionOverlay.ProfileOptions.AvatarHorizontal.Value = DecisionOverlay.ProfileOptions.AvatarVertical.Value = 0.5;
            DecisionOverlay.ProfileOptions.AvatarChoice.SelectedItem = _avatarOptions[^1];
            DecisionOverlay.ProfileOptions.AvatarStatus.Text = "Adjust the crop, then save your avatar.";
        }
        catch (OperationCanceledException) when (import.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_avatarImport == import)
                DecisionOverlay.ProfileOptions.AvatarStatus.Text = error is InvalidDataException ? error.Message : "This photo could not be opened.";
        }
        finally
        {
            if (_avatarImport == import)
            {
                _avatarImport = null;
                PaintAvatarPreview();
            }
        }
    }

    private async void SaveAvatar_Click(object? sender, RoutedEventArgs e)
    {
        if (!DecisionOverlay.ProfileOptions.SaveAvatarButton.IsEnabled || _avatarProfile is not { } id || DecisionOverlay.ProfileOptions.AvatarChoice.SelectedItem is not AvatarOption choice)
            return;

        _savingAvatar = true;
        PaintAvatarPreview();
        try
        {
            byte[]? png = choice.Kind == ProfileAvatarKind.Imported && _avatarDraft is { } draft ? EncodeAvatar(draft) : null;
            await Model.SaveProfileAvatarAsync(id, new(choice.Kind, png));
            if (_avatarProfile == id)
            {
                _avatarDraft?.Dispose();
                _avatarDraft = null;
                DecisionOverlay.ProfileOptions.AvatarStatus.Text = "Avatar saved.";
            }
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
            if (_avatarProfile == id)
                DecisionOverlay.ProfileOptions.AvatarStatus.Text = "The avatar could not be saved. Try again.";
        }
        finally
        {
            _savingAvatar = false;
            PaintAvatarPreview();
        }
    }

    private byte[] EncodeAvatar(Bitmap image)
    {
        CroppedBitmap crop = new(image, GetCrop(image));
        using RenderTargetBitmap avatar = new(new PixelSize(_avatarPixels, _avatarPixels));
        using (DrawingContext context = avatar.CreateDrawingContext())
            context.DrawImage(crop, new Rect(0, 0, _avatarPixels, _avatarPixels));

        using MemoryStream output = new();
        avatar.Save(output, new PngBitmapEncoderOptions());
        return output.ToArray();
    }
}
