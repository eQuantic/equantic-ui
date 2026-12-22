using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// What a live region said, as UI Automation's notification takes it (#310): the words, how they queue,
/// and the activity they belong to. Raised with <c>UiaRaiseNotificationEvent</c> on the region's element,
/// the route Narrator and NVDA speak since Windows 10 1709, rather than <c>UIA_LiveRegionChangedEventId</c>,
/// on which Narrator reads the raising element's NAME: a region's element is named by its label and its
/// words are in the nodes beside it in a flat tree, so the event would say "Upload status" where the
/// notification says "Upload status: Upload complete".
/// </summary>
/// <param name="Text">The label and the words joined as the macOS bridge joins them, or the words alone when
/// the region has no name.</param>
/// <param name="Processing"><c>NotificationProcessing_ImportantMostRecent</c> for an assertive region, which
/// interrupts and keeps only the latest; <c>NotificationProcessing_MostRecent</c> for a polite one, which waits
/// for what is being read and keeps only the latest too: a region says what it holds NOW.</param>
internal readonly record struct UiaAnnouncement(string Text, int Processing)
{
    /// <summary><c>NotificationKind_Other</c>: a region's words are neither an item coming or going nor an
    /// action's end.</summary>
    public const int Kind = 4;

    /// <summary>The activity every region's words belong to, which a reader may let its user tune.</summary>
    public const string Activity = "eQuantic.UI.LiveRegion";

    public const int ImportantMostRecent = 1;
    public const int MostRecent = 3;

    /// <summary>The notification for <paramref name="announcement"/>, or null when it says nothing.</summary>
    public static UiaAnnouncement? Of(LiveAnnouncement announcement)
    {
        if (announcement.Text.Length == 0) return null;
        var text = announcement.Label.Length == 0 ? announcement.Text : $"{announcement.Label}: {announcement.Text}";
        return new UiaAnnouncement(text,
            announcement.Urgency == LiveRegionUrgency.Assertive ? ImportantMostRecent : MostRecent);
    }
}
