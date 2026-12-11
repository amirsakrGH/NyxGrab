using System.IO;

namespace NyxGrab.Models;

public enum ThemeChoice { System, Light, Dark }
public enum CookieSource { None, Chrome, Edge, Firefox, File }
public enum AfterAction { None, OpenFolder, Shutdown }
public enum DuplicateMode { Skip, Overwrite }
public enum SubtitleMode { None, Embed, SrtFile }

public class AppSettings
{
    static string Downloads(string sub) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "NyxGrab", sub);

    // General
    public ThemeChoice Theme { get; set; } = ThemeChoice.System;
    public string Language { get; set; } = "en"; // "ar" | "en"
    public string VideoDir { get; set; } = Downloads("Video");
    public string AudioDir { get; set; } = Downloads("Audio");
    public bool WatchClipboard { get; set; } = true;
    public bool MinimizeToTray { get; set; } = true;
    public bool NotifyOnComplete { get; set; } = true;
    public AfterAction AfterAll { get; set; } = AfterAction.None;

    // Downloads & performance
    public int ConcurrentDownloads { get; set; } = 3;   // 1-5
    public int ConcurrentFragments { get; set; } = 8;   // 1-16
    public int SpeedLimitKBps { get; set; } = 0;        // 0 = unlimited
    public int Retries { get; set; } = 0;               // 0 = infinite
    public string FileTemplate { get; set; } = "%(title)s.%(ext)s";
    public DuplicateMode Duplicates { get; set; } = DuplicateMode.Skip;
    public bool UseAria2c { get; set; }                 // only if aria2c is found on PATH

    // Media
    public int DefaultVideoHeight { get; set; } = 0;    // 0 = best
    public string DefaultVideoFormat { get; set; } = "mp4";
    public string DefaultAudioFormat { get; set; } = "mp3";
    public int DefaultAudioBitrate { get; set; } = 320;
    public bool EmbedMetadata { get; set; } = true;     // tags + cover art (audio)
    public SubtitleMode Subtitles { get; set; } = SubtitleMode.None;
    public bool SubtitleArabic { get; set; } = true;
    public bool SubtitleEnglish { get; set; } = true;
    public bool SponsorBlock { get; set; }

    // Network
    public bool ForceIPv4 { get; set; }
    public string? Proxy { get; set; }
    public CookieSource Cookies { get; set; } = CookieSource.None;
    public string? CookiesFile { get; set; }

    // Engine
    public bool AutoUpdateEngine { get; set; } = true;
    public bool CheckAppUpdates { get; set; } = true;
    public bool ShowMixNote { get; set; } = true;

    // Main window placement (device-independent units); null until the window is first closed
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }
    public bool WindowMaximized { get; set; }

    // Remembered so a restart does not fetch the link still sitting in the clipboard again
    public string? LastClipboardUrl { get; set; }
}
