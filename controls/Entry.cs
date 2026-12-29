using System;
using System.Text.Json.Serialization;

namespace SideDock.Controls;

public sealed record Entry(string Path, string? Title = null, string? Arguments = null,
                             string? WorkingDirectory = null, string? IconPath = null)
{
    [JsonIgnore]
    public string Name => !string.IsNullOrWhiteSpace(Title) ? Title :
        System.IO.Path.GetFileNameWithoutExtension(System.IO.Path.TrimEndingDirectorySeparator(Path))
            is { Length: > 0 } name ? name : Path;

    public bool SameTarget(Entry other) =>
        string.Equals(Path, other.Path, StringComparison.OrdinalIgnoreCase) &&
        (Arguments ?? "") == (other.Arguments ?? "");
}
