using System.IO;
using Microsoft.Data.Sqlite;
using NyxGrab.Models;

namespace NyxGrab.Services;

public class HistoryService
{
    readonly string _cs;

    public HistoryService(string? dbPath = null)
    {
        Directory.CreateDirectory(SettingsService.DataDir);
        _cs = new SqliteConnectionStringBuilder { DataSource = dbPath ?? Path.Combine(SettingsService.DataDir, "history.db") }.ToString();
        Exec("CREATE TABLE IF NOT EXISTS downloads (id INTEGER PRIMARY KEY AUTOINCREMENT, title TEXT NOT NULL, url TEXT NOT NULL, " +
             "mode TEXT NOT NULL, path TEXT NOT NULL, size INTEGER NOT NULL, finished TEXT NOT NULL)");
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
