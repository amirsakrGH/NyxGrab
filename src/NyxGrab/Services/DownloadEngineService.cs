using System.Diagnostics;
using System.IO;
using System.Text;
using NyxGrab.Helpers;
using NyxGrab.Models;

namespace NyxGrab.Services;

public class DownloadException(string message) : Exception(message);

public class DownloadEngineService(SettingsService settings)
{
    static readonly string[] ProcessingMarkers = ["[Merger]", "[ExtractAudio]", "[EmbedThumbnail]", "[Metadata]", "[ThumbnailsConvertor]", "[MoveFiles]"];

    /// <summary>
    /// Runs yt-dlp for one request. Callbacks fire on the caller's sync context (the UI thread when called from it).
    /// Cancelling <paramref name="ct"/> kills the process tree and keeps .part files so --continue can resume.
    /// </summary>
    public async Task<string?> RunAsync(DownloadRequest request, Action<ProgressInfo> onProgress, Action onProcessing, CancellationToken ct)
    {
        var s = settings.Current;
        var dir = request.Mode == DownloadMode.Audio ? s.AudioDir : s.VideoDir;
        Directory.CreateDirectory(ArgsBuilder.TempDir(dir)).Attributes |= FileAttributes.Hidden;

        var psi = ToolPaths.YtDlpStartInfo();
        var pathFile = Path.Combine(Path.GetTempPath(), $"nyxgrab-{Guid.NewGuid():N}.path");
        foreach (var a in ArgsBuilder.Build(request, s, pathFile)) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new DownloadException("تعذّر تشغيل محرك التحميل.");
        using var _ = ct.Register(() => { try { p.Kill(true); } catch (InvalidOperationException) { } });

        var err = new StringBuilder();
        var errTask = Task.Run(async () =>
        {
            string? l;
            while ((l = await p.StandardError.ReadLineAsync()) != null) lock (err) err.AppendLine(l);
        });

        string? line;
        while ((line = await p.StandardOutput.ReadLineAsync()) != null)
        {
            if (ProgressParser.Parse(line) is { } info) onProgress(info);
            else if (ProcessingMarkers.Any(m => line.StartsWith(m, StringComparison.Ordinal))) onProcessing();
        }

        await p.WaitForExitAsync(CancellationToken.None);
        await errTask;

        string? file = null;
        if (File.Exists(pathFile))
        {
            file = File.ReadLines(pathFile, Encoding.UTF8).LastOrDefault(l => l.Length > 0)?.Trim();
            try { File.Delete(pathFile); } catch (IOException) { }
        }
        ct.ThrowIfCancellationRequested();

        if (p.ExitCode != 0)
        {
            string text;
            lock (err) text = err.ToString();
            AppLog.Write($"yt-dlp exit {p.ExitCode} for {request.Url}\n{text}");
            throw new DownloadException(ErrorTranslator.Translate(text));
        }
        return file;
    }
}
