using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's SearchField (spec B10): one size — a 40dp Radius.Full pill, SurfaceSubtle
/// fill, no border (E0) — leading search glyph (Md, TextMuted), BodyM entry, and a clear button
/// while the query is non-empty (clears through <see cref="OnChanged"/> — the controlled model).
/// Enter fires <see cref="OnSubmit"/> immediately. v1 fences: the focused Cancel slide-in rides the
/// state-transition motion system; the 300ms onChanged debounce is the app's until a shared timer
/// primitive exists. Don't add labels/helpers; don't use it as a generic TextInput.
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
        // The instance's style over the theme's Input slot, then its control ladder, then the component's own (§3.10).
        var slot = InputTheme.Merge(theme.Input, Style);
        var height = ControlMetrics.Height(context, SizeVariant.Medium, slot?.Controls);
        var fill = slot?.SearchFill ?? theme.SurfaceSubtle;
        var iconSize = slot?.IconSize ?? IconSize.Dense;

        // Fill the pill's content box so Cross=Center truly centers within the 40dp frame.
        var row = new Row(gap: slot?.Gap ?? 10) { Height = SizeValue.Fill, Cross = CrossAlign.Center };
        row.Add(new Icon(Icons.Search, iconSize, theme.TextMuted)); // spec B10: Md-20 glyph
        row.Add(new Flexible(new Focus(new TextEntry(Query, OnChanged,
            // The pill has no visible label, so the placeholder text is PROMOTED to the real
            // accessible name — a placeholder alone vanishes under text and names nothing.
            label: Placeholder.Length > 0 ? Placeholder : null,
            placeholder: Placeholder,
            onSubmit: OnSubmit,
            role: TypeRole.BodyM), FocusNode, Autofocus), 1));
        if (Query.Length > 0)
        {
            // B10: "glyph 20 in Full circle, hit 48". It was a bare Pressable around the glyph, so
            // the hit rect WAS the 20dp glyph — a target you have to aim at, on the one control a
            // one-handed user pokes at while walking.
            //
            // The circle takes the pill's whole height and, horizontally, the §08 minimum. The
            // vertical falls 8dp short of 48 because the pill is 40 tall and nothing can escape it:
            // Touch.MinTarget's own doc says "the framework expands hit-slop symmetrically" and NO
            // realizer implements that — a framework-wide gap this component cannot close alone, and
            // the reason Slider and PageIndicator each size their own target by hand.
            row.Add(new Pressable(
                new Box(new BoxStyle
                {
                    Width = Touch.MinTarget,
                    Height = height,
                    CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
                    Hover = new StyleDiff { Background = fill.MidpointWith(theme.Border) },
                    Pressed = new StyleDiff { Background = theme.Border },
                }, new Icon(Icons.Close, iconSize, theme.TextMuted).Centered()),
                () => OnChanged?.Invoke(""),
                label: SdkStrings.ClearSearch));
        }

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = height,
            Background = fill,
            Foreground = theme.TextPrimary,
            CornerRadius = new CornerRadii(slot?.SearchRadius ?? theme.Shape(ShapeScale.Full)),
            Padding = EdgeInsets.Symmetric(slot?.PaddingX ?? 14, 0),
        }, row);
    }
}
