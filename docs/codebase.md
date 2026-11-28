# Auto Clicker GUI codebase guide

This guide describes the app's architecture, runtime data flows, project layout, and contributor workflow. The user-facing feature list and quick-start commands remain in the [README](../README.md).

## Application at a glance

Auto Clicker GUI is a Windows x64 desktop automation tool. A Blazor UI rendered in a WebView2 control presents the recorded input list and the recording, replay, delay, and hotkey controls. An `AutoClickerService` coordinates the background work: a key-logger thread polls `GetAsyncKeyState` for every virtual key and raises press events, and an input-sender task replays the recorded list through `SendInput` with the configured delay.

The solution contains `AutoClicker.Desktop` and `AutoClicker.Desktop.Tests`. The app uses the Blazor WebView2 package for its UI and `user32.dll` P/Invoke for input capture and replay.

```mermaid
flowchart LR
    User --> Home["Home.razor (Blazor UI)"]
    Home --> Svc["AutoClickerService"]
    Svc --> Logger["KeyLogger thread"]
    Logger --> GAKS["GetAsyncKeyState(0..255)"]
    GAKS --> Event["OnKeyPressEvent"]
    Event -->|recording| List["InputList of InputData"]
    Event -->|hotkey capture| StartKey["StartKey"]
    Event -->|hotkey pressed| Toggle["Toggle replay"]
    Svc --> AddText["AddText"]
    AddText --> Parse["InputUtilities.ParseToInputData"]
    Parse --> List
    Svc --> Sender["InputSender task"]
    Sender --> List
    Sender --> Send["InputData.Send / SendCombined"]
    Send --> SI["SendInput"]
```

## Repository layout

### `AutoClicker.Desktop`

The Windows app, user interface, background threads, and input model live here.

| Area | Files | Responsibility |
|---|---|---|
| Blazor host | `App.xaml`, `App.xaml.cs` | Define the WPF host entry point and the dependency-injection container. |
| Host window | `MainWindow.xaml`, `MainWindow.xaml.cs` | Host the WebView2 control that renders the Blazor UI. |
| Blazor UI | `Components/Home.razor`, `wwwroot/index.html`, `wwwroot/app.css` | Present the recorded-key list and the recording, replay, delay, and hotkey controls; talk to the service. |
| Service | `Services/AutoClickerService.cs` | Own the key logger and input sender, route key events into the input list, and expose the recording, replay, delay, and hotkey operations to the UI. |
| Key capture | `Tools/KeyLogger.cs` | Poll `GetAsyncKeyState` for virtual keys 0–255 on a background thread and raise press/hold events. |
| Input model | `Data/InputData.cs`, `Data/InputList.cs`, `Data/SpecialKeys.cs` | Represent a single recorded input and its `INPUT` array, hold the ordered input list with swap support, and provide virtual-key constants, the display-name table, and the character-to-virtual-key lookup. |
| Text parsing | `Utilities/InputUtilities.cs` | Convert typed text into an ordered sequence of `InputData`, adding `Shift` for uppercase letters and mapping punctuation to virtual keys. |
| Native interop | `NativeMethods.cs` | Declare the `user32.dll` P/Invoke surface (`GetAsyncKeyState`, `SendInput`, `SetForegroundWindow`) and the `INPUT` struct and flag constants. |
| Helpers | `Utilities/Extensions.cs` | Provide a `Key`-to-`char` conversion and a multi-value equality helper. |
| App resources | `app.manifest`, `Assets/app.ico`, `Assets/app.png` | Run with a standard (asInvoker) token and declare compatibility; provide the window and notification-area icon. |

### `AutoClicker.Desktop.Tests`

The Windows-targeted MSTest project contains focused tests for the input model, the special-key table, and text parsing.

| File | Covers |
|---|---|
| `SpecialKeysTests.cs` | Virtual-key classification, display-name formatting, and the character-to-virtual-key lookup. |
| `InputDataTests.cs` | Mouse vs. keyboard classification and the `INPUT` arrays built for sending. |
| `InputListTests.cs` | List add/remove/swap behavior. |
| `InputUtilitiesTests.cs` | Text-to-keystroke conversion, including `Shift` for uppercase letters and punctuation mapping. |
| `ExtensionsTests.cs` | `Key`-to-`char` conversion and the multi-value equality helper. |

### Build and dependency configuration

- `Auto-Clicker-GUI.slnx` includes the app and test projects.
- `Directory.Build.props` enables recommended .NET analyzers and deterministic builds.
- `Directory.Packages.props` enables central package management; the app declares no package versions.
- `NuGet.Config` restricts package sources to NuGet.org.

## Startup and lifecycle

`App` sets up the dependency-injection container and registers `AutoClickerService`. `MainWindow`'s constructor creates the `BlazorWebView`, points it at `wwwroot/index.html`, and hosts it in a `WindowsFormsHost`. `Home.razor` subscribes to the service's state events when it initializes. The service starts the key-logger thread and the input-sender task, and sets the default start hotkey to `F2`.

