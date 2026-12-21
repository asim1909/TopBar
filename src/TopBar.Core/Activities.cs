namespace TopBar.Core;

public enum Widget { Today, Focus, Sound, Media, Files, Clipboard, System, Quick }

public sealed record Activity(Widget Page, string Heading, string Detail, int Priority, double? Progress = null);

public static class Activities
{
    // Expanded selections stay under the user's control. Only the glance surface is ranked.
    public static Activity? Lead(IEnumerable<Activity> activities, IReadOnlyList<Widget> order)
    {
        var ranks = order.Select((page, index) => (page, index))
            .ToDictionary(item => item.page, item => item.index);
        return activities.Where(a => ranks.ContainsKey(a.Page))
            .OrderByDescending(a => a.Priority).ThenBy(a => ranks[a.Page]).FirstOrDefault();
    }
}
