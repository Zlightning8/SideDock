using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace SideDock;

internal sealed record FolderItem(Entry Entry, bool IsFolder);
internal sealed record FolderListing(string Path, string Name, List<FolderItem> Items, string? Error = null);

internal static class FolderCatalog
{
    static readonly HashSet<string> LaunchTypes = new(StringComparer.OrdinalIgnoreCase) {
        ".exe", ".com", ".lnk", ".url", ".appref-ms", ".bat", ".cmd", ".msc", ".cpl"
    };

    internal static string? Resolve(string path)
    {
        if (Directory.Exists(path)) return path;
        var target = Shell.LinkTarget(path);
        return Directory.Exists(target) ? target : null;
    }

    internal static string NameOf(string path)
    {
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        return name.Length > 0 ? name : path;
    }

    // Never traverse children on hover. A child is read only after the user enters it.
    internal static FolderListing Read(string path, CancellationToken token)
    {
        var items = new List<FolderItem>();
        var name = NameOf(path);
        try {
            var options = new EnumerationOptions {
                RecurseSubdirectories = false, IgnoreInaccessible = false,
                AttributesToSkip = FileAttributes.Hidden | FileAttributes.System
            };
            foreach (var info in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options)) {
                token.ThrowIfCancellationRequested();
                bool folder = info is DirectoryInfo;
                if (!folder && !LaunchTypes.Contains(info.Extension)) continue;
                items.Add(new FolderItem(new Entry(info.FullName, folder ? info.Name : null), folder));
            }
            items.Sort((a,b) => a.IsFolder != b.IsFolder ? b.IsFolder.CompareTo(a.IsFolder) :
                StringComparer.CurrentCultureIgnoreCase.Compare(a.Entry.Name, b.Entry.Name));
            return new(path, name, items);
        } catch (UnauthorizedAccessException) {
            return new(path, name, [], Tr("AccessDenied"));
        } catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException) {
            return new(path, name, [], Tr("Unreadable"));
        }
    }
}
