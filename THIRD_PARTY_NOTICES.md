# Third-party notices

NyxGrab's own source code is MIT licensed (see `LICENSE`). It uses and redistributes the following components,
each under its own license.

| Component | Use | License |
|---|---|---|
| [yt-dlp](https://github.com/yt-dlp/yt-dlp) | Download engine (bundled `yt-dlp.exe`) | The Unlicense |
| [FFmpeg](https://ffmpeg.org) (gyan.dev "essentials" build) | Merging / audio conversion (bundled `ffmpeg.exe`, `ffprobe.exe`) | GPL v3 (this build); source of the bundled 9.1: [FFmpeg tag n9.1](https://github.com/FFmpeg/FFmpeg/tree/n9.1) ([tarball](https://ffmpeg.org/releases/ffmpeg-9.1.tar.xz)), build: [GyanD/codexffmpeg 9.1](https://github.com/GyanD/codexffmpeg/releases/tag/9.1) ([libraries](https://www.gyan.dev/ffmpeg/builds/#libraries)) |
| [Cairo font](https://fonts.google.com/specimen/Cairo) | UI font (`Resources/Fonts/Cairo.ttf`) | SIL Open Font License 1.1 |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MVVM helpers | MIT |
| [Microsoft.Extensions.DependencyInjection](https://github.com/dotnet/runtime) | Dependency injection | MIT |
| [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) | Download history | MIT |
| [SQLitePCLRaw](https://github.com/ericsink/SQLitePCL.raw) | SQLite native bindings | Apache-2.0 |
| [H.NotifyIcon.Wpf](https://github.com/HavenDV/H.NotifyIcon) | System tray icon | MIT |

**FFmpeg and the GPL.** The release binaries ship an unmodified GPL v3 FFmpeg build as a separate executable that NyxGrab
launches as a child process. If you build NyxGrab yourself (`scripts/fetch-tools.ps1`) you can substitute any FFmpeg build (change the pinned version and SHA256 at the top of the script).
