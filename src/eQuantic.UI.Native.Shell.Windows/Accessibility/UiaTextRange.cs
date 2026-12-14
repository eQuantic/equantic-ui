using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// A span of a field's text, as UI Automation's text pattern hands it to a reader (<c>ITextRangeProvider</c>, #2180):
/// the selection, the caret as a span of nothing, or the whole document. Narrator reads the caret's move through it,
/// growing the span to the character, the word or the line the caret moved by, and reads the text it then holds.
/// <para>
/// Its two ends count UTF-16 code units of the node's value, and are held to the text the node says now at every
/// call: a field edited since the reader took the range answers within the text it has. The units are
/// <see cref="UiaTextUnits"/>'; this object applies them and answers COM through <see cref="UiaVtables"/>.
/// </para>
/// </summary>
internal sealed unsafe class UiaTextRange
{
    /// <summary><c>E_INVALIDARG</c>: a range of another element, or an endpoint that is neither end.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    // TextPatternRangeEndpoint's values.
    public const int StartEndpoint = 0;
    public const int EndEndpoint = 1;

    private int _start;
    private int _end;

    public UiaTextRange(UiaElement element, int start, int end)
    {
        Element = element;
        _start = start;
        _end = end;
    }

    /// <summary>The element whose text this spans.</summary>
    public UiaElement Element { get; }

    /// <summary>The element's text now; refuses once its node left or offers no text.</summary>
    private string Text => Element.Text;

    /// <summary>The span's start, held to the text there is now.</summary>
    public int Start => Math.Clamp(_start, 0, Text.Length);

    /// <summary>The span's end, held to the text and never before the start.</summary>
    public int End => Math.Clamp(_end, Start, Text.Length);

    public UiaTextRange Clone() => new(Element, Start, End);

    /// <summary>Whether <paramref name="other"/> spans the same text of the same element.</summary>
    public bool Compare(UiaTextRange other) =>
        ReferenceEquals(other.Element, Element) && other.Start == Start && other.End == End;

    /// <summary>Where one end stands against one of <paramref name="target"/>'s: negative before, zero at, positive after.</summary>
    public int CompareEndpoints(int endpoint, UiaTextRange target, int targetEndpoint) =>
        At(endpoint) - Of(target).At(targetEndpoint);

    public void ExpandToEnclosingUnit(int unit) => (_start, _end) = UiaTextUnits.Expand(Text, Start, End, Unit(unit));

    /// <summary>The first span of this one that holds <paramref name="text"/>, or the last when going
    /// <paramref name="backward"/>; null when none does.</summary>
    public UiaTextRange? FindText(string text, bool backward, bool ignoreCase)
    {
        var held = Text[Start..End];
        // Ordinal, so a match is exactly as long as what was sought: a culture's comparison can match a different
        // length (an ignorable character, a composed letter against a decomposed one), and the range would miss it.
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var at = text.Length == 0 ? -1 : backward ? held.LastIndexOf(text, comparison) : held.IndexOf(text, comparison);
        return at < 0 ? null : new UiaTextRange(Element, Start + at, Start + at + text.Length);
    }

    /// <summary>The text the span holds, cut to <paramref name="maxLength"/> when it is not -1.</summary>
    public string GetText(int maxLength)
    {
        var held = Text[Start..End];
        return maxLength >= 0 && maxLength < held.Length ? held[..maxLength] : held;
    }

    public int Move(int unit, int count)
    {
        int start = Start, end = End;
        var moved = UiaTextUnits.Move(Text, ref start, ref end, Unit(unit), count);
        (_start, _end) = (start, end);
        return moved;
    }

    /// <summary>Moves one end by units; an end that crosses the other takes it along, so the span stays in order.</summary>
    public int MoveEndpointByUnit(int endpoint, int unit, int count)
    {
        var position = At(endpoint);
        var moved = UiaTextUnits.MoveEndpoint(Text, ref position, Unit(unit), count);
        Place(endpoint, position);
        return moved;
    }

    public void MoveEndpointByRange(int endpoint, UiaTextRange target, int targetEndpoint) =>
        Place(endpoint, Of(target).At(targetEndpoint));

    /// <summary>Selects the span in the field, as a person dragging over it would: its start the anchor, its end the caret.</summary>
    public void Select() => Element.SelectText(Start, End);

    /// <summary>A field holds one selection: there is nothing to add a second span to.</summary>
    public void AddToSelection() => throw UiaProvider.Error(UiaProvider.InvalidOperation);

    public void RemoveFromSelection() => throw UiaProvider.Error(UiaProvider.InvalidOperation);

    /// <summary>The field is already where the reader is: the node is read where it is drawn.</summary>
    public void ScrollIntoView() => _ = Text;

    /// <summary>
    /// Whether the span's text is read-only (<c>UIA_IsReadOnlyAttributeId</c>), the one attribute the node knows: a
    /// field nobody can type into. Null for every other attribute, which the vtable answers as not supported.
    /// </summary>
    public bool? Attribute(int attribute) => attribute == 40015 ? Element.ValueIsReadOnly : null;

    private int At(int endpoint) => endpoint switch
    {
        StartEndpoint => Start,
        EndEndpoint => End,
        _ => throw Argument(),
    };

    private void Place(int endpoint, int position)
    {
        int start = Start, end = End;
        position = Math.Clamp(position, 0, Text.Length);
        if (endpoint == StartEndpoint) (start, end) = (position, Math.Max(end, position));
        else if (endpoint == EndEndpoint) (start, end) = (Math.Min(start, position), position);
        else throw Argument();
        (_start, _end) = (start, end);
    }

    /// <summary>A range of this same element, or a refusal: two fields' texts have no order between them.</summary>
    private UiaTextRange Of(UiaTextRange target) => ReferenceEquals(target.Element, Element) ? target : throw Argument();

    private static UiaTextUnit Unit(int unit) =>
        Enum.IsDefined(typeof(UiaTextUnit), unit) ? (UiaTextUnit)unit : throw Argument();

    private static COMException Argument() => new("UI Automation error: invalid argument", InvalidArgument);
}
