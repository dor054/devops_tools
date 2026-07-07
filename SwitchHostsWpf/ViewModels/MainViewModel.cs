using System.Collections.ObjectModel;
using System.IO;
using System.Security.Principal;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwitchHostsWpf.Models;
using SwitchHostsWpf.Services;

namespace SwitchHostsWpf.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IHostsService _hosts;
    private readonly IDialogService _dialogs;

    public MainViewModel(IHostsService hosts, IDialogService dialogs)
    {
        _hosts = hosts;
        _dialogs = dialogs;

        _folder = _hosts.DefaultHostsFolder;
        IsElevated = DetectElevation();

        LoadFiles();
    }

    /// <summary>Folder being browsed. Changing it reloads the file list.</summary>
    [ObservableProperty]
    private string _folder;

    public ObservableCollection<HostsFileEntry> Files { get; } = new();

    /// <summary>File selected in the list; drives the preview and enables Replace.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReplaceHostsCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteBackupCommand))]
    private HostsFileEntry? _selectedFile;

    [ObservableProperty]
    private string _previewContent = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>Whether the process is running elevated (admin). Surfaced as a warning if not.</summary>
    public bool IsElevated { get; }

    public bool IsNotElevated => !IsElevated;

    partial void OnFolderChanged(string value) => LoadFiles();

    partial void OnSelectedFileChanged(HostsFileEntry? value)
    {
        if (value is null)
        {
            PreviewContent = string.Empty;
            return;
        }

        try
        {
            PreviewContent = _hosts.ReadContent(value.FullPath);
            StatusMessage = value.FullPath;
        }
        catch (Exception ex)
        {
            PreviewContent = string.Empty;
            _dialogs.Error($"Could not read file:\n\n{ex.Message}", "Read error");
        }
    }

    [RelayCommand]
    private void LoadFiles()
    {
        HostsFileEntry? previous = SelectedFile;
        Files.Clear();

        try
        {
            foreach (HostsFileEntry entry in _hosts.ListFiles(Folder))
                Files.Add(entry);

            StatusMessage = $"{Files.Count} file(s) in {Folder}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Cannot list folder: {ex.Message}";
        }

        // Preserve the selection across a refresh when the same file still exists.
        SelectedFile = previous is null
            ? null
            : Files.FirstOrDefault(f =>
                string.Equals(f.FullPath, previous.FullPath, StringComparison.OrdinalIgnoreCase));
    }

    [RelayCommand]
    private void BrowseFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select folder containing candidate hosts files",
            InitialDirectory = Directory.Exists(Folder) ? Folder : _hosts.DefaultHostsFolder,
        };

        if (dialog.ShowDialog() == true)
            Folder = dialog.FolderName;
    }

    private bool CanReplaceHosts() => SelectedFile is not null;

    [RelayCommand(CanExecute = nameof(CanReplaceHosts))]
    private void ReplaceHosts()
    {
        HostsFileEntry? file = SelectedFile;
        if (file is null)
            return;

        if (!_dialogs.Confirm(
                $"Replace the system hosts file with \"{file.Name}\"?\n\n" +
                "The current hosts file will be backed up first.",
                "Confirm hosts replacement"))
        {
            return;
        }

        try
        {
            string? backup = _hosts.ReplaceHosts(_hosts.DefaultHostsFolder, file.FullPath);
            string backupNote = backup is null
                ? "(no previous hosts file existed to back up)."
                : $"Previous hosts backed up to:\n{backup}";

            _dialogs.Info($"Hosts file replaced with \"{file.Name}\".\n\n{backupNote}", "Done");
            LoadFiles();
        }
        catch (Exception ex)
        {
            _dialogs.Error($"Failed to replace hosts file:\n\n{ex.Message}", "Replace error");
        }
    }

    private bool CanDeleteBackup() => SelectedFile is not null && _hosts.IsBackupFile(SelectedFile.Name);

    [RelayCommand(CanExecute = nameof(CanDeleteBackup))]
    private void DeleteBackup()
    {
        HostsFileEntry? file = SelectedFile;
        if (file is null)
            return;

        if (!_dialogs.Confirm(
                $"Delete backup \"{file.Name}\"?\n\nThis cannot be undone.",
                "Confirm delete"))
        {
            return;
        }

        try
        {
            _hosts.DeleteBackup(file.FullPath);
            StatusMessage = $"Deleted {file.Name}";
            LoadFiles();
        }
        catch (Exception ex)
        {
            _dialogs.Error($"Failed to delete backup:\n\n{ex.Message}", "Delete error");
        }
    }

    [RelayCommand]
    private void RestoreBackup()
    {
        if (!_dialogs.Confirm(
                "Restore the most recent hosts backup over the current hosts file?",
                "Confirm restore"))
        {
            return;
        }

        try
        {
            string restored = _hosts.RestoreLatestBackup(_hosts.DefaultHostsFolder);
            _dialogs.Info($"Restored hosts from:\n{restored}", "Restored");
            LoadFiles();
        }
        catch (Exception ex)
        {
            _dialogs.Error($"Failed to restore backup:\n\n{ex.Message}", "Restore error");
        }
    }

    private static bool DetectElevation()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }
}
