using System.IO.Compression;
using System.Security.Cryptography;
using BlunderKind.Application;
using BlunderKind.Engine;

namespace BlunderKind.Desktop;

internal sealed class StockfishInstaller(string directory)
{
    #region Fields

    private const string _packageName = "stockfish-windows-x86-64-universal";
    private const string _archiveHash = "3C8BF1F9EA66A09350A40DF4F632288285AC206D99F33AB5842C408FC30B48A7";
    private const long _archiveSize = 81_431_614;
    private static readonly Uri _downloadUri = new(
        $"https://github.com/official-stockfish/Stockfish/releases/download/sf_19/{_packageName}.zip");
    private static readonly HttpClient _client = new();

    #endregion

    public string ExecutablePath => Path.Combine(directory, "stockfish.exe");

    #region Methods

    public async Task<ComputerEngine> InstallAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        string staging = Path.Combine(directory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        string archivePath = Path.Combine(staging, "stockfish.zip");
        string executable = Path.Combine(staging, "stockfish.exe");

        try
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(5));
            await DownloadAsync(archivePath, timeout.Token).ConfigureAwait(false);
            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
            {
                ZipArchiveEntry entry = archive.GetEntry($"stockfish/{_packageName}.exe")
                    ?? throw new InvalidDataException("The Stockfish archive is missing the Windows executable.");
                await using Stream input = entry.Open();
                await using FileStream output = File.Create(executable);
                await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
            }

            await using (UciEngineProcess engine = await UciEngineProcess.StartAsync(executable, null, null, 1, cancellationToken).ConfigureAwait(false))
            {
                if (engine.Name != "Stockfish 19")
                    throw new InvalidDataException("Stockfish reported an unexpected engine version.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                File.Move(executable, ExecutablePath);
            }
            catch (IOException) when (File.Exists(ExecutablePath))
            {
                // Another running instance can finish installing the same release first.
            }

            return UciComputerEngines.Create(ComputerEngine.StockfishId, "Stockfish", ExecutablePath);
        }
        finally
        {
            File.Delete(archivePath);
            File.Delete(executable);
            Directory.Delete(staging);
        }
    }

    private static async Task DownloadAsync(string path, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _client.GetAsync(_downloadUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using Stream input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using FileStream download = new(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        byte[] buffer = new byte[64 * 1024];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) != 0)
        {
            if (download.Position + read > _archiveSize)
                throw new InvalidDataException("The Stockfish download is larger than expected.");

            await download.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }

        download.Position = 0;
        byte[] hash = await SHA256.HashDataAsync(download, cancellationToken).ConfigureAwait(false);
        if (download.Length != _archiveSize || Convert.ToHexString(hash) != _archiveHash)
            throw new InvalidDataException("The Stockfish download did not match the official release checksum.");
    }

    #endregion
}
