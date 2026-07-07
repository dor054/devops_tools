namespace SwitchHostsWpf.Services;

/// <summary>
/// Abstracts user-facing dialogs so the ViewModel stays UI-free and unit-testable.
/// </summary>
public interface IDialogService
{
    /// <summary>Shows a Yes/No confirmation. Returns true if the user chose Yes.</summary>
    bool Confirm(string message, string title);

    /// <summary>Shows an informational message.</summary>
    void Info(string message, string title);

    /// <summary>Shows an error message.</summary>
    void Error(string message, string title);
}
