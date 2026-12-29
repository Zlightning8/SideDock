using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SideDock;

internal sealed record Shelf(string? MonitorId, List<Entry> Items)
{
    public DockAppearance Appearance { get; init; } = DockAppearance.Default;
    public Shelf Insert(IEnumerable<Entry> additions, int index)
    {
        var items = Items.ToList();
        index = Math.Clamp(index, 0, items.Count);
        foreach (var item in additions)
            if (!items.Any(item.SameTarget)) items.Insert(index++, item);
        return this with { Items = items };
    }

    public Shelf Move(int source, int? destination)
    {
        var items = Items.ToList();
        var entry = items[source];
        items.RemoveAt(source);
        if (destination is int i) items.Insert(Math.Clamp(i, 0, items.Count), entry);
        return this with { Items = items };
    }
}

internal sealed class Library(string folder)
{
    internal static readonly string Home = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SideDock");
    internal readonly string FileName = Path.Combine(folder, "shortcuts.json");
    static readonly JsonSerializerOptions Options = new() {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true
    };

    internal Shelf Load()
    {
        if (!File.Exists(FileName)) {
            var empty = new Shelf(null, []);
            Save(empty);
            return empty;
        }
        var shelf = JsonSerializer.Deserialize<Shelf>(File.ReadAllText(FileName), Options);
        if (shelf?.Items == null || shelf.Items.Any(i => i == null || string.IsNullOrWhiteSpace(i.Path)))
            throw new InvalidDataException("快捷栏配置不完整。");
        return shelf with { Appearance = (shelf.Appearance ?? DockAppearance.Default).Normalize() };
    }

    internal void Save(Shelf shelf)
    {
        Directory.CreateDirectory(folder);
        var temp = FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            File.WriteAllText(temp, JsonSerializer.Serialize(shelf, Options));
            if (File.Exists(FileName)) File.Replace(temp, FileName, FileName + ".bak");
            else File.Move(temp, FileName);
        } finally {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}

internal static class Rocket
{
    const string Folder = @"D:\Program Files\A1\RocketDock1-3-5";
    internal static string Skin => Path.Combine(Folder, @"Skins\CrystalXP.net\bg.png");
    internal static string Poof => Path.Combine(Folder, @"Defaults\DefaultPoof\Poof.png");
    internal static string Ini => Path.Combine(Folder, "Settings.ini");

    internal static List<Entry> Read(string ini)
    {
        var data = File.ReadAllBytes(ini);
        string decoded;
        try { decoded = new UTF8Encoding(false, true).GetString(data); }
        catch (DecoderFallbackException) {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            decoded = Encoding.GetEncoding(936).GetString(data);
        }
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        bool active = false;
        foreach (var raw in decoded.Split('\n')) {
            var line = raw.Trim().TrimStart('\uFEFF');
            if (line.StartsWith('[')) active = line.Equals(@"[Software\RocketDock\Icons]", StringComparison.OrdinalIgnoreCase);
            int p = line.IndexOf('=');
            if (active && p > 0) fields[line[..p].Trim()] = line[(p + 1)..].Trim();
        }
        var result = new List<Entry>();
        int.TryParse(fields.GetValueOrDefault("count"), out int count);
        for (int i = 0; i < Math.Min(count, 10000); i++) {
            string? Get(string key) => fields.GetValueOrDefault($"{i}-{key}") is { Length: > 0 } v ? v : null;
            if (Get("IsSeparator") == "1" || Get("Command") is not string path) continue;
            path = Environment.ExpandEnvironmentVariables(path.Trim('"'));
            if (!Path.IsPathFullyQualified(path)) continue;
            string? icon = Get("FileName")?.Split('?')[0];
            if (string.IsNullOrEmpty(icon) || string.Equals(icon,path,StringComparison.OrdinalIgnoreCase)) icon = null;
            else if (!Path.IsPathFullyQualified(icon)) icon = Path.Combine(Path.GetDirectoryName(ini)!, icon);
            result.Add(new(path, Get("Title")?.Replace(" - 快捷方式", ""), Get("Arguments"), Get("WorkingDirectory"), icon));
        }
        return result;
    }
}