The input-sender task loops while the app is open. On each iteration, if replay is active it snapshots the input list and sends each entry (combining a modifier with the following key when applicable), awaiting the configured delay between entries. The loop awaits briefly between iterations so it can observe a stop request.

When the app exits, `App.OnExit` disposes the service, which stops the key logger and signals the input-sender task to exit. The key-logger thread is a background thread, so the process exits cleanly.

## Recording flow

1. The user presses **Start Recording**, which toggles the recording flag.
2. While recording, each key-press event from the key logger appends an `InputData` for the pressed virtual key to the input list and refreshes the grid.
3. The user can add typed text through the **Add Text** field, reorder entries with the up and down buttons, remove an entry, or clear the list.
4. Pressing **Stop Recording** ends recording. If the last recorded entry is a left-mouse click, it is removed so the sequence does not end on a click.

## Replay flow

1. The user sets the input delay and unit in **Settings** and the start hotkey by hovering the **Start key** field.
2. Pressing **Start Sending** (or the hotkey) toggles the replay flag.
3. The input-sender task detects the flag, snapshots the input list, and sends each entry through `SendInput`, awaiting the configured delay between entries.
4. A modifier key followed by a non-special key is sent as a combined press so the pair is delivered atomically.
5. Pressing **Start Sending** (or the hotkey) again clears the replay flag and stops the current pass.

## Input model

`InputData` wraps a single virtual key. Its constructor classifies the key as mouse or keyboard using `SpecialKeys.IsMouseButton`, builds the display name from the special-key table (falling back to the character), and constructs the `INPUT` array that `SendInput` consumes:

- Mouse keys produce a down event followed by an up event using the matching `MOUSEEVENTF` flags.
- Keyboard keys produce a key-down event followed by a key-up event (`KEYEVENTF_KEYUP`).

`Send` submits the entry's `INPUT` array. `SendCombined` interleaves a modifier's key-down before the target key and the modifier's key-up after it, so the pair is sent as one atomic sequence.

`InputList` is an `IList<InputData>` over a `List<T>` that adds a `Swap` operation used by the reorder buttons.

`SpecialKeys` holds the virtual-key constants, a dictionary mapping virtual keys to display names, and `TryGetVKeyForChar` for the reverse lookup used by text parsing.

## Text parsing

`InputUtilities.ParseToInputData` walks the text character by character:

- Newlines become an Enter key; carriage returns are skipped.
- Spaces become a Space key.
- Uppercase letters become a `Shift` key followed by the letter.
- Lowercase letters and digits become their uppercase virtual-key equivalent (Windows VKey codes for letters are always uppercase, 0x41–0x5A; lowercase ASCII codes 0x61–0x7A collide with F-key codes 0x70–0x7B).
- Punctuation is resolved through `SpecialKeys.TryGetVKeyForChar`.
- Characters with no VKey mapping (Cyrillic, accented letters, etc.) are sent as `KEYEVENTF_UNICODE` input using the `wScan` field.

## Build and development workflow

### Prerequisites

- Windows 10 version 1809 or later, x64.
- .NET 10 SDK.

### Commands

From the repository root:

```powershell
dotnet restore Auto-Clicker-GUI.slnx
dotnet build AutoClicker.Desktop\AutoClicker.Desktop.csproj
dotnet run --project AutoClicker.Desktop\AutoClicker.Desktop.csproj
```

To run the tests:

```powershell
dotnet test AutoClicker.Desktop.Tests\AutoClicker.Desktop.Tests.csproj
```

To publish a single-file Windows x64 executable:

```powershell
dotnet publish AutoClicker.Desktop\AutoClicker.Desktop.csproj --configuration Release
```

## Settings persistence

`AppSettingsService` (in `Services/Settings/`) loads and saves the user profile as JSON at `%LOCALAPPDATA%\AutoClicker\settings.json`. The `AutoClickerSettings` model holds `InputDelay`, `RepeatCount`, `JitterPercent`, `StartKey`, and the recorded `Inputs` list. Saves are atomic (temp file + rename) and gated by a `SemaphoreSlim`. `AutoClickerService` loads the profile in its constructor and calls `SaveSettings()` after every state change.

## Extension points

- Add a new special key by adding its virtual-key constant and a display-name entry to `SpecialKeys`; the classification, display, and (for single characters) text-parsing paths pick it up automatically.
- Add a new text-to-keystroke rule in `InputUtilities.ParseToInputData`.
- Change how an input is sent in `InputData.CreateMouseInput`, `CreateKeyboardInput`, `Send`, or `SendCombined`.
- Add a new control in `Components/Home.razor` and wire it to `AutoClickerService`.
- Add tests in `AutoClicker.Desktop.Tests` for any new pure-logic behavior.

## Current product limitations

- Mouse clicks are replayed in place; there is no cursor movement or coordinate targeting.
- There is no saved-profile or import/export support for input sequences.
