using System.Globalization;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Serializes any <see cref="IAppTheme"/> to the compact JSON the browser runtime rehydrates into an
/// <c>AppTheme</c> (see <c>materializeTheme</c> in <c>theme-bridge.ts</c>) — the SSR→client THEME
/// BRIDGE. The server emits this blob into <c>window.__EQ_THEME__</c> next to <c>__EQ_CONFIG</c>, and
/// boot calls <c>setPhotonTheme</c> with it before hydration, so client re-renders resolve the SAME
/// colors/shape the SSR markup baked in (both sides read resolved values, not CSS vars — see
/// <see cref="TokenCss.Value"/>). The wire shape mirrors the <c>DesignSystemTsGenerator</c>'s
/// <c>photonTheme</c> exactly; the round-trip is cross-pinned in vitest against <c>photonTheme</c>.
/// </summary>
public static class ThemeBridge
{
    /// <summary>The theme as a single-line JSON object: surfaces, disabledOpacity, per-variant color
    /// groups, the type scale, elevations 0–5, the shape scale, the spacing scale where it is not the default one, the data palette and the code palette — colors as <c>[[r,g,b,a],[r,g,b,a]]</c>
    /// light/dark tuples (with the two More legs after them where a token steps up at More), keys camelCased to match the enum-lowered names the client looks up.</summary>
    /// <param name="theme">The theme to write.</param>
    /// <param name="writeRecord">The function that writes one record of the theme's <see cref="IAppTheme.Values"/>
    /// as JSON, which the browser revives with the record's own hydration spec: the server hands the writer a
    /// Server Action's result is written by, which this assembly cannot reach. Each record is written under its
    /// type's full name, in a <c>values</c> member after the slots, and only for a theme that carries one, so a
    /// caller that writes a theme with none passes nothing and its JSON is what it always was.</param>
    /// <exception cref="InvalidOperationException">The theme carries a record and no writer was handed, or the
    /// writer refused a record: the message names the record, and the writer's own names the member.</exception>
    public static string SerializeJson(IAppTheme theme, Func<object, string>? writeRecord = null)
    {
        if (writeRecord is null && theme.Values.All.Count > 0)
            throw new InvalidOperationException(
                $"The theme {theme.GetType().Name} carries {string.Join(", ", theme.Values.All.Select(record => record.GetType().Name))}, "
                + "and its JSON was asked for without the function that writes a record: hand SerializeJson the writer "
                + "a Server Action's result is written by.");
        return Serialized.GetValue(theme, key => Write(key, writeRecord));
    }

    /// <summary>
    /// The JSON once per theme instance: the shell writes it on every page request, and a theme is the
    /// design system's data, which does not change under a running app (<see cref="ThemeVarMap"/> keeps
    /// its own map per instance for the same reason). A theme that carries records is written with the writer the
    /// first call handed: every caller in a process hands the same one, the wire's (<c>EqJson</c>), and a writer
    /// in the key would miss on every call, since a delegate is a new instance at each conversion.
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IAppTheme, string> Serialized = new();

