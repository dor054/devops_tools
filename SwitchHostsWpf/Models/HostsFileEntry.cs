namespace SwitchHostsWpf.Models;

/// <summary>
/// A single candidate file shown in the file list: its display name and full path.
/// </summary>
public sealed record HostsFileEntry(string Name, string FullPath)
{
    public override string ToString() => Name;
}
