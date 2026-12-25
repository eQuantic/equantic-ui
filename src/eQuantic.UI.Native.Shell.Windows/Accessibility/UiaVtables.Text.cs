using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// The text pattern's entry points (#2180): <c>ITextProvider</c> on an element, and <c>ITextRangeProvider</c> on each
/// range it hands out, in <c>UIAutomationCore.idl</c>'s slot order. Each calls the member of its name on the element or
/// on the <see cref="UiaTextRange"/>, and a range is handed out with a reference COM owns.
/// </summary>
internal static unsafe partial class UiaVtables
{
    private const ushort VtR8 = 5;
    private const ushort VtUnknown = 13;

    private const int RangeCount = 1;

    /// <summary>What a text range exposes: its own interface alone.</summary>
    public static ComWrappers.ComInterfaceEntry* RangeEntries(out int count)
    {
        count = RangeCount;
        return Ranges;
    }

    private static ComWrappers.ComInterfaceEntry* BuildRanges()
    {
        var entries = (ComWrappers.ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(
            typeof(UiaVtables), sizeof(ComWrappers.ComInterfaceEntry) * RangeCount);
        RangeVtable = TextRangeTable();
        entries[0] = new() { IID = TextRangeProvider, Vtable = RangeVtable };
        return entries;
    }

    /// <summary>
    /// The table every range this bridge hands out points at, set once by <see cref="BuildRanges"/>: a range a client
    /// passes back is one of ours only when its first word is this table. No initializer, so the file order of the
    /// partial class cannot reset it after <see cref="BuildRanges"/> ran.
    /// </summary>
    private static IntPtr RangeVtable;

    /// <summary>Whether <paramref name="pointer"/> is a range this bridge handed out, and not another provider's
    /// interface, which reading as ours would take for an object it is not.</summary>
    internal static bool IsOurRange(IntPtr pointer) => pointer != IntPtr.Zero && *(IntPtr*)pointer == RangeVtable;

    /// <summary>A range as an <c>ITextRangeProvider</c>, or zero for none.</summary>
    private static IntPtr RangeOut(UiaTextRange? range) => UiaComWrappers.Interface(range, TextRangeProvider);

    /// <summary>The ranges as a <c>SAFEARRAY</c> of their <c>ITextRangeProvider</c>s, which UI Automation frees.</summary>
    private static IntPtr RangesOut(UiaTextRange[] ranges) => UiaCore.Unknowns([.. ranges.Select(RangeOut)]);

    private static UiaTextRange Range(IntPtr self) => UiaComWrappers.Of<UiaTextRange>(self);

    /// <summary>The range behind an <c>ITextRangeProvider</c> a client handed back: one of this bridge's, or a refusal.</summary>
    private static UiaTextRange RangeIn(IntPtr pointer)
    {
        if (!IsOurRange(pointer)) throw new COMException("UI Automation error: not a range of this window", unchecked((int)0x80070057));
        return Range(pointer);
    }

    private static int OnRange(IntPtr self, Action<UiaTextRange> act)
    {
        try
        {
            act(Range(self));
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    private static int ReadRange<T>(IntPtr self, T* result, Func<UiaTextRange, T> read) where T : unmanaged
    {
        *result = default;
        try
        {
            *result = read(Range(self));
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    // ---- ITextProvider ----------------------------------------------------------------------------

    private static IntPtr TextTable()
    {
        var table = Table(9);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&TextGetSelection;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&TextGetVisibleRanges;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr*, int>)&TextRangeFromChild;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, UiaPoint, IntPtr*, int>)&TextRangeFromPoint;
        table[7] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&TextGetDocumentRange;
        table[8] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&TextGetSupportedTextSelection;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int TextGetSelection(IntPtr self, IntPtr* result) =>
        Read(self, result, element => RangesOut(element.TextSelection));

    /// <summary>One span: the node knows no scroll inside it, and says the lines around the caret.</summary>
    [UnmanagedCallersOnly]
    private static int TextGetVisibleRanges(IntPtr self, IntPtr* result) =>
        Read(self, result, element => RangesOut([element.VisibleRange]));

    /// <summary>A field has no children in the flat tree: whatever is handed is not its child, and is refused with
    /// <c>E_INVALIDARG</c>, as the interface says.</summary>
    [UnmanagedCallersOnly]
    private static int TextRangeFromChild(IntPtr self, IntPtr child, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            _ = Element(self).Text;
            return unchecked((int)0x80070057);
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    /// <summary>The node knows no glyph's place: a point anywhere in the field is its caret, or its start.</summary>
    [UnmanagedCallersOnly]
    private static int TextRangeFromPoint(IntPtr self, UiaPoint point, IntPtr* result) =>
        Read(self, result, element =>
        {
            var at = element.TextSelection is [var selection] ? selection.End : 0;
            return RangeOut(new UiaTextRange(element, at, at));
        });

    [UnmanagedCallersOnly]
    private static int TextGetDocumentRange(IntPtr self, IntPtr* result) =>
        Read(self, result, element => RangeOut(element.DocumentRange));

    /// <summary><c>SupportedTextSelection_Single</c>: one span.</summary>
    [UnmanagedCallersOnly]
    private static int TextGetSupportedTextSelection(IntPtr self, int* result) =>
        Read(self, result, element =>
        {
            _ = element.Text;
            return 1;
        });

    // ---- ITextRangeProvider -----------------------------------------------------------------------

    private static IntPtr TextRangeTable()
    {
        var table = Table(21);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&RangeClone;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, int*, int>)&RangeCompare;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int, IntPtr, int, int*, int>)&RangeCompareEndpoints;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, int, int>)&RangeExpandToEnclosingUnit;
        table[7] = (IntPtr)(delegate* unmanaged<IntPtr, int, UiaVariant, int, IntPtr*, int>)&RangeFindAttribute;
        table[8] = (IntPtr)(delegate* unmanaged<IntPtr, char*, int, int, IntPtr*, int>)&RangeFindText;
        table[9] = (IntPtr)(delegate* unmanaged<IntPtr, int, UiaVariant*, int>)&RangeGetAttributeValue;
        table[10] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&RangeGetBoundingRectangles;
        table[11] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&RangeGetEnclosingElement;
        table[12] = (IntPtr)(delegate* unmanaged<IntPtr, int, IntPtr*, int>)&RangeGetText;
        table[13] = (IntPtr)(delegate* unmanaged<IntPtr, int, int, int*, int>)&RangeMove;
        table[14] = (IntPtr)(delegate* unmanaged<IntPtr, int, int, int, int*, int>)&RangeMoveEndpointByUnit;
        table[15] = (IntPtr)(delegate* unmanaged<IntPtr, int, IntPtr, int, int>)&RangeMoveEndpointByRange;
        table[16] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&RangeSelect;
        table[17] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&RangeAddToSelection;
        table[18] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&RangeRemoveFromSelection;
        table[19] = (IntPtr)(delegate* unmanaged<IntPtr, int, int>)&RangeScrollIntoView;
        table[20] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&RangeGetChildren;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int RangeClone(IntPtr self, IntPtr* result) => ReadRange(self, result, range => RangeOut(range.Clone()));

    [UnmanagedCallersOnly]
    private static int RangeCompare(IntPtr self, IntPtr other, int* result) =>
        ReadRange(self, result, range => IsOurRange(other) && range.Compare(Range(other)) ? 1 : 0);

    [UnmanagedCallersOnly]
    private static int RangeCompareEndpoints(IntPtr self, int endpoint, IntPtr target, int targetEndpoint, int* result) =>
        ReadRange(self, result, range => range.CompareEndpoints(endpoint, RangeIn(target), targetEndpoint));

    [UnmanagedCallersOnly]
    private static int RangeExpandToEnclosingUnit(IntPtr self, int unit) => OnRange(self, range => range.ExpandToEnclosingUnit(unit));

    /// <summary>No attribute is known but read-only, which a span never changes inside a field: none is found.</summary>
    [UnmanagedCallersOnly]
    private static int RangeFindAttribute(IntPtr self, int attribute, UiaVariant value, int backward, IntPtr* result) =>
        ReadRange(self, result, range =>
        {
            _ = range.Start;
            return RangeOut(null);
        });

    [UnmanagedCallersOnly]
    private static int RangeFindText(IntPtr self, char* text, int backward, int ignoreCase, IntPtr* result)
    {
        var sought = text is null ? "" : new string(text);
        return ReadRange(self, result, range => RangeOut(range.FindText(sought, backward != 0, ignoreCase != 0)));
    }

    /// <summary>Read-only as a boolean, and every other attribute as UI Automation's not-supported value.</summary>
    [UnmanagedCallersOnly]
    private static int RangeGetAttributeValue(IntPtr self, int attribute, UiaVariant* result)
    {
        *result = default;
        try
        {
            if (Range(self).Attribute(attribute) is { } known)
            {
                UiaVariant.Write(UiaValue.Of(known), result);
                return Ok;
            }
            IntPtr notSupported;
            var hr = UiaCore.UiaGetReservedNotSupportedValue(&notSupported);
            if (hr < 0) return hr;
            Marshal.AddRef(notSupported);
            UiaVariant.WriteUnknown(notSupported, result);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    /// <summary>None: the node knows its own rectangle and no glyph's, and an empty answer is UI Automation's "not
    /// on the screen", where a wrong one would draw Narrator's highlight around the whole field.</summary>
    [UnmanagedCallersOnly]
    private static int RangeGetBoundingRectangles(IntPtr self, IntPtr* result) =>
        ReadRange(self, result, range =>
        {
            _ = range.Start;
            return UiaCore.EmptyArray(VtR8);
        });

    [UnmanagedCallersOnly]
    private static int RangeGetEnclosingElement(IntPtr self, IntPtr* result) =>
        ReadRange(self, result, range => UiaComWrappers.Interface(range.Element, Simple));

    /// <summary>A <c>BSTR</c> UI Automation frees.</summary>
    [UnmanagedCallersOnly]
    private static int RangeGetText(IntPtr self, int maxLength, IntPtr* result) =>
        ReadRange(self, result, range => Marshal.StringToBSTR(range.GetText(maxLength)));

    [UnmanagedCallersOnly]
    private static int RangeMove(IntPtr self, int unit, int count, int* result) =>
        ReadRange(self, result, range => range.Move(unit, count));

    [UnmanagedCallersOnly]
    private static int RangeMoveEndpointByUnit(IntPtr self, int endpoint, int unit, int count, int* result) =>
        ReadRange(self, result, range => range.MoveEndpointByUnit(endpoint, unit, count));

    [UnmanagedCallersOnly]
    private static int RangeMoveEndpointByRange(IntPtr self, int endpoint, IntPtr target, int targetEndpoint) =>
        OnRange(self, range => range.MoveEndpointByRange(endpoint, RangeIn(target), targetEndpoint));

    [UnmanagedCallersOnly]
    private static int RangeSelect(IntPtr self) => OnRange(self, range => range.Select());

    [UnmanagedCallersOnly]
    private static int RangeAddToSelection(IntPtr self) => OnRange(self, range => range.AddToSelection());

    [UnmanagedCallersOnly]
    private static int RangeRemoveFromSelection(IntPtr self) => OnRange(self, range => range.RemoveFromSelection());

    [UnmanagedCallersOnly]
    private static int RangeScrollIntoView(IntPtr self, int alignToTop) => OnRange(self, range => range.ScrollIntoView());

    /// <summary>None: a field's text holds no element.</summary>
    [UnmanagedCallersOnly]
    private static int RangeGetChildren(IntPtr self, IntPtr* result) =>
        ReadRange(self, result, range =>
        {
            _ = range.Start;
            return UiaCore.EmptyArray(VtUnknown);
        });
}
