using Xunit;

namespace TopBar.Core.Tests;

public class ActivityTests
{
    [Fact]
    public void PriorityPrecedesPreferenceAndDisabledWidgetsCannotLead()
    {
        Activity media = new(Widget.Media, "Track", "", 1);
        Activity timer = new(Widget.Focus, "Timer", "", 3);
        Activity shelf = new(Widget.Files, "File", "", 4);
        Assert.Same(timer, Activities.Lead([media, timer, shelf], [Widget.Media, Widget.Focus]));
        Assert.Same(media, Activities.Lead([media, timer with { Priority = 1 }], [Widget.Media, Widget.Focus]));
        Assert.Null(Activities.Lead([shelf], [Widget.Today]));
    }
}
