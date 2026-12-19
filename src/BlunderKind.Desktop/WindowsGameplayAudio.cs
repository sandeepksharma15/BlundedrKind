using System.Runtime.InteropServices;

namespace BlunderKind.Desktop;

internal static partial class WindowsGameplayAudio
{
    public static void Play(string file)
    {
        const uint Async = 0x0001;
        const uint NoDefault = 0x0002;
        const uint FileName = 0x00020000;

        _ = PlaySound(Path.Combine(AppContext.BaseDirectory, "sounds", file), 0, Async | NoDefault | FileName);
    }

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int PlaySound(string sound, nint module, uint flags);
}
