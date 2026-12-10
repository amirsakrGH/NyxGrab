using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using NyxGrab.Models;

namespace NyxGrab.Services;

/// <summary>The app's SQLite database: download history, plus the unfinished queue so it survives a restart.</summary>
public class HistoryService
{
    readonly string _cs;

    public HistoryService(string? dbPath = null)
    {
        Directory.CreateDirectory(SettingsService.DataDir);
        _cs = new SqliteConnectionStringBuilder { DataSource = dbPath ?? Path.Combine(SettingsService.DataDir, "history.db") }.ToString();
        Exec("CREATE TABLE IF NOT EXISTS downloads (id INTEGER PRIMARY KEY AUTOINCREMENT, title TEXT NOT NULL, url TEXT NOT NULL, " +
             "mode TEXT NOT NULL, path TEXT NOT NULL, size INTEGER NOT NULL, finished TEXT NOT NULL)");
        Exec("CREATE TABLE IF NOT EXISTS queue (pos INTEGER PRIMARY KEY, request TEXT NOT NULL, paused INTEGER NOT NULL)");
    }

    public void Add(string title, string url, string mode, string path, long size) =>
        Exec("INSERT INTO downloads (title, url, mode, path, size, finished) VALUES ($t, $u, $m, $p, $s, $f)",
            ("$t", title), ("$u", url), ("$m", mode), ("$p", path), ("$s", size), ("$f", DateTime.Now.ToString("o")));

    public List<HistoryEntry> List(int limit = 500)
    {
        using var c = new SqliteConnection(_cs);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, title, url, mode, path, size, finished FROM downloads ORDER BY id DESC LIMIT $n";
        cmd.Parameters.AddWithValue("$n", limit);
        using var r = cmd.ExecuteReader();
        var list = new List<HistoryEntry>();
        while (r.Read())
            list.Add(new HistoryEntry(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4),
                r.GetInt64(5), DateTime.Parse(r.GetString(6))));
        return list;
    }

    public void Delete(long id) => Exec("DELETE FROM downloads WHERE id = $i", ("$i", id));
    public void Clear() => Exec("DELETE FROM downloads");

    /// <summary>Replaces the saved queue with <paramref name="items"/> (in display order) in one transaction.</summary>
    public void SaveQueue(IReadOnlyList<(DownloadRequest Request, bool Paused)> items)
    {
        using var c = new SqliteConnection(_cs);
        c.Open();
        using var tx = c.BeginTransaction();
        using (var del = c.CreateCommand()) { del.CommandText = "DELETE FROM queue"; del.ExecuteNonQuery(); }
        for (var i = 0; i < items.Count; i++)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO queue (pos, request, paused) VALUES ($i, $r, $p)";
            cmd.Parameters.AddWithValue("$i", i);
            cmd.Parameters.AddWithValue("$r", JsonSerializer.Serialize(items[i].Request));
            cmd.Parameters.AddWithValue("$p", items[i].Paused ? 1 : 0);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    /// <summary>The saved queue in display order. Rows that no longer parse (e.g. written by another version) are skipped.</summary>
    public List<(DownloadRequest Request, bool Paused)> LoadQueue()
    {
        using var c = new SqliteConnection(_cs);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT request, paused FROM queue ORDER BY pos";
        using var r = cmd.ExecuteReader();
        var list = new List<(DownloadRequest, bool)>();
        while (r.Read())
        {
            try
            {
                if (JsonSerializer.Deserialize<DownloadRequest>(r.GetString(0)) is { Url.Length: > 0 } req)
                    list.Add((req, r.GetInt64(1) != 0));
            }
            catch (JsonException ex) { NyxGrab.Helpers.AppLog.Write("skipped a saved queue row: " + ex.Message); }
        }
        return list;
    }

    void Exec(string sql, params (string Name, object Value)[] args)
    {
        using var c = new SqliteConnection(_cs);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        cmd.ExecuteNonQuery();
    }
}
