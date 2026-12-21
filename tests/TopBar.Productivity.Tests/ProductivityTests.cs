using Xunit;

namespace TopBar.Productivity.Tests;

public sealed class ProductivityTests
{
    private sealed class TestMonitor : IClipboardMonitor
    {
        public bool Listening { get; private set; }
        public ClipItem? LastCopy { get; private set; }
        public int Resets { get; private set; }
        public bool Start() => Listening = true;
        public void Stop() => Listening = false;
        public void Reset() => Resets++;
        public void Copy(ClipItem item) => LastCopy = item;
        public void Dispose() => Stop();
    }

    [Fact]
    public void HistoryRequiresOptInAndDropsPendingItemsAfterDisable()
    {
        using var hub = new ProductivityHub();
        var monitor = new TestMonitor();
        hub.AttachMonitor(monitor);
        hub.Capture(new("Before", null));
        Assert.Empty(hub.Clips);
        Assert.False(monitor.Listening);
        hub.EnableHistoryCommand.Execute(null);
        Assert.True(monitor.Listening);
        var item = new ClipItem("Visible", null);
        hub.Capture(item);
        hub.TogglePinCommand.Execute(item);
        hub.DisableHistoryCommand.Execute(null);
        Assert.False(monitor.Listening);
        hub.Capture(new("After", null));
        hub.CopyClipCommand.Execute(item);
        Assert.Empty(hub.Clips);
        Assert.Null(monitor.LastCopy);
    }

    [Fact]
    public void PinnedItemSurvivesTrimButClearIncludesIt()
    {
        using var hub = new ProductivityHub { HistoryLimit = 2 };
        var monitor = new TestMonitor();
        hub.AttachMonitor(monitor);
        hub.HistoryEnabled = true;
        var pinned = new ClipItem("First", null);
        hub.Capture(pinned);
        hub.TogglePinCommand.Execute(pinned);
        hub.Capture(new("Second", null));
        hub.Capture(new("Third", null));
        Assert.Equal(["Third", "First"], hub.Clips.Select(c => c.Text));
        hub.Capture(new("First", null));
        Assert.Same(pinned, hub.Clips[0]);
        hub.HistoryLimit = 1;
        hub.Capture(new("Discard", null));
        Assert.Same(pinned, Assert.Single(hub.Clips));
        hub.CopyClipCommand.Execute(pinned);
        Assert.Same(pinned, monitor.LastCopy);
        hub.ClearHistory();
        Assert.Empty(hub.Clips);
        Assert.True(monitor.Listening);
        Assert.Equal(1, monitor.Resets);
    }

    [Theory]
    [InlineData("ExcludeClipboardContentFromMonitorProcessing", true)]
    [InlineData("CanIncludeInClipboardHistory", true)]
    [InlineData("canincludeinclipboardhistory", true)]
    [InlineData("CanUploadToCloudClipboard", true)]
    [InlineData("Clipboard Viewer Ignore", true)]
    [InlineData("HTML Format", false)]
    public void PrivacyFlagsTakePrecedenceOverText(string format, bool excluded)
    {
        Assert.Equal(excluded, ClipboardMonitor.IsExcluded(["UnicodeText", format]));
    }

    [Fact]
    public void MissingClipboardFormatInformationFailsClosed()
    {
        Assert.True(ClipboardMonitor.IsExcluded([]));
    }

    [Fact]
    public void ShelfReferencesAreUniqueAndLeaveTheFileIntact()
    {
        var file = typeof(ProductivityTests).Assembly.Location;
        using var hub = new ProductivityHub();
        hub.AddFiles([file, file, Path.GetDirectoryName(file)!, file + ".does-not-exist"]);
        Assert.Equal(1, hub.FileCount);
        var item = Assert.Single(hub.Files);
        Assert.Equal(file, item.Path);
        hub.RemoveFileCommand.Execute(item);
        Assert.Empty(hub.Files);
        hub.AddFiles([file]);
        hub.ClearFiles();
        Assert.Empty(hub.Files);
        Assert.True(File.Exists(file));
    }
}
