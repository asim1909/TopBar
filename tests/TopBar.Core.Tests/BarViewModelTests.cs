using Xunit;

namespace TopBar.Core.Tests;

public sealed class BarViewModelTests
{
    private readonly BarViewModel _bar = new();

    [Fact]
    public void ShortCrossingCannotTriggerALatePreview()
    {
        Assert.True(_bar.Enter());
        _bar.Leave();
        _bar.Dwell();
        Assert.Equal(BarState.Idle, _bar.State);
    }

    [Fact]
    public void PreviewFollowsThePointer()
    {
        _bar.Enter();
        _bar.Dwell();
        Assert.Equal(BarState.Compact, _bar.State);
        _bar.Leave();
        Assert.Equal(BarState.Idle, _bar.State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ClickTakesPrecedenceOverHoverAndLeaving(bool afterDwell)
    {
        _bar.Enter();
        if (afterDwell) _bar.Dwell();
        _bar.OpenCommand.Execute(null);
        _bar.Dwell();
        _bar.Leave();
        Assert.Equal(BarState.Expanded, _bar.State);
        _bar.CollapseCommand.Execute(null);
        Assert.Equal(BarState.Idle, _bar.State);
    }

    [Fact]
    public void CollapseSuppressesPreviewUntilReentry()
    {
        _bar.Enter();
        _bar.Open();
        _bar.Collapse();
        Assert.False(_bar.Enter());
        _bar.Dwell();
        Assert.Equal(BarState.Idle, _bar.State);
        _bar.Leave();
        Assert.True(_bar.Enter());
    }

    [Fact]
    public void HidingWinsOverDeactivationAndPendingDwell()
    {
        _bar.Enter();
        _bar.HideCommand.Execute(null);
        _bar.Collapse();
        _bar.Dwell();
        Assert.False(_bar.Enter());
        Assert.Equal(BarState.Hidden, _bar.State);
        _bar.Open();
        Assert.Equal(BarState.Expanded, _bar.State);
    }

    [Fact]
    public void DuplicateCommandsDoNotRestartMotion()
    {
        var count = 0;
        _bar.PropertyChanged += (_, e) => { if (e.PropertyName == "State") count++; };
        _bar.Open();
        _bar.Open();
        _bar.Collapse();
        _bar.Collapse();
        Assert.Equal(2, count);
    }
}
