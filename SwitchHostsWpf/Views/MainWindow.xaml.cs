using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SwitchHostsWpf.Views;

/// <summary>
/// Code-behind is intentionally minimal: the DataContext (a MainViewModel) is assigned by App
/// at startup, and all application logic lives in the ViewModel and services.
///
/// The find-in-preview handlers below are the one exception. Searching within a TextBox is a pure
/// view interaction — it manipulates the control's selection and scroll position — so it lives here
/// against the named preview control rather than in the (UI-free, testable) ViewModel.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e) => HandleFindKeys(e);

    private void PreviewBox_KeyDown(object sender, KeyEventArgs e) => HandleFindKeys(e);

    private void HandleFindKeys(KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.F3)
            return;

        bool backward = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        Find(forward: !backward);
        e.Handled = true;
    }

    private void FindNext_Click(object sender, RoutedEventArgs e) => Find(forward: true);

    private void FindPrev_Click(object sender, RoutedEventArgs e) => Find(forward: false);

    // Recompute the match count as the user types, without moving the selection.
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateStatus();

    // A new file was selected: clear any stale match count.
    private void PreviewBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateStatus();

    /// <summary>
    /// Selects and scrolls to the next (or previous) case-insensitive match of the search term,
    /// wrapping around the ends of the text. Highlight stays visible while focus remains in the
    /// search box thanks to IsInactiveSelectionHighlightEnabled on the preview box.
    /// </summary>
    private void Find(bool forward)
    {
        string text = PreviewBox.Text;
        string term = SearchBox.Text;
        List<int> matches = FindAll(text, term);

        if (matches.Count == 0)
        {
            SearchStatus.Text = term.Length == 0 ? string.Empty : "No matches";
            return;
        }

        int target;
        if (forward)
        {
            int after = PreviewBox.SelectionStart + PreviewBox.SelectionLength;
            target = matches.FindIndex(m => m >= after);
            if (target < 0) target = 0; // wrap to first
        }
        else
        {
            int before = PreviewBox.SelectionStart;
            target = matches.FindLastIndex(m => m < before);
            if (target < 0) target = matches.Count - 1; // wrap to last
        }

        int pos = matches[target];

        // Focus the preview so the selection is drawn with the active (amber) highlight brush.
        // A read-only TextBox that has never held focus does not paint an inactive selection,
        // which is why relying on IsInactiveSelectionHighlightEnabled alone showed nothing.
        PreviewBox.Focus();
        PreviewBox.Select(pos, term.Length);

        int line = PreviewBox.GetLineIndexFromCharacterIndex(pos);
        if (line >= 0)
            PreviewBox.ScrollToLine(line);

        SearchStatus.Text = $"{target + 1} of {matches.Count}";
    }

    private void UpdateStatus()
    {
        // SearchStatus/SearchBox may be null while XAML is still being initialized.
        if (SearchStatus is null || SearchBox is null || PreviewBox is null)
            return;

        string term = SearchBox.Text;
        if (term.Length == 0)
        {
            SearchStatus.Text = string.Empty;
            return;
        }

        int count = FindAll(PreviewBox.Text, term).Count;
        SearchStatus.Text = count == 0 ? "No matches" : $"{count} match(es)";
    }

    /// <summary>Returns the start indices of all non-overlapping, case-insensitive matches.</summary>
    private static List<int> FindAll(string text, string term)
    {
        var matches = new List<int>();
        if (term.Length == 0 || text.Length == 0)
            return matches;

        int i = 0;
        while ((i = text.IndexOf(term, i, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            matches.Add(i);
            i += term.Length;
        }

        return matches;
    }
}
