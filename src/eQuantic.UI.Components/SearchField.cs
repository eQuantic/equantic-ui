using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's SearchField (spec B10): a <see cref="Field"/> of one size drawn from the fields' search look
/// (<see cref="InputTheme.Search"/>), with a leading search glyph, and a clear button while the query is non-empty (clears
/// through <see cref="OnChanged"/>, the controlled model). Enter fires <see cref="OnSubmit"/> immediately. v1 fences: the
/// focused Cancel slide-in rides the state-transition motion system; the 300ms onChanged debounce is the app's until a
/// shared timer primitive exists. Don't add labels/helpers; don't use it as a generic TextInput.
/// </summary>
public sealed class SearchField : StatelessComponent
{
    // The default cannot live IN the signature: a default parameter is a compile-time constant,
    // and the placeholder is SDK vocabulary the localization seam owns (I18N-PLAN D14).
    public SearchField(string query, Action<string>? onChanged = null,
        string? placeholder = null, Action? onSubmit = null, InputTheme? style = null, FocusNode? focusNode = null,
        bool autofocus = false)
    {
        Query = query;
        OnChanged = onChanged;
        Placeholder = placeholder ?? SdkStrings.SearchPlaceholder;
        OnSubmit = onSubmit;
        Style = style;
        FocusNode = focusNode;
        Autofocus = autofocus;
    }

    public string Query { get; init; }
    public Action<string>? OnChanged { get; init; }
    public string Placeholder { get; init; }
    public Action? OnSubmit { get; init; }

    /// <summary>This field's own look, laid over the theme's <see cref="IAppTheme.Input"/> slot with
    /// <see cref="InputTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public InputTheme? Style { get; init; }

    /// <summary>The node that holds the field's focus, or null for one kept at the field's place:
    /// <see cref="TextInput.FocusNode"/>.</summary>
    public FocusNode? FocusNode { get; }

    /// <summary>Whether the field takes the keyboard when it first appears: <see cref="TextInput.Autofocus"/>.</summary>
    public bool Autofocus { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The fields' slot with the search field's look over it, and this instance's over both (§3.10).
        var themed = InputTheme.Merge(InputTheme.Default, theme.Input)!;
        var style = InputTheme.Merge(InputTheme.Merge(themed.Search, Style), Style?.Search);
        var slot = InputTheme.Merge(themed, style)!;

        var entry = new TextEntry(Query, OnChanged,
            // The pill has no visible label, so the placeholder text is PROMOTED to the real accessible name — a
            // placeholder alone vanishes under text and names nothing.
            label: Placeholder.Length > 0 ? Placeholder : null,
            placeholder: Placeholder,
            onSubmit: OnSubmit,
            drawsPlaceholder: false);
        return new Field(new Focus(entry, FocusNode, Autofocus), leading: new Icon(Icons.Search),
            trailing: Query.Length > 0 ? ClearButton(context, slot) : null,
            placeholder: Placeholder.Length > 0 ? new Text(Placeholder) : null,
            size: SizeVariant.Medium, style: Style)
        {
            SlotKind = static fields => fields.Search,
            TrailingDressed = true,
        };
    }

    /// <summary>
    /// B10: "glyph 20 in Full circle, hit 48". The circle takes the pill's whole height and, horizontally, the §08 minimum.
    /// The vertical falls 8dp short of 48 because the pill is 40 tall and nothing can escape it: Touch.MinTarget's own doc
    /// says "the framework expands hit-slop symmetrically" and no realizer does, a gap this component cannot close alone.
    /// </summary>
    private Pressable ClearButton(ComponentContext context, InputTheme slot)
    {
        var look = slot.Rest?.Trailing ?? new PartStyle();
        if (ControlMetrics.Laid(context, SizeVariant.Medium, slot.Controls, null)?.IconSize is { } glyph)
            look = look with { IconSize = glyph };
        // The pill's height: its container's own, or the ladder's.
        SizeValue pill = ControlMetrics.Height(context, SizeVariant.Medium, slot.Controls);
        var box = look.ApplyTo(new BoxStyle { Width = Touch.MinTarget, Height = slot.Rest?.Container?.Height ?? pill }, context.Theme);
        return new Pressable(new Box(box, new Icon(Icons.Close).Centered()), () => OnChanged?.Invoke(""),
            label: SdkStrings.ClearSearch);
    }
}
