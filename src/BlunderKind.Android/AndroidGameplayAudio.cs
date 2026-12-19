using Android.Content;
using Android.Content.Res;
using Android.Media;

namespace BlunderKind.Android;

internal sealed class AndroidGameplayAudio(Context context)
{
    private MediaPlayer? _player;

    public void Play(string file)
    {
        _player?.Release();
        _player?.Dispose();
        _player = null;

        using AssetFileDescriptor asset = context.Assets?.OpenFd($"sounds/{file}")
            ?? throw new FileNotFoundException("The gameplay sound is missing.", file);
        MediaPlayer player = new();
        try
        {
            player.SetDataSource(asset.FileDescriptor, asset.StartOffset, asset.Length);
            player.Prepare();
            player.Start();
            _player = player;
        }
        catch
        {
            player.Release();
            player.Dispose();
            throw;
        }
    }
}
