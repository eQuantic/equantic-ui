using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// OLE drag and drop, the calls and structures files dropped from the file manager arrive through (#1216), in
/// <c>ole2.h</c>'s and <c>objidl.h</c>'s words. Only what the window's drop target calls is here.
/// </summary>
internal static unsafe partial class OleDragDrop
{
    public static readonly Guid IID_IDropTarget = new("00000122-0000-0000-C000-000000000046");

    /// <summary>CF_HDROP: a list of paths, the clipboard format a file manager drags files as.</summary>
    public const ushort CF_HDROP = 15;
    public const uint DVASPECT_CONTENT = 1;
    public const uint TYMED_HGLOBAL = 1;
    public const uint DROPEFFECT_NONE = 0;
    public const uint DROPEFFECT_COPY = 1;

    /// <summary>FORMATETC: which format of a data object is asked for.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FormatEtc
    {
        public ushort Format;
        public IntPtr TargetDevice;
        public uint Aspect;
        public int Index;
        public uint Medium;
    }

    /// <summary>STGMEDIUM, for an HGLOBAL: the medium's kind, the handle, and who releases it.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct StgMedium
    {
        public uint Medium;
        public IntPtr Handle;
        public IntPtr UnknownForRelease;
    }

    /// <summary>POINTL: a point in screen pixels, which a drop target is handed by value.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PointL
    {
        public int X;
        public int Y;
    }

    /// <summary>The format a drop target asks a data object for: CF_HDROP in global memory.</summary>
    public static FormatEtc Files => new()
    {
        Format = CF_HDROP,
        Aspect = DVASPECT_CONTENT,
        Index = -1,
        Medium = TYMED_HGLOBAL,
    };

    [LibraryImport("ole32.dll")]
    public static partial int OleInitialize(IntPtr reserved);

    [LibraryImport("ole32.dll")]
    public static partial int RegisterDragDrop(IntPtr hwnd, IntPtr dropTarget);

    [LibraryImport("ole32.dll")]
    public static partial int RevokeDragDrop(IntPtr hwnd);

    [LibraryImport("ole32.dll")]
    public static partial void ReleaseStgMedium(StgMedium* medium);

    [LibraryImport("shell32.dll", EntryPoint = "DragQueryFileW")]
    public static partial uint DragQueryFile(IntPtr drop, uint index, char* file, uint length);

    // ---- IDataObject (IUnknown 0-2) ----------------------------------------------------------

    public static int GetData(IntPtr data, FormatEtc* format, StgMedium* medium) =>
        ((delegate* unmanaged<IntPtr, FormatEtc*, StgMedium*, int>)Com.Method((void*)data, 3))(data, format, medium);

    public static int QueryGetData(IntPtr data, FormatEtc* format) =>
        ((delegate* unmanaged<IntPtr, FormatEtc*, int>)Com.Method((void*)data, 5))(data, format);

    /// <summary>The paths a data object carries as CF_HDROP, or none.</summary>
    public static IReadOnlyList<string> PathsIn(IntPtr data)
    {
        if (data == IntPtr.Zero) return [];
        var format = Files;
        StgMedium medium;
        if (GetData(data, &format, &medium) < 0) return [];
        try
        {
            if (medium.Medium != TYMED_HGLOBAL || medium.Handle == IntPtr.Zero) return [];
            var count = DragQueryFile(medium.Handle, uint.MaxValue, null, 0);
            var paths = new List<string>((int)count);
            for (uint index = 0; index < count; index++)
            {
                var length = DragQueryFile(medium.Handle, index, null, 0);
                var buffer = new char[length + 1];
                fixed (char* text = buffer)
                {
                    var copied = DragQueryFile(medium.Handle, index, text, length + 1);
                    if (copied > 0) paths.Add(new string(text, 0, (int)copied));
                }
            }
            return paths;
        }
        finally
        {
            ReleaseStgMedium(&medium);
        }
    }

    /// <summary>Whether a data object carries files at all: the only drag a drop target answers.</summary>
    public static bool CarriesFiles(IntPtr data)
    {
        if (data == IntPtr.Zero) return false;
        var format = Files;
        return QueryGetData(data, &format) == 0;
    }
}