    private static string Write(IAppTheme theme, Func<object, string>? writeRecord)
    {
        var sb = new StringBuilder();
        sb.Append('{');

        sb.Append("\"surfaces\":{");
        var first = true;
        foreach (var property in typeof(IAppTheme).GetProperties()
                     .Where(p => p.PropertyType == typeof(ColorToken)))
        {
            Comma(sb, ref first);
            Key(sb, Camel(property.Name));
            Token(sb, (ColorToken)property.GetValue(theme)!);
        }
        sb.Append('}');

        sb.Append(",\"disabledOpacity\":").Append(Num(theme.DisabledOpacity));

        sb.Append(",\"variants\":{");
        first = true;
        foreach (var variant in Enum.GetValues<Variant>())
        {
            Comma(sb, ref first);
            Key(sb, Camel(variant.ToString()));
            var c = theme.Colors(variant);
            sb.Append('[');
            Token(sb, c.Base); sb.Append(',');
            Token(sb, c.OnBase); sb.Append(',');
            Token(sb, c.Pressed); sb.Append(',');
            Token(sb, c.Subtle); sb.Append(',');
            Token(sb, c.OnSubtle);
            sb.Append(']');
        }
        sb.Append('}');

        sb.Append(",\"type\":{");
        first = true;
        foreach (var role in Enum.GetValues<TypeRole>())
        {
            Comma(sb, ref first);
            Key(sb, Camel(role.ToString()));
            TypeStyleJson(sb, theme.Type(role));
        }
        sb.Append('}');

        // The theme's CODE FACE. Emitted only when it names one, for the reason the type tail gives:
        // a theme with no opinion sends the payload it always sent. It rides beside the roles rather
        // than inside one because Mono is a per-NODE property and no shipped role sets it, so the
        // two never meet — the same argument `IAppTheme.MonoFamily` makes for existing at all.
        if (FaceName.Usable(theme.MonoFamily?.Name) is { } mono)
        {
            sb.Append(",\"monoFamily\":");
            Family(sb, mono, theme.MonoFamily!);
        }
        // The TEXT face beside it, by the same rule, and the selected text's colour when the theme
        // names one: the two members of the document that every theme need not answer, so the
        // surfaces above (every ColorToken of the contract) cannot carry them.
        if (FaceName.Usable(theme.TextFamily?.Name) is { } text)
        {
            sb.Append(",\"textFamily\":");
            Family(sb, text, theme.TextFamily!);
        }
        if (theme.OnSelection is { } onSelection)
        {
            sb.Append(",\"onSelection\":");
            Token(sb, onSelection);
        }

        // Each level as its list of shadows, the first on top (#2482): [x, y, blur, spread, colour, inner].
        sb.Append(",\"elevations\":[");
        for (var level = 0; level <= 5; level++)
        {
            if (level > 0) sb.Append(',');
            var shadows = theme.Elevation(level);
            sb.Append('[');
            for (var i = 0; i < shadows.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var shadow = shadows[i];
                sb.Append('[').Append(Num(shadow.OffsetX)).Append(',').Append(Num(shadow.OffsetY)).Append(',')
                  .Append(Num(shadow.Blur)).Append(',').Append(Num(shadow.Spread)).Append(',');
                Token(sb, shadow.Color);
                sb.Append(',').Append(shadow.Inner ? "true" : "false").Append(']');
            }
            sb.Append(']');
        }
        sb.Append(']');

        sb.Append(",\"shape\":{");
        first = true;
        foreach (var scale in Enum.GetValues<ShapeScale>())
        {
            Comma(sb, ref first);
            Key(sb, Camel(scale.ToString()));
            sb.Append(Num(theme.Shape(scale)));
        }
        sb.Append('}');

        // The spacing scale, when the theme states another grid than the default one, each rung as the shortest text that reads
        // back as the same float (the browser compares two scales exactly): the browser's theme answers the
        // default where the payload carries none, so a theme with no opinion sends the payload it always sent, as the type
        // tail and the faces do.
        if (theme.Spacing != SpaceScale.Default)
        {
            sb.Append(",\"spacing\":{");
            first = true;
            foreach (var step in Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None))
            {
                Comma(sb, ref first);
                Key(sb, Camel(step.ToString()));
                sb.Append(Exact(theme.Spacing.Of(step)));
            }
            sb.Append('}');
        }

        // The motion roles, by the rule of the spacing scale: only where the theme states its own, each as its duration and
        // its curve's four points.
        if (theme.MotionRoles != MotionRoles.Default)
        {
            sb.Append(",\"motionRoles\":{");
            first = true;
            foreach (var (name, role) in Roles(theme.MotionRoles))
            {
                Comma(sb, ref first);
                Key(sb, name);
                MotionJson(sb, role);
            }
            sb.Append('}');
        }

        // The colour of every kind of code token: the browser's theme answers Code from these, or a theme
        // that overrides it would colour a CodeBlock on the server and lose it once the page rendered (#936).
        sb.Append(",\"code\":{");
        first = true;
        foreach (var kind in Enum.GetValues<CodeTokenKind>())
        {
            Comma(sb, ref first);
            Key(sb, Camel(kind.ToString()));
            Token(sb, theme.Code(kind));
        }
        sb.Append('}');

