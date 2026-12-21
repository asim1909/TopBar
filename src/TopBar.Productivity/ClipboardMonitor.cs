using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace TopBar.Productivity;

internal interface IClipboardMonitor : IDisposable
{
    bool Start();
    void Stop();
    void Reset();
    void Copy(ClipItem item);
}

/// <summary>Listens only after opt-in. One deferred read coalesces the writes in a clipboard change.</summary>
internal sealed class ClipboardMonitor : IClipboardMonitor
{
    private const int ClipboardUpdate = 0x031D;
    private const string Exclude = "ExcludeClipboardContentFromMonitorProcessing";
    private static readonly HashSet<string> PolicyFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        Exclude, "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard", "Clipboard Viewer Ignore"
    };
    private readonly HwndSource _source;
    private readonly DispatcherTimer _timer;
    private readonly Action<ClipItem> _receive;
    private readonly Action<string> _status;
    private uint _lastSequence;
    private bool _listening;
    private int _retries;

    public ClipboardMonitor(HwndSource source, Action<ClipItem> receive, Action<string> status)
    {
        _source = source;
        _receive = receive;
        _status = status;
        _timer = new DispatcherTimer(DispatcherPriority.Background, source.Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(75)
        };
        _timer.Tick += Read;
    }

    public bool Start()
    {
        if (_listening) return true;
        if (_source.IsDisposed || !AddClipboardFormatListener(_source.Handle)) return false;
        _source.AddHook(HandleMessage);
        _listening = true;
        Reset();
        return true;
    }

    public void Reset()
    {
        _timer.Stop();
        if (_listening) _lastSequence = GetClipboardSequenceNumber();
    }

    private nint HandleMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == ClipboardUpdate && _listening)
        {
            _retries = 2;
            _timer.Stop();
            _timer.Start();
        }
        return 0;
    }

    private void Read(object? sender, EventArgs args)
    {
        _timer.Stop();
        if (!_listening) return;
        var sequence = GetClipboardSequenceNumber();
        if (sequence == 0 || sequence == _lastSequence) return;

        try
        {
            var data = Clipboard.GetDataObject();
            if (data is null || IsExcluded(data.GetFormats(autoConvert: false)) ||
                sequence != GetClipboardSequenceNumber()) return;

            // Read standard formats only. Never deserialize a custom clipboard object.
            ClipItem? item = null;
            if (data.GetDataPresent(DataFormats.UnicodeText))
            {
                var text = Clipboard.GetText(TextDataFormat.UnicodeText);
                if (text.Length is > 0 and <= 131072)
                    item = new ClipItem(text, null);
                else if (text.Length > 0)
                    _status("Text too large");
            }
            else if (data.GetDataPresent(DataFormats.Bitmap) || data.GetDataPresent(DataFormats.Dib))
            {
                if (Clipboard.GetImage() is { } image)
                {
                    if ((long)image.PixelWidth * image.PixelHeight > 4_194_304 || image.Format.BitsPerPixel > 32)
                    {
                        _status("Image too large");
                        return;
                    }
                    // Own the pixels independently of the source application and clipboard.
                    var stride = (image.PixelWidth * image.Format.BitsPerPixel + 7) / 8;
                    var bytes = new byte[checked(stride * image.PixelHeight)];
                    image.CopyPixels(bytes, stride, 0);
                    var copy = System.Windows.Media.Imaging.BitmapSource.Create(image.PixelWidth, image.PixelHeight,
                        96, 96, image.Format, image.Palette, bytes, stride);
                    copy.Freeze();
                    item = new ClipItem(null, copy);
                }
            }
            // Clipboard access may pump messages. Discard stale results, including after Clear or Off.
            if (!_listening || sequence == _lastSequence || sequence != GetClipboardSequenceNumber()) return;
            _lastSequence = sequence;
            if (item is not null) _receive(item);
        }
        catch (ExternalException)
        {
            if (_listening && _retries-- > 0) _timer.Start();
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentException
            or FormatException or IOException or OverflowException)
        {
            _status("Unsupported item");
        }
    }

    internal static bool IsExcluded(IEnumerable<string> formats)
    {
        // A restrictive policy is safe even when an owner supplies malformed or nonstandard flags.
        // Skip all explicitly policy-tagged entries, including affirmative opt-ins intended for Windows.
        var hasFormat = false;
        foreach (var format in formats)
        {
            if (PolicyFormats.Contains(format)) return true;
            hasFormat = true;
        }
        return !hasFormat;
    }

    public void Copy(ClipItem item)
    {
        var data = new DataObject();
        if (item.Text is { } text) data.SetText(text, TextDataFormat.UnicodeText);
        else if (item.Image is { } image) data.SetImage(image);
        else return;

        using var marker = new MemoryStream(new byte[4]);
        data.SetData(Exclude, marker, autoConvert: false);
        Clipboard.SetDataObject(data, copy: true);
    }

    public void Stop()
    {
        _timer.Stop();
        if (!_listening) return;
        _listening = false;
        if (_source.IsDisposed) return;
        _source.RemoveHook(HandleMessage);
        RemoveClipboardFormatListener(_source.Handle);
    }

    public void Dispose()
    {
        Stop();
        _timer.Tick -= Read;
    }

    [DllImport("user32.dll")]
    private static extern bool AddClipboardFormatListener(nint hwnd);

    [DllImport("user32.dll")]
    private static extern bool RemoveClipboardFormatListener(nint hwnd);

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();
}
