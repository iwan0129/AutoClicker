# Auto Clicker GUI

<p align="center">
  <img src="AutoClicker.Desktop/Assets/app.png" alt="Auto Clicker GUI logo" width="144">
</p>

<p align="center">
  <strong>Keyboard and mouse input automation for Windows</strong><br>
  Record a sequence of keys, mouse clicks, and typed text, then replay it on a configurable delay.
</p>

<p align="center">
  <a href="https://github.com/iwan0129/Auto-Clicker-GUI/actions/workflows/ci.yml">
    <img src="https://github.com/iwan0129/Auto-Clicker-GUI/actions/workflows/ci.yml/badge.svg?branch=master" alt="CI">
  </a>
  &nbsp; Windows 10 1809+ &nbsp; .NET 10
</p>

<p align="center">
  <img src="docs/screenshot.png" alt="Auto Clicker GUI" width="900">
</p>

Auto Clicker GUI is a Windows x64 desktop automation tool with a Blazor UI rendered in a WebView2 control. It records keyboard keys, mouse buttons, and typed text into an ordered list, then replays that list repeatedly through the Windows `SendInput` API with a user-configurable delay. Input capture uses `GetAsyncKeyState` polling on a background thread. The app runs with a standard (non-elevated) user token and needs no administrator rights.

---

## Contents

