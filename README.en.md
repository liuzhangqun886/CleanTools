# CleanTools

> A high-performance, plugin-based Windows system cleaner powered by the Everything SDK.

English | [简体中文](README.md)

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![Platform](https://img.shields.io/badge/platform-Windows-0078D6?logo=windows)
![License](https://img.shields.io/badge/license-MIT-green)
![Status](https://img.shields.io/badge/status-WIP%20%2F%20Alpha-orange)

---

## ⚠️ Project Status: Work In Progress (Alpha)

**This project is under active development and is NOT production-ready.** Current state:

- The core architecture (SDK / Core / PluginHost / UI) is largely stable
- 10 cleaner plugins are implemented; some features are still being polished
- Settings persistence, i18n, and report export are **not yet finished** (see [PLAN.md](PLAN.md))
- No installer, auto-update, or code-signing pipeline yet
- Unit-test coverage is low — only `Core` and the `Browser` plugin have tests
- Documentation is still being organized and may lag behind the code

If you want to contribute or experiment, Fork / Issue / PR are welcome. If you're looking for a polished cleaner, **wait for a future Release**.

---

## What is CleanTools?

CleanTools aims to provide a **plugin-based, extensible** cleaning solution for Windows:

- **Fast search** — millisecond-level full-disk scanning via the [Everything](https://www.voidtools.com/) SDK
- **Plugin architecture** — cleaning rules split into modules (browsers / system / registry / duplicates…), loaded independently
- **Modern UI** — WPF + Material Design + MVVM, dark theme
- **Safe by design** — path whitelist, recycle-bin deletion, declarative plugin permissions

---

## Feature Status

| Module | Status | Notes |
|--------|--------|-------|
| SDK / Core / PluginHost | ✅ Stable | Interface frozen |
| WPF UI (Scan / Clean / Settings / DB) | 🟡 ~95% | Some pages still iterating |
| Browser cleaner (Chrome/Edge) | ✅ Done | |
| Windows temp / logs / Prefetch | ✅ Done | |
| Recycle bin cleaner | ✅ Done | |
| Large file scanner | ✅ Done | |
| Custom directory cleaner | ✅ Done | |
| Rogue software detector | ✅ Done | Rule library to expand |
| Startup item manager | ✅ Done | |
| Uninstall leftovers cleaner | ✅ Done | |
| Registry cleaner | ✅ Done | Use with caution |
| Duplicate file finder | ✅ Done | |
| Disk analyzer | ✅ Done | |
| **Settings persistence (SQLite)** | ⚠️ In progress | See PLAN.md |
| **i18n (EN/CN switch)** | ❌ TODO | See PLAN.md |
| **Report export (HTML/JSON)** | ❌ TODO | See PLAN.md |
| Plugin marketplace | ❌ TODO | |
| Auto update | ❌ TODO | |
| Installer / code signing | ❌ TODO | |

Roadmap: [PLAN.md](PLAN.md) · [Docs/CURRENT_STATUS.md](Docs/CURRENT_STATUS.md)

---

## Known Issues

- **Requires administrator privileges** (`app.manifest` is set to `requireAdministrator`)
- **Everything must be running** in the background, otherwise full-disk search is unavailable
- **No code signing** — Windows SmartScreen will block it; you must allow manually
- The registry cleaner currently lists everything it finds — test on a VM or a non-primary machine first
- Some pages (e.g. clean-result filtering) have performance issues with large datasets
- Test coverage is incomplete; regression checking is mostly manual

---

## Tech Stack

- **Runtime**: .NET 8.0
- **Language**: C# 12.0 (Nullable + ImplicitUsings enabled)
- **UI**: WPF + [MaterialDesignThemes](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit)
- **MVVM**: [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)
- **DI**: Microsoft.Extensions.DependencyInjection
- **Logging**: Serilog
- **Storage**: SQLite
- **Testing**: MSTest + Moq + FsCheck
- **Core dependency**: [Everything SDK](https://www.voidtools.com/support/everything/sdk/)

---

## Quick Start

### Prerequisites

- Windows 10 / 11 (x64)
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Everything](https://www.voidtools.com/) installed and running
- Administrator privileges

### Build & Run

```powershell
# 1. Clone
git clone https://github.com/<your-username>/CleanTools.git
cd CleanTools

# 2. Restore
dotnet restore

# 3. Build
dotnet build CleanTools.sln

# 4. Run (as Administrator)
.\RunUI_Admin.bat
```

### Tests

```powershell
dotnet test tests/CleanTools.Core.Tests
dotnet test tests/CleanTools.Plugin.Browser.Tests
```

### Publish

```powershell
dotnet publish src/CleanTools.UI -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

---

## Project Layout

```
CleanTools/
├── src/
│   ├── CleanTools.SDK/           # Plugin interfaces & base abstractions
│   ├── CleanTools.Core/          # Core services & business logic
│   ├── CleanTools.PluginHost/    # Plugin loading & isolation
│   ├── CleanTools.UI/            # WPF UI + MVVM
│   ├── CleanTools.AdminService/  # Admin-privilege bridge
│   └── Plugins/                  # Built-in plugins (10)
├── tests/                        # Unit tests
├── libs/                         # Everything SDK
├── Docs/                         # Dev documentation
└── PLAN.md                       # Roadmap
```

See [Docs/Architecture/](Docs/Architecture/) for architectural details.

---

## Writing a Plugin

The primary extension point is the **plugin**. To add a new cleaner:

1. Create a project under `src/Plugins/`, reference `CleanTools.SDK`
2. Inherit from `BaseCleanerPlugin`, implement `ScanAsync` / `CleanAsync`
3. Author a `plugin.json` manifest (id + permissions)
4. Register the project in `CleanTools.sln` and `CleanTools.UI.csproj`

See [Docs/Plugins/](Docs/Plugins/) and [Docs/Development/Plugin-Specifications.md](Docs/Development/Plugin-Specifications.md).

---

## Contributing

This is a solo project so far — contributions of any form are welcome:

- 🐛 File an Issue to report a bug or propose a feature
- 🔧 Open a PR to fix something or add cleaning rules
- 📝 Help improve docs or translations
- 🧪 Add unit tests to raise coverage

Please read the coding standards under [Docs/Development/](Docs/Development/) before sending a PR.

---

## License

[MIT License](LICENSE).

Third-party dependencies:

- **Everything SDK** © voidtools — see [voidtools.com](https://www.voidtools.com/) for terms
- **MaterialDesignInXamlToolkit** © MIT
- **Serilog / CommunityToolkit.Mvvm** © respective open-source licenses

---

## Contact

- Issue Tracker: GitHub Issues
- Email: see `git log` for the author's contact info
