using AVFoundation;
using Foundation;

namespace BlunderKind.iOS;

internal sealed class IosGameplayAudio
{
    private AVAudioPlayer? _player;
    private bool _sessionConfigured;

    public void Play(string file)
    {
        Stop();
        if (!_sessionConfigured)
        {
            NSError? error = AVAudioSession.SharedInstance().SetCategory(AVAudioSessionCategory.Ambient);
            if (error is not null)
                throw new InvalidOperationException(error.LocalizedDescription);

            _sessionConfigured = true;
        }

        using NSUrl url = NSBundle.MainBundle.GetUrlForResource(Path.GetFileNameWithoutExtension(file), "wav", "sounds")
            ?? throw new FileNotFoundException("The gameplay sound is missing.", file);
        _player = AVAudioPlayer.FromUrl(url, out NSError? playbackError)
            ?? throw new InvalidOperationException(playbackError?.LocalizedDescription ?? "Could not open the gameplay sound.");
        if (!_player.Play())
        {
            Stop();
            throw new InvalidOperationException("Could not play the gameplay sound.");
        }
    }

    public void Stop()
    {
        _player?.Stop();
        _player?.Dispose();
        _player = null;
    }
}
