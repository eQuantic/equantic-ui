using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>The patterns' entry points (#310), each calling the <see cref="UiaElement"/> member of its
/// name. Only an element's vtables hold them.</summary>
internal static unsafe partial class UiaVtables
{
    private static UiaElement Element(IntPtr self) => UiaComWrappers.Of<UiaElement>(self);

    /// <summary>Runs <paramref name="act"/> on the element and answers its HRESULT.</summary>
    private static int On(IntPtr self, Action<UiaElement> act)
    {
        try
        {
            act(Element(self));
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    /// <summary>Writes what <paramref name="read"/> answers into <paramref name="result"/>, cleared first.</summary>
    private static int Read<T>(IntPtr self, T* result, Func<UiaElement, T> read) where T : unmanaged
    {
        *result = default;
        try
        {
            *result = read(Element(self));
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    private static int Flag(IntPtr self, int* result, Func<UiaElement, bool> read) =>
        Read(self, result, element => read(element) ? 1 : 0);

    /// <summary>An element answered as an <c>IRawElementProviderSimple</c>, or null.</summary>
    private static int Simplest(IntPtr self, IntPtr* result, Func<UiaElement, UiaElement?> read) =>
        Read(self, result, element => UiaComWrappers.Interface(read(element), Simple));

    // ---- IInvokeProvider --------------------------------------------------------------------------

    private static IntPtr InvokeTable()
    {
        var table = Table(4);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&InvokeInvoke;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int InvokeInvoke(IntPtr self) => On(self, element => element.Invoke());

    // ---- IToggleProvider --------------------------------------------------------------------------

    private static IntPtr ToggleTable()
    {
        var table = Table(5);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&ToggleToggle;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&ToggleGetState;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int ToggleToggle(IntPtr self) => On(self, element => element.Toggle());

    [UnmanagedCallersOnly]
    private static int ToggleGetState(IntPtr self, int* result) => Read(self, result, element => element.ToggleState);

    // ---- IValueProvider ---------------------------------------------------------------------------

    private static IntPtr ValueTable()
    {
        var table = Table(6);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, char*, int>)&ValueSet;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&ValueGet;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&ValueIsReadOnly;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int ValueSet(IntPtr self, char* value)
    {
        var text = value is null ? "" : new string(value);
        return On(self, element => element.SetValue(text));
    }

    /// <summary>A <c>BSTR</c> UI Automation frees.</summary>
    [UnmanagedCallersOnly]
    private static int ValueGet(IntPtr self, IntPtr* result) =>
        Read(self, result, element => Marshal.StringToBSTR(element.Value));

    [UnmanagedCallersOnly]
    private static int ValueIsReadOnly(IntPtr self, int* result) => Flag(self, result, element => element.ValueIsReadOnly);

    // ---- IRangeValueProvider ----------------------------------------------------------------------

    private static IntPtr RangeValueTable()
    {
        var table = Table(10);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, double, int>)&RangeSet;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&RangeGet;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&RangeIsReadOnly;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&RangeMaximum;
        table[7] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&RangeMinimum;
        table[8] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&RangeStep;
        table[9] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&RangeStep;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int RangeSet(IntPtr self, double value) => On(self, element => element.SetRange(value));

    [UnmanagedCallersOnly]
    private static int RangeGet(IntPtr self, double* result) => Read(self, result, element => element.RangeNow);

    [UnmanagedCallersOnly]
    private static int RangeIsReadOnly(IntPtr self, int* result) => Flag(self, result, element => element.RangeIsReadOnly);

    [UnmanagedCallersOnly]
    private static int RangeMaximum(IntPtr self, double* result) => Read(self, result, element => element.RangeMax);

    [UnmanagedCallersOnly]
    private static int RangeMinimum(IntPtr self, double* result) => Read(self, result, element => element.RangeMin);

    /// <summary>The large and the small change alike: the step is the Adjustable's own, which the tree does not
    /// know, and NaN is what UI Automation takes for "not known" (<see cref="UiaElement.SetRange"/>).</summary>
    [UnmanagedCallersOnly]
    private static int RangeStep(IntPtr self, double* result) => Read(self, result, element =>
    {
        _ = element.RangeNow;
        return double.NaN;
    });

    // ---- ITransformProvider2 ----------------------------------------------------------------------

    /// <summary>Its first six are <c>ITransformProvider</c>'s, which it extends: an element is moved, resized and turned by
    /// none of them (#1663).</summary>
    private static IntPtr Transform2Table()
    {
        var table = Table(15);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, double, double, int>)&TransformTo;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, double, double, int>)&TransformTo;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, double, int>)&TransformBy;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&TransformNever;
        table[7] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&TransformNever;
        table[8] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&TransformNever;
        table[9] = (IntPtr)(delegate* unmanaged<IntPtr, double, int>)&TransformBy;
        table[10] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&TransformCanZoom;
        table[11] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&TransformZoomLevel;
        table[12] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&TransformZoomLevel;
        table[13] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&TransformZoomLevel;
        table[14] = (IntPtr)(delegate* unmanaged<IntPtr, int, int>)&TransformZoomByUnit;
        return (IntPtr)table;
    }

    /// <summary>Move and Resize.</summary>
    [UnmanagedCallersOnly]
    private static int TransformTo(IntPtr self, double x, double y) => On(self, element => element.Transform());

    /// <summary>Rotate, and Zoom to a level.</summary>
    [UnmanagedCallersOnly]
    private static int TransformBy(IntPtr self, double by) => On(self, element => element.Transform());

    /// <summary>CanMove, CanResize and CanRotate.</summary>
    [UnmanagedCallersOnly]
    private static int TransformNever(IntPtr self, int* result) => Flag(self, result, element => element.CanTransform);

    [UnmanagedCallersOnly]
    private static int TransformCanZoom(IntPtr self, int* result) => Flag(self, result, element => element.CanZoom);

    /// <summary>The level, the least and the most alike: the app keeps them, and tells no one.</summary>
    [UnmanagedCallersOnly]
    private static int TransformZoomLevel(IntPtr self, double* result) => Read(self, result, element => element.ZoomLevel);

    [UnmanagedCallersOnly]
    private static int TransformZoomByUnit(IntPtr self, int unit) => On(self, element => element.ZoomByUnit(unit));

    // ---- IExpandCollapseProvider ------------------------------------------------------------------

    private static IntPtr ExpandCollapseTable()
    {
        var table = Table(6);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&ExpandCollapseExpand;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&ExpandCollapseCollapse;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&ExpandCollapseGetState;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int ExpandCollapseExpand(IntPtr self) => On(self, element => element.Expand());

    [UnmanagedCallersOnly]
    private static int ExpandCollapseCollapse(IntPtr self) => On(self, element => element.Collapse());

    [UnmanagedCallersOnly]
    private static int ExpandCollapseGetState(IntPtr self, int* result) =>
        Read(self, result, element => element.ExpandCollapseState);

    // ---- ISelectionItemProvider -------------------------------------------------------------------

    private static IntPtr SelectionItemTable()
    {
        var table = Table(8);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&SelectionItemSelect;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&SelectionItemAdd;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&SelectionItemRemove;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&SelectionItemIsSelected;
        table[7] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&SelectionItemContainer;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int SelectionItemSelect(IntPtr self) => On(self, element => element.Select());

    /// <summary>A single choice: adding to it is picking.</summary>
    [UnmanagedCallersOnly]
    private static int SelectionItemAdd(IntPtr self) => On(self, element => element.Select());

    [UnmanagedCallersOnly]
    private static int SelectionItemRemove(IntPtr self) => On(self, element => element.RemoveFromSelection());

    [UnmanagedCallersOnly]
    private static int SelectionItemIsSelected(IntPtr self, int* result) =>
        Flag(self, result, element => element.IsSelected);

    /// <summary>No container: a selection's container is not offered by the flat tree yet.</summary>
    [UnmanagedCallersOnly]
    private static int SelectionItemContainer(IntPtr self, IntPtr* result) =>
        Simplest(self, result, element =>
        {
            _ = element.IsSelected;
            return null;
        });

    // ---- IGridProvider ----------------------------------------------------------------------------

    private static IntPtr GridTable()
    {
        var table = Table(6);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int, int, IntPtr*, int>)&GridGetItem;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&GridRowCount;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&GridColumnCount;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int GridGetItem(IntPtr self, int row, int column, IntPtr* result) =>
        Simplest(self, result, element => element.Item(row, column));

    [UnmanagedCallersOnly]
    private static int GridRowCount(IntPtr self, int* result) => Read(self, result, element => element.RowCount);

    [UnmanagedCallersOnly]
    private static int GridColumnCount(IntPtr self, int* result) => Read(self, result, element => element.ColumnCount);

    // ---- IGridItemProvider ------------------------------------------------------------------------

    private static IntPtr GridItemTable()
    {
        var table = Table(8);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&GridItemRow;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&GridItemColumn;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&GridItemRowSpan;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&GridItemColumnSpan;
        table[7] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&GridItemContainingGrid;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int GridItemRow(IntPtr self, int* result) => Read(self, result, element => element.Row);

    [UnmanagedCallersOnly]
    private static int GridItemColumn(IntPtr self, int* result) => Read(self, result, element => element.Column);

    [UnmanagedCallersOnly]
    private static int GridItemRowSpan(IntPtr self, int* result) => Read(self, result, element => element.RowSpan);

    [UnmanagedCallersOnly]
    private static int GridItemColumnSpan(IntPtr self, int* result) => Read(self, result, element => element.ColumnSpan);

    [UnmanagedCallersOnly]
    private static int GridItemContainingGrid(IntPtr self, IntPtr* result) =>
        Simplest(self, result, element => element.ContainingGrid);
}
