<div align="center">

# NyxGrab

**محمّل يوتيوب خفيف وسريع لنظام Windows** · *A fast, lightweight YouTube downloader for Windows*

[![CI](https://github.com/amirsakrGH/NyxGrab/actions/workflows/ci.yml/badge.svg)](https://github.com/amirsakrGH/NyxGrab/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)

</div>

## العربية

تطبيق سطح مكتب مكتوب بـ **C# / .NET 10 / WPF** (بدون Electron أو WebView) لتحميل الفيديو والصوت من يوتيوب، فيديو فردي أو قائمة تشغيل كاملة، فوق محرك [`yt-dlp`](https://github.com/yt-dlp/yt-dlp) و`ffmpeg`.

### المزايا
- واجهة عربية RTL افتراضياً مع إنجليزية، ووضع داكن/فاتح (Fluent).
- معاينة ذكية: صورة وعنوان وقناة ومدة، واختيار فيديوهات محددة من قوائم التشغيل.
- فيديو حتى 4K بصيغ MP4 / MKV / WebM، وصوت MP3 / M4A / Opus / WAV / FLAC مع غلاف ووسوم مدمجة.
- قائمة تحميلات بتقدم حي (سرعة، حجم، وقت متبقٍّ)، وإيقاف مؤقت / استئناف / إلغاء لكل ملف.
- استئناف تلقائي وإعادة محاولة عند انقطاع الاتصال، وتحميل متعدد الأجزاء.
- Cookies من المتصفح، IPv4، بروكسي، ترجمة، SponsorBlock، وسجل تحميلات (SQLite).
- تحديث `yt-dlp` بضغطة زر أو تلقائياً عند التشغيل.

### التنزيل
حمّل المثبّت أو النسخة المحمولة من صفحة [Releases](https://github.com/amirsakrGH/NyxGrab/releases). لا يحتاج تثبيت .NET ولا صلاحيات Admin.

### البناء من المصدر
المتطلبات: .NET 10 SDK على Windows.

```powershell
git clone https://github.com/amirsakrGH/NyxGrab.git
cd NyxGrab
powershell -ExecutionPolicy Bypass -File scripts\fetch-tools.ps1   # ينزّل yt-dlp و ffmpeg
dotnet run --project src\NyxGrab
```

لبناء المثبّت والنسخة المحمولة (يحتاج [Inno Setup 6](https://jrsoftware.org/isinfo.php) للمثبّت):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
```

---

## English

NyxGrab downloads videos and audio from YouTube (single videos or whole playlists) using [`yt-dlp`](https://github.com/yt-dlp/yt-dlp) and `ffmpeg`. It is a native **C# / .NET 10 / WPF** app: no Electron, no WebView, low memory use.

### Features
- Arabic (RTL) and English UI, dark/light Fluent theme.
- Preview card, playlist item selection, up to 4K video (MP4/MKV/WebM), audio (MP3/M4A/Opus/WAV/FLAC) with embedded cover art and tags.
- Download queue with live progress, per-item pause / resume / cancel, automatic resume and retry on network loss, multi-connection fragments.
- Browser cookies, forced IPv4, proxy, subtitles, SponsorBlock, SQLite history, one-click or automatic `yt-dlp` updates.

### Install
Grab the installer or the portable zip from [Releases](https://github.com/amirsakrGH/NyxGrab/releases). No .NET runtime or admin rights needed.

### Build
Requires the .NET 10 SDK on Windows. Run `scripts\fetch-tools.ps1` once (downloads `yt-dlp`, `ffmpeg`, the Cairo font), then `dotnet run --project src\NyxGrab`.
`dotnet test tests\NyxGrab.Tests --filter "Category!=Network"` runs the offline tests; the rest download from YouTube.

## Notes
- Only download content you have the right to download. You are responsible for complying with YouTube's Terms of Service and local law.
- Some YouTube links (for example auto-generated **Mix** playlists) look different to a signed-in browser than to `yt-dlp`; choose a Cookies source in Settings → Network to get closer to what you see.
- Third-party components and their licenses: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## License
[MIT](LICENSE) © 2026 Amir Sakr
