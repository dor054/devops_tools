# SwitchHostsWpf

A small Windows desktop utility for swapping the system `hosts` file
(`C:\Windows\System32\drivers\etc\hosts`) — useful for pointing domains at
dev / staging / prod environments during DevOps work.

This is a modern, better-architected rewrite of the older Python + PySimpleGUI
`switchHosts` tool (kept alongside in `../switchHosts`). It replicates the core
functionality and adds safety features the original lacked.

## Features

- Browse a folder (defaults to the Windows `etc` folder) and list its files.
- Select a file to preview its content in a read-only pane.
- **Find in preview** — a search box over the preview highlights and navigates matches
  (Enter = next, Shift+Enter = previous; Prev/Next buttons; live match count), case-insensitive.
- **Replace hosts file** — swaps the system `hosts` with the selected file, after confirmation.
- **Automatic backup** — the current `hosts` is copied to `hosts.bak.<yyyyMMdd-HHmmss>`
  before every replacement.
- **Safe/atomic swap** — the new content is staged and swapped in with `File.Replace`, so
  there is never an instant where `hosts` is missing (the original tool deleted first, risking
  a machine with no hosts file if the copy failed).
- **Restore latest backup** — one click restores the most recent `hosts.bak.*`.
- **Delete backup** — removes the selected backup file (enabled only for `hosts.bak.*` files, so
  the live `hosts` file and other files cannot be deleted by accident).
- **Admin elevation** — the app manifest requests administrator rights (required to write the
  system hosts file); a warning banner appears if it is somehow running unelevated.
- **Visible errors** — failures surface as dialogs, never silently swallowed.

## Architecture

MVVM, with a clean separation that keeps the ViewModel UI-free and testable:

```
App.xaml(.cs)            Composition root: constructs services + main window.
Views/MainWindow.xaml    UI only (data-bound); minimal code-behind.
ViewModels/MainViewModel Observable state + commands (CommunityToolkit.Mvvm source generators).
Services/HostsService    All file logic: list, read, backup, atomic replace, restore.
Services/DialogService   Confirm / info / error dialogs (abstracted via IDialogService).
Models/HostsFileEntry    A listed file (name + full path).
app.manifest             requestedExecutionLevel = requireAdministrator.
```

- `HostsService` methods throw on failure (they never swallow errors) so the ViewModel can
  report them. This is the safety-critical code and is covered by the verification below.
- `IHostsService` / `IDialogService` interfaces keep `MainViewModel` decoupled from the file
  system and WPF, so it can be unit-tested with fakes.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### NuGet source

This project restores one public package (`CommunityToolkit.Mvvm`) from **nuget.org**. A
project-local `NuGet.config` is included that points restore at nuget.org, because the machine's
default NuGet source is a private internal feed. This file is scoped to this folder and does not
change any global NuGet configuration.

## Build & run

```powershell
# Build
dotnet build -c Release

# Run (Windows will prompt for elevation via UAC)
dotnet run -c Release
```

## Publish a single self-contained .exe

```powershell
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The resulting `SwitchHostsWpf.exe` (under `bin\Release\net9.0-windows\win-x64\publish\`) runs on
machines without the .NET runtime installed.

## Notes

- Writing to `C:\Windows\System32\drivers\etc` requires administrator rights; the app requests
  them automatically at launch.
- Backups accumulate as `hosts.bak.<timestamp>` in the hosts folder; delete old ones manually if
  they pile up.