        sb.Append(",\"data\":{");
        var data = theme.Data;
        sb.Append("\"series\":");
        Tokens(sb, data.Series);
        sb.Append(",\"sequential\":");
        Tokens(sb, data.Sequential);
        sb.Append(",\"diverging\":");
        Tokens(sb, [data.Diverging.Negative, data.Diverging.Midpoint, data.Diverging.Positive]);
        sb.Append(",\"other\":");
        Token(sb, data.Other);
        sb.Append(",\"status\":");
        Tokens(sb, [data.Status.Good, data.Status.Warning, data.Status.Serious, data.Status.Critical]);
        sb.Append('}');

        // The component slots (docs/ELEMENT-TREE-PLAN.md §3.10), every one the theme answers, under the
        // member's camel-cased name and with the members it names: a member left out is the next step
        // of the slot order on the client as on the server. Read by reflection, so a slot a family adds
        // crosses with nothing written here.
        foreach (var (name, slot) in Slots(theme))
        {
            sb.Append(',');
            Key(sb, name);
            sb.Append(IsItsRecordsDefault(slot) ? $"\"{DefaultMarker}\"" : SlotJson(slot, writeRecord));
        }

        // The theme's own values (IAppTheme.Values), each under its type's full name, which is how the browser's
        // read finds it, and in the writer a Server Action's result is written by, whose JSON the record's own
        // hydration spec revives. Emitted only for a theme that carries one, so every other sends what it sent.
        if (theme.Values.All is { Count: > 0 } records)
        {
            sb.Append(",\"values\":{");
            first = true;
            foreach (var record in records)
            {
                Comma(sb, ref first);
                sb.Append('"').Append(Text(record.GetType().FullName ?? record.GetType().Name)).Append("\":");
                sb.Append(RecordJson(theme, record, writeRecord!));
            }
            sb.Append('}');
        }
        sb.Append('}');
        return sb.ToString();
    }

    /// <summary>One record of the theme's values, as the writer the server handed writes it, or the writer's
    /// refusal with the record and the theme named beside the member the writer names.</summary>
    private static string RecordJson(IAppTheme theme, object record, Func<object, string> writeRecord)
    {
        try
        {
            return writeRecord(record);
        }
        catch (Exception refused) when (refused is NotSupportedException or InvalidOperationException or ArgumentException
                                            or FormatException)
        {
            throw new InvalidOperationException(
                $"The theme {theme.GetType().Name} carries a {record.GetType().Name} that cannot cross to the browser: a "
                + "record holds data, the theme's tokens, type styles, numbers, flags, strings, enums and lists and records "
                + $"of them, and no delegate or node. {refused.Message}", refused);
        }
    }

    /// <summary>
    /// A type style as the browser rebuilds it, a role of the scale and a slot's member alike:
    /// <c>[size, lineHeight, weight, tracking, scaling]</c>, then its mono flag, its slant, its face and its fluid size
    /// when it has any of them. The scaling is <c>0</c> for the platform's own curve, <c>[growth, ceiling]</c> for a
    /// linear one (<c>null</c> for no ceiling), and the list of its stops, each <c>[scale, size, lineHeight]</c>.
    /// </summary>
    private static void TypeStyleJson(StringBuilder sb, TypeStyle s)
    {
        // Every number of a style crosses whole: the browser divides them into the share of the text size, the
        // unitless line height and the em tracking, and compares a table's stop at 1 with the style's own size.
        // Four decimals of each moved the quotient's last digit and the class it lands in, and refused the table.
        // A size of four decimals or fewer reads the same either way.
        sb.Append('[').Append(Exact(s.Size)).Append(',').Append(Exact(s.LineHeight))
          .Append(",\"").Append(Camel(s.Weight.ToString())).Append("\",")
          .Append(Exact(s.Tracking)).Append(',');
        Scaling(sb, s.Scaling);
        // The TAIL rides only when it says something. Five values were lossless for a theme
        // whose roles are all proportional, upright and unnamed — which every shipped one is —
        // and lossy for the first branded theme, which is the whole point of a face. Appended
        // rather than always emitted so the common payload stays byte-identical.
        if (s.Mono || s.Italic || s.Family is { Name.Length: > 0 } || s.Fluid is not null)
        {
            sb.Append(',').Append(s.Mono ? "true" : "false")
              .Append(',').Append(s.Italic ? "true" : "false");
            var face = FaceName.Usable(s.Family?.Name);
            if (face is not null)
            {
                sb.Append(',');
                Family(sb, face, s.Family!);
            }
            // A size that follows the window rides last, after a family slot it may have to
            // hold open: without it the browser's role is the ceiling while the server's is the
            // clamp, and a component that sets a role as its override hydrates to another size.
            if (s.Fluid is { } fluid)
            {
                if (face is null) sb.Append(",null");
                sb.Append(",[").Append(Exact(fluid.Min)).Append(',').Append(Exact(fluid.PercentOfWindow))
                  .Append(',').Append(Exact(fluid.Max)).Append(']');
            }
        }
        sb.Append(']');
    }

    /// <summary>A scaling as the browser rebuilds it. A growth, a ceiling and a stop cross whole, as a fluid size does:
    /// a stop's factor is a quotient (<c>14 / 17</c>) the browser compares against the one it computes.</summary>
    private static void Scaling(StringBuilder sb, TypeScaling scaling)
    {
        switch (scaling.Kind)
        {
            case TypeScalingKind.Linear:
                sb.Append('[').Append(Exact(scaling.Growth)).Append(',')
                  .Append(scaling.Ceiling is { } ceiling ? Exact(ceiling) : "null").Append(']');
                break;
            case TypeScalingKind.Stops:
                sb.Append('[');
                for (var i = 0; i < scaling.Table!.Count; i++)
                {
                    var stop = scaling.Table[i];
                    if (i > 0) sb.Append(',');
                    sb.Append('[').Append(Exact(stop.Scale)).Append(',').Append(Exact(stop.Size)).Append(',')
                      .Append(Exact(stop.LineHeight)).Append(']');
                }
                sb.Append(']');
                break;
            default:
                sb.Append('0');
                break;
        }
    }

    /// <summary>Every slot the theme answers, by the name the browser reads it under: each member of
    /// <see cref="IAppTheme"/> whose type is a slot record, in declaration order. A theme that names no spreadsheet slot
    /// crosses none, as it names none: the browser derives the tones a formula's references are drawn in from the theme's
    /// series, as Photon does (<see cref="ReferenceTones"/>), so the slot is the theme's own and not one the server
    /// resolved.</summary>
    internal static IEnumerable<(string Name, object Slot)> Slots(IAppTheme theme) =>
        SlotProperties()
            .Select(property => (Camel(property.Name), property.GetValue(theme)))
            .Where(slot => slot.Item2 is not null)
            .Select(slot => (slot.Item1, slot.Item2!));

    /// <summary>The roles a theme states, under the name the browser reads each by: every one the record has, so a role
    /// added to it crosses with nothing written here.</summary>
    internal static IEnumerable<(string Name, MotionSpec Role)> Roles(MotionRoles roles) =>
        RoleMembers.Select(member => (Camel(member.Name), (MotionSpec)member.GetValue(roles)!));

    private static readonly System.Reflection.PropertyInfo[] RoleMembers = typeof(MotionRoles).GetProperties()
        .Where(property => property.PropertyType == typeof(MotionSpec)).ToArray();

    /// <summary>What a slot that IS its record's default is written as: the browser reads it as that default
    /// (<c>slotDefaults</c> in <c>theme-slots.ts</c>), where a slot left out is a theme that answers none.</summary>
    internal const string DefaultMarker = "default";

    /// <summary>
    /// The slot records that state a fallback of their own: a record with a public static <c>Default</c> of its own type
    /// (<see cref="ButtonTheme.Default"/>). The browser holds the same value, written once from the C# one by the design
    /// system's generator, and a component merges it under whatever the theme's slot states.
    /// </summary>
    internal static IEnumerable<object> Defaults() =>
        SlotProperties()
            .Select(slot => slot.PropertyType.GetProperty("Default", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            .Where(fallback => fallback is not null && SlotProperties().Any(slot => slot.PropertyType == fallback.PropertyType))
            .Select(fallback => fallback!.GetValue(null)!);

    /// <summary>
    /// Whether the slot IS its record's <c>Default</c>. Its members are not written, since the browser holds the same value
    /// (<see cref="Defaults"/>); the slot is written as <see cref="DefaultMarker"/>, which the browser reads as that value, so
    /// a theme that answers it and a theme that answers none (a slot left out) stay told apart.
    /// </summary>
    internal static bool IsItsRecordsDefault(object slot) =>
        slot.GetType().GetProperty("Default", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static) is { } fallback
        && fallback.PropertyType == slot.GetType() && slot.Equals(fallback.GetValue(null));

    /// <summary>The members of <see cref="IAppTheme"/> that are slots: a record of the vocabulary named
    /// for what it styles (<c>ButtonTheme</c>, <c>SheetTheme</c>…).</summary>
    internal static IEnumerable<System.Reflection.PropertyInfo> SlotProperties() => SlotMembers;

    private static readonly System.Reflection.PropertyInfo[] SlotMembers = typeof(IAppTheme).GetProperties()
        .Where(property => property.PropertyType is { IsClass: true } type
            && type.Assembly == typeof(IAppTheme).Assembly
            && type.Name.EndsWith("Theme", StringComparison.Ordinal))
        .ToArray();

    /// <summary>
    /// A slot record as JSON: each member that answers, under its camel-cased name. A number (a float, an
    /// int) as itself, a flag as true or false, an enum by its camel-cased name, a colour as the light/dark tuple, a list
    /// of colours as a list of them, insets as
    /// <c>[start, top, end, bottom]</c>, a type style as the type scale writes one, and a nested record
    /// (a ladder, a family's own ladder) the same way. <c>ThemeSlotsTests</c> holds every member of every
    /// slot to having a form here.
    /// </summary>
    internal static string SlotJson(object record, Func<object, string>? writeRecord = null)
    {
        var sb = new StringBuilder();
        sb.Append('{');
        var first = true;
        // The members of the value: a record's static fallback (ButtonTheme.Default) is no member of any one of them.
        foreach (var property in record.GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                     .Where(property => property.GetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0))
        {
            if (property.GetValue(record) is not { } value) continue;
            Comma(ref first, sb);
            Key(sb, Camel(property.Name));
            SlotValue(sb, value, writeRecord);
        }
        sb.Append('}');
        return sb.ToString();
    }

    private static void SlotValue(StringBuilder sb, object value, Func<object, string>? writeRecord)
    {
        switch (value)
        {
            case float number:
                sb.Append(Num(number));
                break;
            case int count:
                sb.Append(count.ToString(CultureInfo.InvariantCulture));
                break;
            case bool flag:
                sb.Append(flag ? "true" : "false");
                break;
            case Enum named:
                sb.Append('"').Append(Camel(named.ToString())).Append('"');
                break;
            case ColorToken token:
                Token(sb, token);
                break;
            case IReadOnlyList<ColorToken> tokens:
                Tokens(sb, tokens);
                break;
            case ThemeColor themeColor:
                ThemeColorJson(sb, themeColor);
                break;
            // A part look's size (#2569): dp as a number, the two words by their names, the window less an inset as an object.
            case SizeValue size:
                sb.Append(size.Kind switch
                {
                    SizeKind.Fixed => Num(size.Value),
                    SizeKind.WindowMinus => "{\"windowMinus\":" + Num(size.Value) + "}",
                    _ => "\"" + Camel(size.Kind.ToString()) + "\"",
                });
                break;
            case ThemeBrush themeBrush:
                ThemeBrushJson(sb, themeBrush, writeRecord);
                break;
            case IReadOnlyList<ThemeShadow> shadows:
                ThemeShadowsJson(sb, shadows);
                break;
            case ThemeBorder border:
                ThemeBorderJson(sb, border);
                break;
            case CornerRadii corners:
                sb.Append('[').Append(Num(corners.TopStart)).Append(',').Append(Num(corners.TopEnd)).Append(',')
                  .Append(Num(corners.BottomEnd)).Append(',').Append(Num(corners.BottomStart)).Append(']');
                break;
            case TransitionSpec transition:
                TransitionJson(sb, transition);
                break;
            case MotionSpec motion:
                MotionJson(sb, motion);
                break;
            case EdgeInsets insets:
                sb.Append('[').Append(Num(insets.Start)).Append(',').Append(Num(insets.Top)).Append(',')
                  .Append(Num(insets.End)).Append(',').Append(Num(insets.Bottom)).Append(']');
                break;
            // A glyph (a segmented control's mark, #814) as the twin's constructor takes it, in the record's order.
            case IconGlyph glyph:
                // The strings are a developer's and held to no form, so they take .NET's encoder, which escapes what
                // would end the <script> element the payload is written in.
                sb.Append('[').Append(JsonSerializer.Serialize(glyph.Name)).Append(',').Append(JsonSerializer.Serialize(glyph.Path))
                  .Append(",\"").Append(Camel(glyph.Style.ToString())).Append("\",").Append(JsonSerializer.Serialize(glyph.ViewBox))
                  .Append(',').Append(Num(glyph.StrokeWidth)).Append(',').Append(glyph.EvenOdd ? "true" : "false").Append(',')
                  .Append(glyph.MatchTextDirection ? "true" : "false").Append(']');
                break;
            // As the type scale writes a role, its face, slant, mono flag and fluid size included: five numbers lost
            // them in the browser.
            case TypeStyle style:
                TypeStyleJson(sb, style);
                break;
            case var nested when nested.GetType() is { IsClass: true } type
                                 && type.Assembly == typeof(IAppTheme).Assembly:
                sb.Append(SlotJson(nested, writeRecord));
                break;
            default:
                throw new NotSupportedException(
                    $"A slot member of type {value.GetType().Name} has no form in the theme's JSON: a slot holds "
                    + "numbers, enums, colours and lists of them, insets, motions, type styles and records of them.");
        }
    }

    /// <summary>A motion, a role's or a slot's: <c>[durationMs, x1, y1, x2, y2]</c>.</summary>
    private static void MotionJson(StringBuilder sb, in MotionSpec motion) => sb
        .Append('[').Append(motion.DurationMs).Append(',').Append(Exact(motion.Curve.X1)).Append(',').Append(Exact(motion.Curve.Y1))
        .Append(',').Append(Exact(motion.Curve.X2)).Append(',').Append(Exact(motion.Curve.Y2)).Append(']');

    /// <summary>A transition's first entry, and the ones after it in <c>others</c> where it holds any (#2728), so one entry
    /// keeps the bytes it had.</summary>
    private static void TransitionJson(StringBuilder sb, in TransitionSpec entry)
    {
        sb.Append("{\"channels\":").Append(((int)entry.Channels).ToString(CultureInfo.InvariantCulture))
          .Append(",\"durationMs\":").Append(Num(entry.DurationMs))
          .Append(",\"delayMs\":").Append(Num(entry.DelayMs))
          .Append(",\"easing\":{\"x1\":").Append(Exact(entry.Easing.X1)).Append(",\"y1\":").Append(Exact(entry.Easing.Y1))
          .Append(",\"x2\":").Append(Exact(entry.Easing.X2)).Append(",\"y2\":").Append(Exact(entry.Easing.Y2)).Append('}');
        if (entry.Others is { } others)
        {
            sb.Append(",\"others\":[");
            for (var i = 0; i < others.Count; i++)
            {
                if (i > 0) sb.Append(',');
                TransitionJson(sb, others[i]);
            }
            sb.Append(']');
        }
        sb.Append('}');
    }

    /// <summary>
    /// A part look's colour: a literal as the tuple a slot colour always was, so its bytes do not change; none as
    /// <c>"none"</c>; and anything else as an object, a role (<c>role</c>, with <c>of</c> for the variant it names) or a
    /// colour it was made of (<c>color</c>), at an <c>opacity</c> and laid <c>over</c> another. The browser reads each as the
    /// server resolves it (<c>slotThemeColor</c>).
    /// </summary>
    private static void ThemeColorJson(StringBuilder sb, ThemeColor color)
    {
        if (color.IsNone)
        {
            sb.Append("\"none\"");
            return;
        }
        if (color is { Token: { } literal, Under: null } && color.Opacity == 1f)
        {
            Token(sb, literal);
            return;
        }

        sb.Append('{');
        var first = true;
        if (color.Role is { } role)
        {
            Comma(sb, ref first);
            Key(sb, "role");
            sb.Append('"').Append(Camel(role.ToString())).Append('"');
            if (color.RoleVariant is { } variant)
            {
                sb.Append(",\"of\":\"").Append(Camel(variant.ToString())).Append('"');
            }
        }
        else if (color.Token is { } token)
        {
            Comma(sb, ref first);
            Key(sb, "color");
            Token(sb, token);
        }
        else if (color.Layer is { } layer)
        {
            Comma(sb, ref first);
            Key(sb, "color");
            ThemeColorJson(sb, layer);
        }
        if (color.Opacity != 1f)
        {
            Comma(sb, ref first);
            Key(sb, "opacity");
            // The shortest text that reads back as the same float: four decimals of a third are another single.
            sb.Append(Exact(color.Opacity));
        }
        if (color.Midpoint is { } midpoint)
        {
            Comma(sb, ref first);
            Key(sb, "mid");
            ThemeColorJson(sb, midpoint);
        }
        if (color.Under is { } under)
        {
            Comma(sb, ref first);
            Key(sb, "over");
            ThemeColorJson(sb, under);
        }
        sb.Append('}');
    }

    /// <summary>
    /// A part look's fill: a solid, or none, as the <see cref="ThemeColor"/> it is, so what a fill of one colour writes is
    /// what it wrote when a fill was a colour; and any other brush as its <c>shape</c>, written by the writer a Server
    /// Action's result is written by (the browser revives it as its kind), with its <c>colors</c> and its
    /// <c>opacity</c>.
    /// </summary>
    private static void ThemeBrushJson(StringBuilder sb, ThemeBrush brush, Func<object, string>? writeRecord)
    {
        if (brush.Shape is not { } shape)
        {
            ThemeColorJson(sb, brush.IsNone ? ThemeColor.None : brush.Colors[0]);
            return;
        }

        if (writeRecord is null)
            throw new InvalidOperationException(
                $"A theme's slot fills a part with a {shape.BrushKind} brush, and its JSON was asked for without the "
                + "function that writes a record: hand SerializeJson the writer a Server Action's result is written by.");
        sb.Append("{\"shape\":").Append(writeRecord(shape)).Append(",\"colors\":[");
        for (var i = 0; i < brush.Colors.Count; i++)
        {
            if (i > 0) sb.Append(',');
            ThemeColorJson(sb, brush.Colors[i]);
        }
        sb.Append(']');
        if (brush.Opacity != 1f) sb.Append(",\"opacity\":").Append(Exact(brush.Opacity));
        sb.Append('}');
    }

    /// <summary>A part look's shadows (#2482), each <c>[x, y, blur, spread, colour, inner]</c>, its colour as
    /// <see cref="ThemeColorJson"/> writes a part's. <c>theme-slots.ts</c> reads them (<c>slotThemeShadows</c>).</summary>
    private static void ThemeShadowsJson(StringBuilder sb, IReadOnlyList<ThemeShadow> shadows)
    {
        sb.Append('[');
        for (var i = 0; i < shadows.Count; i++)
        {
            if (i > 0) sb.Append(',');
            var shadow = shadows[i];
            sb.Append('[').Append(Num(shadow.OffsetX)).Append(',').Append(Num(shadow.OffsetY)).Append(',')
              .Append(Num(shadow.Blur)).Append(',').Append(Num(shadow.Spread)).Append(',');
            ThemeColorJson(sb, shadow.Color);
            sb.Append(',').Append(shadow.Inner ? "true" : "false").Append(']');
        }
        sb.Append(']');
    }

    /// <summary>A part look's border (#712): its four sides, each <c>[width, colour, line]</c> with the colour as
    /// <see cref="ThemeColorJson"/> writes a part's, where it sits and whether it is drawn over the box.
    /// <c>theme-slots.ts</c> reads it (<c>slotThemeBorder</c>).</summary>
    private static void ThemeBorderJson(StringBuilder sb, ThemeBorder border)
    {
        sb.Append("{\"sides\":[");
        foreach (var side in (ReadOnlySpan<ThemeBorderSide>)[border.Start, border.Top, border.End, border.Bottom])
        {
            if (sb[^1] != '[') sb.Append(',');
            sb.Append('[').Append(Num(side.Width)).Append(',');
            ThemeColorJson(sb, side.Color);
            sb.Append(",\"").Append(Camel(side.Line.ToString())).Append("\"]");
        }
        sb.Append("],\"align\":\"").Append(Camel(border.Align.ToString())).Append("\",\"overlay\":")
          .Append(border.Overlay ? "true" : "false").Append('}');
    }

    private static void Comma(ref bool first, StringBuilder sb) => Comma(sb, ref first);

    private static void Tokens(StringBuilder sb, IReadOnlyList<ColorToken> tokens)
    {
        sb.Append('[');
        for (var i = 0; i < tokens.Count; i++)
        {
            if (i > 0) sb.Append(',');
            Token(sb, tokens[i]);
        }

        sb.Append(']');
    }

    /// <summary>A token as two, four or six colours: its light and dark legs, its More pair after them when it
    /// differs from Standard at More or at Medium (the twin's tile writes its contrast variants from it, #1937,
    /// where every other colour reaches More through its theme variable), and its Medium pair last when that is
    /// not its More pair. <c>theme-bridge.ts</c> reads the length.</summary>
    private static void Token(StringBuilder sb, ColorToken token)
    {
        sb.Append('[');
        Color(sb, token.Light);
        sb.Append(',');
        Color(sb, token.Dark);
        if (token.DiffersAtMore || token.DiffersAtMedium)
        {
            sb.Append(',');
            Color(sb, token.MoreLight);
            sb.Append(',');
            Color(sb, token.MoreDark);
        }
        if (token.DiffersAtMedium)
        {
            sb.Append(',');
            Color(sb, token.MediumLight);
            sb.Append(',');
            Color(sb, token.MediumDark);
        }
        sb.Append(']');
    }

    private static void Color(StringBuilder sb, Color c) => sb
        .Append('[').Append(c.R).Append(',').Append(c.G).Append(',').Append(c.B).Append(',').Append(c.A).Append(']');

    private static void Key(StringBuilder sb, string name) => sb.Append('"').Append(name).Append("\":");

    private static void Comma(StringBuilder sb, ref bool first)
    {
        if (!first) sb.Append(',');
        first = false;
    }

    private static string Num(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>A float as the shortest text that reads back as the same float.</summary>
    private static string Exact(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>A JSON string body. The only free-form text on this wire is a font family, and it
    /// has already passed <see cref="FaceName.IsWellFormed"/> — which is what keeps this simple:
    /// the payload is written verbatim into a <c>&lt;script&gt;</c> element, where a family
    /// containing <c>&lt;/script&gt;</c> would end the element rather than the string, and no
    /// amount of JSON quoting fixes that. This escapes what JSON requires; the predicate is what
    /// makes the requirement sufficient.</summary>
    private static string Escape(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    /// <summary>
    /// A family as the browser rebuilds it: its <paramref name="name"/> alone where it ships no file,
    /// the payload a theme of platform faces always sent, and otherwise its name and each of its files,
    /// <c>[assembly, resource, minWeight, maxWeight, italic]</c>. The family a component reads after
    /// hydration is then the one it read on the server, its files and its equality included: from its
    /// name alone, <c>TextFamily.Files</c> held two files on the server and none in the browser
    /// (Copilot's third review of #1062).
    /// </summary>
    private static void Family(StringBuilder sb, string name, FontFamily family)
    {
        if (family.Files.Count == 0)
        {
            sb.Append('"').Append(Escape(name)).Append('"');
            return;
        }
        sb.Append("[\"").Append(Escape(name)).Append('"');
        foreach (var file in family.Files)
            sb.Append(",[\"").Append(Text(file.Assembly)).Append("\",\"").Append(Text(file.Resource)).Append("\",")
              .Append(file.MinWeight.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(file.MaxWeight.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(file.Italic ? "true" : "false").Append(']');
        sb.Append(']');
    }

    /// <summary>
    /// A JSON string body for text no rule has vetted: a face file's assembly and resource, which a
    /// theme may write by hand. Beside what JSON requires, a <c>&lt;</c> is its escape, so nothing a
    /// name holds can close the <c>&lt;script&gt;</c> element the payload is written into, and a control
    /// character is its escape, so nothing can end the string.
    /// </summary>
    private static string Text(string value)
    {
        var text = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (c is '"' or '\\') text.Append('\\').Append(c);
            else if (c == '<' || c < ' ') text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            else text.Append(c);
        }
        return text.ToString();
    }

    private static string Camel(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}
