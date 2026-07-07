using SwitchHostsWpf.Models;

namespace SwitchHostsWpf.Services;

/// <summary>
/// All file-system logic for browsing candidate files and swapping the Windows hosts file.
/// Methods throw on failure (they never silently swallow errors) so the caller can surface them.
/// </summary>
public interface IHostsService
{
    /// <summary>The default hosts folder (<c>C:\Windows\System32\drivers\etc</c>).</summary>
    string DefaultHostsFolder { get; }

    /// <summary>Lists the files (not sub-directories) in <paramref name="folder"/>.</summary>
    IReadOnlyList<HostsFileEntry> ListFiles(string folder);

    /// <summary>Reads the full text content of a file.</summary>
    string ReadContent(string filePath);

    /// <summary>
    /// Backs up the current <c>hosts</c> file in <paramref name="hostsFolder"/> to
    /// <c>hosts.bak.&lt;yyyyMMdd-HHmmss&gt;</c>. Returns the backup path, or <c>null</c> if there was
    /// no existing hosts file to back up.
    /// </summary>
    string? BackupHosts(string hostsFolder);

    /// <summary>
    /// Safely replaces the <c>hosts</c> file in <paramref name="hostsFolder"/> with the content of
    /// <paramref name="sourceFile"/>. Backs up the current hosts first, then performs an atomic swap
    /// so there is never a moment where <c>hosts</c> is missing.
    /// </summary>
    /// <returns>The backup path created (or <c>null</c> if there was no prior hosts file).</returns>
    string? ReplaceHosts(string hostsFolder, string sourceFile);

    /// <summary>
    /// Finds the most recent <c>hosts.bak.*</c> backup in <paramref name="hostsFolder"/> and restores
    /// it over <c>hosts</c>. Throws if no backup exists.
    /// </summary>
    /// <returns>The backup path that was restored.</returns>
    string RestoreLatestBackup(string hostsFolder);

    /// <summary>True if the file name looks like a backup this app created (<c>hosts.bak.*</c>).</summary>
    bool IsBackupFile(string fileName);

    /// <summary>
    /// Deletes a backup file. Throws <see cref="InvalidOperationException"/> if the path is not a
    /// backup file, guarding against deleting <c>hosts</c> itself or unrelated files.
    /// </summary>
    void DeleteBackup(string filePath);
}
