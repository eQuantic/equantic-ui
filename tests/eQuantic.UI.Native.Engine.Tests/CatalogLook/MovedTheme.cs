using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE PROBE THEME WITH SLOT RECORDS MOVED (#2567): each slot it is given answers the record it holds in place of the
/// one the probe theme states, so the two themes differ in slot values alone, and the foundation (the colours, the type
/// scale, the shape scale, the elevations) is the same under both. A slot of the theme is replaced by property, and a
/// record the theme carries in its values is laid over them.
/// </summary>
internal sealed class MovedTheme(IEnumerable<(ThemeSlot Slot, object Record)> moved, params object[] values) : ProbeTheme(values)
{
    private readonly IReadOnlyList<(ThemeSlot Slot, object Record)> _moved = [.. moved];

    public override ThemeValues Values =>
        base.Values.With([.. _moved.Where(entry => entry.Slot.InValues).Select(entry => entry.Record)]);

    protected override T? Answer<T>(T? stated, string name) where T : class =>
        _moved.FirstOrDefault(entry => !entry.Slot.InValues && entry.Slot.Name == name).Record is T record ? record : stated;
}
