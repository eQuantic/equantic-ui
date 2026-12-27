using System.Runtime.InteropServices;
using eQuantic.UI.Native.Hosting;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The Windows shell, handed a URL: <c>ShellExecuteEx</c> routes it to whatever claims its scheme,
/// and the association API asks without acting.
/// <para>
/// Each call answers with what the shell answered, unchanged. False means the system declined (no
/// app claims the scheme), and inventing an exception for it would turn an ordinary outcome into
/// one every call site has to guard.
/// </para>
/// </summary>
internal sealed unsafe partial class WindowsLinks : SystemLinks
{
    private const uint ASSOCF_IS_PROTOCOL = 0x00001000;
    private const uint ASSOCSTR_COMMAND = 1;
    private const uint ASSOCSTR_APPID = 21;

    [LibraryImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int AssocQueryString(uint flags, uint kind, string association, string? extra,
        char* buffer, uint* size);

    /// <inheritdoc />
    protected override ValueTask<bool> Hand(Uri url) => new(ShellOpen.Execute(url.AbsoluteUri));

    /// <summary>
    /// The QUERY form: what opens this protocol. A desktop program answers with its command, and an
    /// app from the Store, such as Maps for <c>bingmaps</c> or the new Outlook for <c>mailto</c>, has
    /// none and answers with its app id. Either one means something claims the scheme, and nothing
    /// is shown on the screen either way.
    /// </summary>
    protected override bool Claimed(Uri url) => Answers(url.Scheme, ASSOCSTR_COMMAND) || Answers(url.Scheme, ASSOCSTR_APPID);

    private static bool Answers(string scheme, uint kind)
    {
        uint size = 0;
        var probe = AssocQueryString(ASSOCF_IS_PROTOCOL, kind, scheme, "open", null, &size);
        // S_FALSE with a size means "here is how big the answer is": a handler exists.
        return probe is Com.S_OK or 1 && size > 1;
    }
}