- [Quick start](#quick-start)
- [Features](#features)
- [Architecture](#architecture)
- [Solution structure](#solution-structure)
- [Prerequisites and dependencies](#prerequisites-and-dependencies)
- [Configuration](#configuration)
- [Build, publish, and tooling](#build-publish-and-tooling)
- [Typical workflow](#typical-workflow)
- [Tests and continuous integration](#tests-and-continuous-integration)
- [Security notes](#security-notes)
- [Current limitations](#current-limitations)
- [Codebase guide](#codebase-guide)

## Quick start

You need Windows 10 version 1809 or later (x64) and the .NET 10 SDK. The app runs with a standard user token and needs no administrator rights.

From the repository root, restore and run the app:

```powershell
dotnet restore Auto-Clicker-GUI.slnx
dotnet run --project AutoClicker.Desktop\AutoClicker.Desktop.csproj
```

## Features

### Input recording

- Record keyboard keys and mouse buttons by pressing them while recording is active.
- Capture left, middle, and right mouse clicks as well as letters, digits, function keys (F1–F12), and common special keys (Enter, Tab, Space, Shift, Ctrl, Alt, Caps Lock, Escape, Backspace, Insert, Delete).
- Capture punctuation (`;` `,` `-` `.` `+`) as their virtual-key equivalents.
- Add typed text through the **Add Text** field; each character is converted to the keystrokes that produce it, including `Shift` for uppercase letters and `KEYEVENTF_UNICODE` for non-ASCII characters (Cyrillic, accented letters, etc.).
- Reorder the recorded sequence with the up and down buttons on each entry.
- Remove a single selected key or clear the whole list.

### Input replay

- Replay the recorded sequence repeatedly with a configurable delay between inputs.
- Choose the delay unit: milliseconds, seconds, minutes, or hours.
- Set a **repeat count** (0 = infinite) to limit how many times the sequence plays.
- Add **jitter** (±%) to randomize the delay between inputs for more natural timing.
- Set a **per-key delay** on any recorded entry to override the global delay for that input.
- Start and stop replay from the **Start Sending** button or from a configurable global hotkey (default `F2`).
- Combine modifier keys with the following key (for example `Shift` + a letter) into a single press so the pair is sent atomically.

### Hotkeys

- Set the global start/stop hotkey by hovering the **Start Key** field and pressing a key.
- The hotkey toggles replay on and off without touching the window.

## Architecture

A Blazor UI rendered in a WebView2 control owns the user interface and talks to an `AutoClickerService` that coordinates the background work. A key-logger thread polls `GetAsyncKeyState` for every virtual key and raises press events; an input-sender task replays the recorded list through `SendInput` with the configured delay.

```text
Home.razor (Blazor UI in WebView2)
        │
        └── AutoClickerService
                 │
                 ├── KeyLogger thread ── GetAsyncKeyState(0..255) ── OnKeyPressEvent
                 │        │
                 │        ├── Recording: append InputData to the list
                 │        └── Hotkey capture: set the start key
                 │
                 ├── AddText ── InputUtilities.ParseToInputData ── append InputData
                 │
                 └── InputSender task ── InputData.Send / SendCombined ── SendInput
```

`InputData` wraps a single virtual key, classifies it as mouse or keyboard, and builds the `INPUT` array that `SendInput` consumes. `SpecialKeys` holds the virtual-key constants, the display-name table, and the character-to-virtual-key lookup. See the [codebase guide](docs/codebase.md) for detailed runtime flows and component responsibilities.

## Solution structure

| Path | Purpose |
|---|---|
| `AutoClicker.Desktop` | Blazor/WebView2 app: host window, Blazor UI, key logger, input sender, and input model. |
| `AutoClicker.Desktop.Tests` | Windows-targeted MSTest coverage for the input model, key table, and text parsing. |
| `docs/codebase.md` | Architecture, data flows, and contributor workflow. |
| `Auto-Clicker-GUI.slnx` | Solution containing the app and test projects. |

## Prerequisites and dependencies

- Windows 10 version 1809 or later, x64.
- .NET 10 SDK.
- The WebView2 runtime (bundled with Windows 11 and most Windows 10 builds; otherwise installable from Microsoft).

The app uses the Blazor WebView2 package for its UI and Windows `user32.dll` P/Invoke for input capture and replay.

## Configuration

Settings and recorded sequences are persisted to `%LOCALAPPDATA%\AutoClicker\settings.json` and restored on startup. Defaults are:

- Input delay: `300` milliseconds.
- Repeat count: `0` (infinite).
- Jitter: `0`% (no randomization).
- Start hotkey: `F2`.

Change the delay, its unit, repeat count, and jitter in the **Settings** card. Change the start hotkey by hovering the **Start key** field and pressing a key. Set a per-key delay on any recorded entry to override the global delay for that input. Values reset to the defaults when the app restarts.

## Build, publish, and tooling

The [Quick start](#quick-start) commands restore and run the app. To build in release mode:

```powershell
dotnet build AutoClicker.Desktop\AutoClicker.Desktop.csproj --configuration Release
```

To publish a single-file Windows x64 executable:

```powershell
dotnet publish AutoClicker.Desktop\AutoClicker.Desktop.csproj --configuration Release
```

The published output is a self-contained `win-x64` executable. The app serves its static web assets from the `wwwroot` folder next to the executable, so when distributing a build keep the published `wwwroot` folder together with the `.exe`.

## Typical workflow

1. Press **Start Recording**, then press the keys and mouse buttons you want to replay.
2. Use the **Add Text** field to insert typed text, and reorder or remove entries with the row buttons.
3. Press **Stop Recording** when the sequence is complete.
4. Set the input delay and unit in **Settings**, and the start hotkey by hovering the **Start key** field.
5. Press **Start Sending** (or the hotkey) to begin replay, and press it again to stop.

## Tests and continuous integration

Run the Windows-targeted MSTest suite from the repository root:

```powershell
dotnet test AutoClicker.Desktop.Tests\AutoClicker.Desktop.Tests.csproj
```

The GitHub Actions workflow restores and builds the .NET solution, runs the test project, and checks for vulnerable NuGet packages.

## Security notes

- The app runs with a standard user token, and `SendInput` can deliver input to any window the user can access. Use it only where automated input is expected and authorized.
- While recording, the key logger reads global key state. Avoid recording in contexts where keystrokes are sensitive.
- The app persists its profile (recorded sequence, delay, repeat count, jitter, and start key) to `%LOCALAPPDATA%\AutoClicker\settings.json`, and stores WebView2 browser data (cache, cookies, and session state) under `%LOCALAPPDATA%\AutoClicker\WebView2`. Both locations are per-user and are not shared or uploaded.

## Current limitations

- Mouse clicks are replayed in place; there is no cursor movement or coordinate targeting.
- There is no saved-profile or import/export support for input sequences.

## Codebase guide

For detailed architecture, runtime data flows, source map, and contributor workflow, see the [Auto Clicker GUI codebase guide](docs/codebase.md).
