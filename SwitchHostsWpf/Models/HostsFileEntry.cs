namespace SwitchHostsWpf.Models;

/// <summary>
/// A single candidate file shown in the file list: its display name, full path, and last-modified
/// timestamp.
/// </summary>
public sealed record HostsFileEntry(string Name, string FullPath, DateTime LastModified)
{
    public string LastModifiedDisplay => LastModified.ToString("yyyy-MM-dd HH:mm");

    public override string ToString() => Name;
}
