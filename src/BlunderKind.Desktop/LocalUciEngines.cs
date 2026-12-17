using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BlunderKind.Application;
using BlunderKind.Engine;

namespace BlunderKind.Desktop;

internal sealed class LocalUciEngines(string directory)
{
    public IReadOnlyList<ComputerEngine> Read()
    {
        if (!Directory.Exists(directory))
            return [];

        List<ComputerEngine> engines = [];
        foreach (string metadata in Directory.EnumerateFiles(directory, "*.json").Order())
        {
            try
            {
                EngineRegistration? engine = JsonSerializer.Deserialize<EngineRegistration>(File.ReadAllText(metadata));
                if (engine is not null && !string.IsNullOrWhiteSpace(engine.Name) && File.Exists(engine.Path)
                    && Path.GetFileNameWithoutExtension(metadata) == GetId(engine.Name, engine.Path))
                {
                    engines.Add(UciComputerEngines.Create(GetId(engine.Name, engine.Path), engine.Name, engine.Path));
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                System.Diagnostics.Debug.WriteLine(error);
            }
        }

        return engines;
    }

    public async Task<ComputerEngine> RegisterAsync(string path, CancellationToken cancellationToken)
    {
        path = Path.GetFullPath(path);
        if (!Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            throw new InvalidDataException("Choose a Windows UCI engine executable.");

        string name;
        await using (UciEngineProcess process = await UciEngineProcess.StartAsync(path, null, null, 1, cancellationToken).ConfigureAwait(false))
            name = process.Name.Trim();

        if (name.Length == 0)
            throw new InvalidDataException("The engine did not identify itself.");

        string id = GetId(name, path);
        Directory.CreateDirectory(directory);
        string registration = Path.Combine(directory, $"{id}.json");
        string staging = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            string json = JsonSerializer.Serialize(new EngineRegistration(name, path));
            await File.WriteAllTextAsync(staging, json, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(staging, registration, overwrite: true);
        }
        finally
        {
            File.Delete(staging);
        }

        return UciComputerEngines.Create(id, name, path);
    }

    private static string GetId(string name, string path)
    {
        if (name.Equals("Berserk", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Berserk ", StringComparison.OrdinalIgnoreCase))
            return ComputerEngine.BerserkId;

        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant())));
        return $"uci-{hash}";
    }

    private sealed record EngineRegistration(string Name, string Path);
}
