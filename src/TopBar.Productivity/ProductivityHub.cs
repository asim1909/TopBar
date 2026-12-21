using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TopBar.Productivity;

public sealed class ClipItem : ObservableObject
{
    internal ClipItem(string? text, BitmapSource? image)
    {
        Text = text;
        Image = image;
        Preview = text is null ? $"{image!.PixelWidth} × {image.PixelHeight} image"
            : text[..Math.Min(160, text.Length)].ReplaceLineEndings(" ").Replace('\t', ' ');
    }

    internal string? Text { get; }
    public BitmapSource? Image { get; }
    public string Preview { get; }
    public bool Pinned { get; internal set => SetProperty(ref field, value); }
    internal long Size => Image is null ? (Text?.Length ?? 0) * 2L : Image.PixelWidth * Image.PixelHeight * 4L;
}

public sealed partial class ProductivityHub : ObservableObject, IDisposable
{
    private const long MaxBytes = 24 * 1024 * 1024;
    private readonly ObservableCollection<ClipItem> _clips = [];
    private IClipboardMonitor? _monitor;
    private bool _disposed;

    public ProductivityHub()
    {
        Files = new(_files);
        Clips = new(_clips);
        _files.CollectionChanged += (_, _) => OnPropertyChanged(nameof(FileCount));
    }

    public ReadOnlyObservableCollection<ClipItem> Clips { get; }
    public string ClipStatus { get; private set => SetProperty(ref field, value); } = string.Empty;

    public bool HistoryEnabled
    {
        get;
        set
        {
            if (field == value || _disposed) return;
            if (value && _monitor?.Start() != true)
            {
                ClipStatus = "Clipboard access unavailable";
                return;
            }
            if (!value)
            {
                _monitor?.Stop();
                ClearHistory();
            }
            ClipStatus = string.Empty;
            SetProperty(ref field, value);
        }
    }

    public int HistoryLimit
    {
        get;
        set
        {
            var minimum = Math.Max(1, _clips.Count(c => c.Pinned));
            var limit = Math.Clamp(value, minimum, 50);
            if (SetProperty(ref field, limit)) Trim();
            if (value < minimum && minimum > 1) ClipStatus = "Unpin items first";
        }
    } = 10;

    public void Attach(Window window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_monitor is not null) throw new InvalidOperationException("The window is already attached.");
        if (PresentationSource.FromVisual(window) is not HwndSource source)
            throw new InvalidOperationException("Attach after the window source is initialized.");
        AttachMonitor(new ClipboardMonitor(source, Capture, message => ClipStatus = message));
    }

    internal void AttachMonitor(IClipboardMonitor monitor) => _monitor = monitor;

    internal void Capture(ClipItem item)
    {
        if (!HistoryEnabled || _disposed) return;
        if (item.Text is string text && _clips.FirstOrDefault(c => c.Text == text) is { } duplicate)
        {
            _clips.Move(_clips.IndexOf(duplicate), 0);
            ClipStatus = string.Empty;
            return;
        }

        if (_clips.Count(c => c.Pinned) >= HistoryLimit ||
            _clips.Where(c => c.Pinned).Sum(c => c.Size) + item.Size > MaxBytes)
        {
            ClipStatus = "Unpin to save more";
            return;
        }
        _clips.Insert(0, item);
        Trim();
        ClipStatus = string.Empty;
    }

    private void Trim()
    {
        while (_clips.Count > HistoryLimit || _clips.Sum(c => c.Size) > MaxBytes)
        {
            var oldest = _clips.LastOrDefault(c => !c.Pinned);
            if (oldest is null) break;
            _clips.Remove(oldest);
        }
    }

    [RelayCommand]
    public void ClearHistory()
    {
        _monitor?.Reset();
        _clips.Clear();
        ClipStatus = string.Empty;
    }

    [RelayCommand]
    private void EnableHistory() => HistoryEnabled = true;

    [RelayCommand]
    private void DisableHistory() => HistoryEnabled = false;

    [RelayCommand]
    private void IncreaseLimit() => HistoryLimit++;

    [RelayCommand]
    private void DecreaseLimit() => HistoryLimit--;

    [RelayCommand]
    private void TogglePin(ClipItem item)
    {
        item.Pinned = !item.Pinned;
        ClipStatus = item.Pinned ? "Pinned" : "Unpinned";
    }

    [RelayCommand]
    private void CopyClip(ClipItem item)
    {
        if (!HistoryEnabled || !_clips.Contains(item)) return;
        try
        {
            _monitor!.Copy(item);
            ClipStatus = "Copied";
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException or ArgumentException
            or IOException or NotSupportedException)
        {
            ClipStatus = "Copy failed";
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        HistoryEnabled = false;
        _disposed = true;
        _monitor?.Dispose();
        ClearFiles();
    }
}
