# Gomium Browser

A full-featured desktop web browser built with **C# / WPF** and **Microsoft WebView2** (Chromium engine). Designed with a **Windows 7 Aero Glass** aesthetic and Chrome-inspired UX.

---

## Prerequisites

| Requirement | Version |
|-------------|---------|
| .NET SDK    | 8.0+    |
| Visual Studio | 2022 17.x+ (or `dotnet` CLI) |
| WebView2 Runtime | Ships with NuGet package |
| Windows    | 10 / 11 (7/8 compatible with restrictions) |

---

## Build & Run

```bash
# Restore packages and build
dotnet restore
dotnet build

# Run
dotnet run
```

Or open `GomiumBrowser.sln` in Visual Studio 2022 and press **F5**.

---

## Project Structure

```
GomiumBrowser/
├── App.xaml / App.xaml.cs          – Application entry point
├── GlobalUsings.cs                  – Global using directives
│
├── Models/                          – Pure data classes
│   ├── BookmarkItem.cs
│   ├── HistoryItem.cs
│   ├── DownloadItem.cs
│   └── BrowserSettings.cs
│
├── Tabs/
│   └── BrowserTab.cs               – Tab view-model (INotifyPropertyChanged)
│
├── Bookmarks/
│   └── BookmarkManager.cs          – CRUD + JSON persistence
│
├── History/
│   └── HistoryManager.cs           – Visit recording, search, clear
│
├── Downloads/
│   └── DownloadManager.cs          – ObservableCollection of DownloadItem
│
├── Settings/
│   └── SettingsManager.cs          – Load/save BrowserSettings
│
├── Utilities/
│   ├── AppPaths.cs                 – All file system paths
│   ├── UrlHelper.cs                – URL vs search detection
│   └── JsonStorage.cs              – Newtonsoft.Json helpers
│
├── UI/
│   ├── MainWindow.xaml/.cs         – Main window, tab management
│   ├── Themes/
│   │   ├── AeroTheme.xaml          – Colours, fonts, shadows
│   │   └── ControlStyles.xaml      – Button, TextBox, toggle styles
│   ├── Controls/
│   │   ├── BrowserTabContent.xaml/.cs  – WebView2 + internal page host
│   │   └── TabItemControl.xaml/.cs     – Single tab header
│   └── Dialogs/
│       └── BookmarkEditDialog.xaml/.cs – Edit bookmark title/URL
│
└── Pages/                           – Internal browser pages
    ├── NewTabPage.xaml/.cs
    ├── HistoryPage.xaml/.cs
    ├── BookmarksPage.xaml/.cs
    ├── DownloadsPage.xaml/.cs
    ├── SettingsPage.xaml/.cs
    └── ErrorPage.xaml/.cs
```

---

## Features

### Tabbed Browsing
- Unlimited tabs with favicon and title display
- `+` button / **Ctrl+T** to open new tab
- ✕ button or **middle-click** to close tab
- **Ctrl+W** closes active tab

### Address / Search Bar
- Automatically detects URL vs. search query
- Falls back to Google (or configured engine) for plain text
- **Ctrl+L** focuses the bar and selects all text
- Enter navigates; Escape cancels

### Navigation Controls
- ← Back, → Forward, ↻ Refresh / ✕ Stop, ⌂ Home
- **F5** to reload, **Alt+Left/Right** for back/forward

### Bookmarks
- ☆ star button or **Ctrl+D** bookmarks the current page
- Bookmarks bar shows saved pages at a glance
- Full bookmarks manager at `internal://bookmarks`
- Edit/delete bookmarks inline

### History
- All visited pages recorded automatically (up to 10,000 entries)
- **Ctrl+H** opens history page with full-text search
- Per-entry delete and "Clear All" option

### Downloads
- **Ctrl+J** opens the downloads panel
- Tracks progress, size, and completion status
- Download folder configurable in Settings

### Settings (`internal://settings`)
- Homepage, default search engine
- Dark/light mode toggle, bookmarks bar visibility
- Popup blocker, ad blocker (experimental)
- Default download folder browser

### Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| Ctrl+T | New tab |
| Ctrl+W | Close tab |
| Ctrl+L | Focus address bar |
| Ctrl+D | Bookmark page |
| Ctrl+H | History |
| Ctrl+J | Downloads |
| F5 | Reload |
| Ctrl+Shift+Del | Settings (clear data) |

### Security
- Popup blocker (on by default)
- HTTPS padlock indicator
- Dangerous download warning (WebView2 built-in)
- Camera/microphone permission prompts (WebView2 native)

### Developer Tools
- Menu → Developer Tools opens Chromium DevTools window

---

## Data Storage

All user data is stored in:
```
%APPDATA%\GomiumBrowser\
├── bookmarks.json
├── history.json
├── settings.json
├── downloads.json
└── WebView2Data\      ← Chromium profile (cookies, cache, etc.)
```

---

## Extending Gomium

- **Ad Blocker**: Intercept `WebResourceRequested` in `BrowserTabContent` and cancel matching requests from a block-list.
- **Multiple Profiles**: Add a profile selector that uses different `WebView2Data\<profile>` directories.
- **Custom New Tab**: Replace `NewTabPage.xaml` with rich widgets (weather, news, etc.).
- **Extensions**: WebView2 supports loading CRX extensions via `CoreWebView2BrowserExtension`.

---

## License

MIT – free to use, fork, and extend.
