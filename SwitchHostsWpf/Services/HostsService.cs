using System.IO;
using SwitchHostsWpf.Models;

namespace SwitchHostsWpf.Services;

/// <inheritdoc cref="IHostsService"/>
public sealed class HostsService : IHostsService
{
    private const string HostsFileName = "hosts";
    private const string BackupPrefix = "hosts.bak.";
    private const string TempFileName = "hosts.new";

    public string DefaultHostsFolder { get; } =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.System), // C:\Windows\System32
            "drivers", "etc");

    public IReadOnlyList<HostsFileEntry> ListFiles(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("Folder path is empty.", nameof(folder));

        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException($"Folder not found: {folder}");

        return Directory.EnumerateFiles(folder)
            .Select(path => new HostsFileEntry(
                Path.GetFileName(path), path, File.GetLastWriteTime(path)))
            .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string ReadContent(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("File not found.", filePath);

        return File.ReadAllText(filePath);
    }

    public string? BackupHosts(string hostsFolder)
    {
        string hostsPath = Path.Combine(hostsFolder, HostsFileName);
        if (!File.Exists(hostsPath))
            return null;

        string backupPath = Path.Combine(
            hostsFolder, BackupPrefix + DateTime.Now.ToString("yyyyMMdd-HHmmss"));

        // Extremely unlikely within the same second, but keep backups unique regardless.
        int suffix = 1;
        while (File.Exists(backupPath))
            backupPath = Path.Combine(
                hostsFolder, $"{BackupPrefix}{DateTime.Now:yyyyMMdd-HHmmss}.{suffix++}");

        File.Copy(hostsPath, backupPath, overwrite: false);
        return backupPath;
    }

    public string? ReplaceHosts(string hostsFolder, string sourceFile)
    {
        if (!File.Exists(sourceFile))
            throw new FileNotFoundException("Source file not found.", sourceFile);

        string hostsPath = Path.Combine(hostsFolder, HostsFileName);

        // If the chosen file IS the current hosts file, there is nothing to do.
        if (File.Exists(hostsPath) &&
            string.Equals(
                Path.GetFullPath(sourceFile), Path.GetFullPath(hostsPath),
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // Stage the new content in the target directory (same volume) so the final swap is atomic.
        string tempPath = Path.Combine(hostsFolder, TempFileName);
        File.Copy(sourceFile, tempPath, overwrite: true);

        try
        {
            string? backupPath = BackupHosts(hostsFolder);

            if (File.Exists(hostsPath))
            {
                // Atomic on the same volume: hosts is never absent at any instant.
                File.Replace(tempPath, hostsPath, destinationBackupFileName: null);
            }
            else
            {
                File.Move(tempPath, hostsPath);
            }

            return backupPath;
        }
        catch
        {
            // Clean up the staged file so a failed attempt leaves no litter behind.
            TryDelete(tempPath);
            throw;
        }
    }

    public string RestoreLatestBackup(string hostsFolder)
    {
        string latest = Directory.EnumerateFiles(hostsFolder, BackupPrefix + "*")
            .OrderByDescending(p => File.GetLastWriteTimeUtc(p))
            .FirstOrDefault()
            ?? throw new FileNotFoundException(
                $"No '{BackupPrefix}*' backup found in {hostsFolder}.");

        // Reuse the safe-replace path: restoring is just replacing hosts with the backup file.
        ReplaceHosts(hostsFolder, latest);
        return latest;
    }

    public bool IsBackupFile(string fileName) =>
        Path.GetFileName(fileName).StartsWith(BackupPrefix, StringComparison.OrdinalIgnoreCase);

    public void DeleteBackup(string filePath)
    {
        if (!IsBackupFile(filePath))
            throw new InvalidOperationException(
                $"Refusing to delete '{Path.GetFileName(filePath)}': only backup files " +
                $"('{BackupPrefix}*') can be deleted.");

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Backup file not found.", filePath);

        File.Delete(filePath);
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Best-effort cleanup; never mask the original exception.
        }
    }
}
