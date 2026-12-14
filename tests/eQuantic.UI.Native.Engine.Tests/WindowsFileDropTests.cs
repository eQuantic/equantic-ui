using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.OleDragDrop;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Files reach a Photon window on Windows (#1216): chosen through the open dialog as <see cref="IFilePicker"/>, and
/// dropped from the file manager through OLE. The drop is driven through the real <c>IDropTarget</c> the window
/// registers, with a real data object that carries CF_HDROP, as Explorer's does; only the window around it is
/// left out, since a test cannot drag.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed partial class WindowsFileDropTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("eq-drop-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Write(string name, string content)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllText(path, content);
        return path;
    }

    private sealed class Dialogs(params string[] chosen) : IFileDialogs
    {
        public Task<string?> PickFile(string? title = null, IReadOnlyList<FileFilter>? filters = null, string? startIn = null) =>
            Task.FromResult(chosen.FirstOrDefault());

        public Task<IReadOnlyList<string>> PickFiles(string? title = null, IReadOnlyList<FileFilter>? filters = null,
            string? startIn = null) => Task.FromResult<IReadOnlyList<string>>(chosen);

        public Task<string?> PickFolder(string? title = null, string? startIn = null) => Task.FromResult<string?>(null);

        public Task<string?> PickSavePath(string? suggestedName = null, string? title = null,
            IReadOnlyList<FileFilter>? filters = null, string? startIn = null) => Task.FromResult<string?>(null);
    }

    [WindowsFact]
    public async Task AChosenFile_IsReadWithItsNameTypeAndSize_AndNeverItsPath()
    {
        var path = Write("notes.txt", "hello");
        var picker = new DialogFilePicker(new Dialogs(path), WindowsMimeTypes.Of);

        var file = await picker.PickFileAsync();

        file.Should().NotBeNull();
        file!.Name.Should().Be("notes.txt");
        file.MimeType.Should().Be("text/plain", "Windows types .txt as text/plain, as a browser reports it");
        file.Size.Should().Be(5);
        (await file.ReadAllTextAsync()).Should().Be("hello");
        (await file.ReadAllBytesAsync()).Should().Equal("hello"u8.ToArray());
        file.GetType().GetProperties().Select(property => property.GetValue(file)?.ToString())
            .Should().NotContain(value => value != null && value.Contains(_folder, StringComparison.OrdinalIgnoreCase),
                "a page learns what a file holds, never where it lies");
    }

    [WindowsFact]
    public async Task ACancelledDialog_ChoosesNothing_AndAFolderIsNoFile()
    {
        var none = new DialogFilePicker(new Dialogs(), WindowsMimeTypes.Of);
        (await none.PickFileAsync()).Should().BeNull();
        (await none.PickFilesAsync()).Should().BeEmpty();

        var folder = new DialogFilePicker(new Dialogs(_folder, Write("a.txt", "a")), WindowsMimeTypes.Of);
        (await folder.PickFilesAsync()).Select(file => file.Name).Should().Equal("a.txt");
    }

    [WindowsFact]
    public void AnExtensionWindowsDoesNotType_IsUntyped()
    {
        WindowsMimeTypes.Of(".eq" + Guid.NewGuid().ToString("N")[..8]).Should().BeEmpty();
        WindowsMimeTypes.Of("").Should().BeEmpty();
        new DialogFilePicker(new Dialogs(Write("data.eqzz", "x")), WindowsMimeTypes.Of).Open(Path.Combine(_folder, "data.eqzz"))!
            .MimeType.Should().Be(PickedFile.UnknownMimeType);
    }

    /// <summary>What the host was told, and what it answered.</summary>
    private sealed class Host
    {
        public List<Point> Over { get; } = [];
        public int Left { get; set; }
        public List<(Point At, string[] Files)> Dropped { get; } = [];
        public bool Takes { get; set; } = true;
    }

    private static WindowsFileDrop Target(Host host) => new(
        toWindow: point => new Point(point.X / 2f, point.Y / 2f),
        over: point => { host.Over.Add(point); return host.Takes; },
        left: () => host.Left++,
        drop: (point, files) => { host.Dropped.Add((point, [.. files.Select(file => file.Name)])); return host.Takes; },
        open: path => PathPickedFile.At(path, WindowsMimeTypes.Of(Path.GetExtension(path))),
        changed: () => { });

    [WindowsFact]
    public void FilesDraggedFromTheFileManager_AreDroppedOnTheHost_AtTheirPointInTheWindow()
    {
        var host = new Host();
        var target = Target(host).Interface();
        var data = DataObject(Write("a.txt", "a"), Write("b.csv", "b"));
        try
        {
            Call(target, 3, data, new PointL { X = 20, Y = 40 }).Should().Be(DROPEFFECT_COPY, "the host takes files there");
            Call(target, 4, IntPtr.Zero, new PointL { X = 22, Y = 42 }).Should().Be(DROPEFFECT_COPY);
            Call(target, 6, data, new PointL { X = 24, Y = 44 }).Should().Be(DROPEFFECT_COPY);
        }
        finally
        {
            Marshal.Release(data);
            Marshal.Release(target);
        }

        host.Over.Should().Equal(new Point(10, 20), new Point(11, 21));
        host.Dropped.Should().ContainSingle();
        host.Dropped[0].At.Should().Be(new Point(12, 22));
        host.Dropped[0].Files.Should().Equal("a.txt", "b.csv");
    }

    [WindowsFact]
    public void ADragThatCarriesNoFiles_IsRefused_AndTheHostHearsNothingOfIt()
    {
        var host = new Host();
        var target = Target(host).Interface();
        var data = DataObject();
        try
        {
            Call(target, 3, data, new PointL { X = 20, Y = 40 }).Should().Be(DROPEFFECT_NONE);
            Leave(target);
        }
        finally
        {
            Marshal.Release(data);
            Marshal.Release(target);
        }

        host.Over.Should().BeEmpty();
        host.Left.Should().Be(0);
    }

    [WindowsFact]
    public void ARefusedTarget_ShowsNone_AndADragThatLeaves_IsToldToTheHost()
    {
        var host = new Host { Takes = false };
        var target = Target(host).Interface();
        var data = DataObject(Write("a.txt", "a"));
        try
        {
            Call(target, 3, data, new PointL { X = 20, Y = 40 }).Should().Be(DROPEFFECT_NONE, "the target there refuses files");
            Leave(target);
        }
        finally
        {
            Marshal.Release(data);
            Marshal.Release(target);
        }

        host.Left.Should().Be(1);
    }

    // ---- The data object and the calls, as OLE makes them ----------------------------------------------------

    /// <summary>A shell data object holding <paramref name="paths"/> as CF_HDROP, or nothing.</summary>
    private static unsafe IntPtr DataObject(params string[] paths)
    {
        var iid = new Guid("0000010e-0000-0000-C000-000000000046");   // IID_IDataObject
        Marshal.ThrowExceptionForHR(SHCreateDataObject(IntPtr.Zero, 0, IntPtr.Zero, IntPtr.Zero, &iid, out var data));
        if (paths.Length == 0) return data;

        // DROPFILES, then each path wide and null-terminated, then one more null.
        var list = string.Concat(paths.Select(path => path + '\0')) + '\0';
        var size = 20 + list.Length * sizeof(char);
        var global = GlobalAlloc(0x0042 /* GHND */, (nuint)size);
        var bytes = (byte*)GlobalLock(global);
        *(uint*)bytes = 20;           // pFiles: where the list starts
        *(int*)(bytes + 16) = 1;      // fWide
        fixed (char* text = list) Buffer.MemoryCopy(text, bytes + 20, size - 20, list.Length * sizeof(char));
        GlobalUnlock(global);

        var format = Files;
        var medium = new StgMedium { Medium = TYMED_HGLOBAL, Handle = global };
        Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, FormatEtc*, StgMedium*, int, int>)
            (*(void***)data)[7])(data, &format, &medium, 1 /* the data object owns it */));
        return data;
    }

    private static unsafe uint Call(IntPtr target, int slot, IntPtr data, PointL point)
    {
        uint effect = DROPEFFECT_COPY;
        var method = (*(void***)target)[slot];
        var hr = slot == 4
            ? ((delegate* unmanaged<IntPtr, uint, PointL, uint*, int>)method)(target, 0, point, &effect)
            : ((delegate* unmanaged<IntPtr, IntPtr, uint, PointL, uint*, int>)method)(target, data, 0, point, &effect);
        hr.Should().Be(0);
        return effect;
    }

    private static unsafe void Leave(IntPtr target) =>
        ((delegate* unmanaged<IntPtr, int>)(*(void***)target)[5])(target).Should().Be(0);

    [LibraryImport("shell32.dll")]
    private static unsafe partial int SHCreateDataObject(IntPtr folder, uint count, IntPtr children, IntPtr inner, Guid* iid,
        out IntPtr data);

    [LibraryImport("kernel32.dll")]
    private static partial IntPtr GlobalAlloc(uint flags, nuint bytes);

    [LibraryImport("kernel32.dll")]
    private static unsafe partial void* GlobalLock(IntPtr memory);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalUnlock(IntPtr memory);
}
