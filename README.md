<div align="center">

# NyxGrab

**برنامج لتحميل فيديو وصوت يوتيوب على ويندوز** · *A light YouTube downloader for Windows*

**[⬇ تحميل · Download](https://amirsakrgh.github.io/NyxGrab/)**

[![CI](https://github.com/amirsakrGH/NyxGrab/actions/workflows/ci.yml/badge.svg)](https://github.com/amirsakrGH/NyxGrab/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)

</div>

<p align="center">
  <img src="docs/screenshots/preview.png" width="49%" alt="معاينة قائمة تشغيل قبل التحميل">
  <img src="docs/screenshots/downloads.png" width="49%" alt="قائمة التحميلات">
</p>
<p align="center">
  <img src="docs/screenshots/settings.png" width="45%" alt="الإعدادات">
</p>

## بالعربي

NyxGrab برنامج صغير لويندوز، تحمّل به فيديو أو صوت من يوتيوب. تلصق الرابط، فيظهر لك العنوان والصورة، وتختار الجودة وتضغط تحميل. يشتغل فوق [`yt-dlp`](https://github.com/yt-dlp/yt-dlp) و`ffmpeg`، ومكتوب بـ C# و WPF بدون Electron، فهو خفيف.

### ماذا يفعل
- يحمّل فيديو بجودة حتى 4K (MP4 أو MKV أو WebM)، أو صوت (MP3 أو M4A أو Opus أو WAV أو FLAC).
- يقبل فيديو واحد أو قائمة تشغيل، وتقدر تختار الفيديوهات اللي تريدها منها.
- يدمج صورة الغلاف واسم الفنان داخل ملف الأغنية، وغلاف الفيديو داخل MP4 و MKV.
- لكل تحميل أزرار إيقاف مؤقت واستكمال وإلغاء. وإذا انقطع النت يكمل لوحده.
- إذا أغلقت البرنامج والتحميلات لم تنتهِ، ترجع عند فتحه متوقفة مؤقتاً، وتكمل من حيث توقفت عندما تضغط استئناف.
- يحفظ سجل بما حمّلته، ويفتح الملف أو المجلد بضغطة.
- يدعم Cookies من المتصفح، والبروكسي، والترجمة، وSponsorBlock.
- الواجهة عربية أو إنجليزية، وفيها وضع داكن وفاتح.
- يحدّث `yt-dlp` من الإعدادات، أو لوحده عند التشغيل.

### التنزيل
حمّل آخر إصدار من [صفحة البرنامج](https://amirsakrgh.github.io/NyxGrab/)، أو المثبّت والنسخة المحمولة من صفحة [Releases](https://github.com/amirsakrGH/NyxGrab/releases). لا يحتاج تثبيت .NET ولا صلاحيات مدير.

### البناء من المصدر
تحتاج .NET 10 SDK على ويندوز.

```powershell
git clone https://github.com/amirsakrGH/NyxGrab.git
cd NyxGrab
powershell -ExecutionPolicy Bypass -File scripts\fetch-tools.ps1
dotnet run --project src\NyxGrab
```

السكربت الأول ينزّل `yt-dlp` و`ffmpeg` بإصدارات محددة ويتحقق من بصمة SHA256 لكل ملف. لبناء المثبّت والنسخة المحمولة شغّل `scripts\publish.ps1` (المثبّت يحتاج [Inno Setup 6](https://jrsoftware.org/isinfo.php)).

---

## English

NyxGrab is a small Windows app for downloading video and audio from YouTube. Paste a link, check the preview, pick a quality and download. It runs on top of [`yt-dlp`](https://github.com/yt-dlp/yt-dlp) and `ffmpeg`, and it is written in C# with WPF (no Electron), so it stays light.

### What it does
- Video up to 4K (MP4, MKV, WebM) and audio (MP3, M4A, Opus, WAV, FLAC).
- Single videos or playlists, with the option to pick which videos to download.
- Embeds cover art and tags into audio files, and cover art into MP4 and MKV.
- Pause, resume and cancel for each download. It resumes by itself after a network drop.
- Unfinished downloads come back paused when you reopen the app, and continue where they stopped when you resume them.
- Download history, browser cookies, proxy, subtitles, SponsorBlock.
- Arabic or English UI, dark and light themes.
- Updates `yt-dlp` from the settings page, or automatically at startup.

### Install
Download the latest version from the [website](https://amirsakrgh.github.io/NyxGrab/), or get the installer or the portable zip from [Releases](https://github.com/amirsakrGH/NyxGrab/releases). No .NET runtime or admin rights needed.

### Build
You need the .NET 10 SDK on Windows. Run `scripts\fetch-tools.ps1` once (it downloads pinned `yt-dlp` and `ffmpeg` builds and checks their SHA256), then `dotnet run --project src\NyxGrab`.
`dotnet test NyxGrab.slnx --filter "Category!=Network"` runs the offline tests. The others download from YouTube.

## Notes
- Only download content you are allowed to download. You are responsible for following YouTube's terms and your local law.
- YouTube **Mix** playlists are different for each viewer, so the list you see in the app can differ from the one in your browser. Pick a Cookies source in Settings → Network to get closer to it.
- Third-party components and their licenses: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Code signing policy
Windows releases are signed with free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).
Only `NyxGrab.exe` and the installer are signed: they are built from this repository by the [Release workflow](.github/workflows/release.yml). The bundled third-party tools (yt-dlp, FFmpeg) keep their upstream form.

- Committers and reviewers: [Amir Sakr](https://github.com/amirsakrGH)
- Approvers: [Amir Sakr](https://github.com/amirsakrGH)

**Privacy:** NyxGrab sends no telemetry and has no analytics. It connects only to:
- the sites of the links you paste (through yt-dlp), to download what you ask for;
- GitHub, to check for a new NyxGrab version and to update yt-dlp. Both are on by default and can be turned off in Settings.

## License
[MIT](LICENSE) © 2026 Amir Sakr
