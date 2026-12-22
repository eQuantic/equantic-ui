namespace eQuantic.UI.Primitives;

/// <summary>
/// What a reader hears while an item of a <see cref="DropZone"/> is carried by the keyboard (#2117): how to do it, and
/// each step, as data on the node, so every realizer says the same words and an app can give its own.
/// <c>UI.DropZone</c> fills it with the SDK's words in the reader's culture when the app gives none.
/// <para>
/// Each step's text has numbered holes, filled by <see cref="SortWords.Fill"/> on every target: <c>{0}</c> is the
/// item's name and <c>{1}</c> the place, in the app's words (<see cref="DropZone.Describes"/>) or by the zone's label. A
/// text may leave any hole out.
/// </para>
/// </summary>
/// <param name="Instructions">How to carry the focused item, read after its name: it has no holes.</param>
/// <param name="PickedUp">The item was picked up: name, place.</param>
/// <param name="Moved">The item stands at a new place: name, place.</param>
/// <param name="Refused">The zone refused the place the item was carried to: name, place.</param>
/// <param name="Dropped">The item was dropped at a place: name, place.</param>
/// <param name="PutBack">The carry was given up and the item is back where it was: name.</param>
public sealed record ZoneAnnouncements(
    string Instructions,
    string PickedUp,
    string Moved,
    string Refused,
    string Dropped,
    string PutBack);
