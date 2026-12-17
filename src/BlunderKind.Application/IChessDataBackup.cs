namespace BlunderKind.Application;

public interface IChessDataBackup
{
    Task WriteBackupAsync(Stream destination, CancellationToken cancellationToken = default);

    Task RestoreBackupAsync(Stream source, CancellationToken cancellationToken = default);
}
