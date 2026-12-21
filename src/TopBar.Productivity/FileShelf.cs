using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using CommunityToolkit.Mvvm.Input;

namespace TopBar.Productivity;

public sealed record ShelfItem(string Path)
{
    public string Name => System.IO.Path.GetFileName(Path);
    public string? Folder => System.IO.Path.GetDirectoryName(Path);
}

public sealed partial class ProductivityHub
{
    private const int ShelfCapacity = 100;
    private const string ShelfHint = "Drag a file out to copy it";
    private readonly ObservableCollection<ShelfItem> _files = [];
    public ReadOnlyObservableCollection<ShelfItem> Files { get; }
    public int FileCount => _files.Count;

    public string FileStatus { get; private set => SetProperty(ref field, value); } = ShelfHint;

    public void AddFiles(string[] paths)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var skipped = false;
        foreach (var path in paths)
        {
            // Reject device paths, UNC shares and relative paths before probing the filesystem.
            if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\") || path.StartsWith("//") ||
                !File.Exists(path))
            {
                skipped = true;
                continue;
            }
            if (_files.Any(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
            if (_files.Count >= ShelfCapacity)
            {
                FileStatus = $"Shelf full · {ShelfCapacity} files";
                return;
            }
            _files.Add(new ShelfItem(path));
        }
        FileStatus = skipped ? "Some items were skipped" : ShelfHint;
    }

    [RelayCommand]
    public void ClearFiles()
    {
        _files.Clear();
        FileStatus = ShelfHint;
    }

    [RelayCommand]
    private void RemoveFile(ShelfItem item)
    {
        _files.Remove(item);
        FileStatus = ShelfHint;
    }

    [RelayCommand]
    private void RevealFile(ShelfItem item)
    {
        if (!CheckFile(item)) return;
        try
        {
            var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            using var process = Process.Start(new ProcessStartInfo(explorer, $"/select,\"{item.Path}\"")
            {
                UseShellExecute = false
            });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            FileStatus = "Couldn’t open the folder";
        }
    }

    internal void DragFile(DependencyObject source, ShelfItem item)
    {
        if (!CheckFile(item)) return;
        var data = new DataObject();
        data.SetFileDropList(new System.Collections.Specialized.StringCollection { item.Path });
        try
        {
            DragDrop.DoDragDrop(source, data, DragDropEffects.Copy);
        }
        catch (ExternalException)
        {
            FileStatus = "Drag failed · try again";
        }
    }

    private bool CheckFile(ShelfItem item)
    {
        var exists = File.Exists(item.Path);
        FileStatus = exists ? ShelfHint : "File is no longer available";
        return exists;
    }
}
