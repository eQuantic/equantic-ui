namespace eQuantic.UI;

/// <summary>
/// The assemblies whose types the runtime provides: the visual vocabulary, the three engines, the component library,
/// the charts and the spreadsheet family.
/// <para>
/// eqc reads each of them as an assembly, where a private or an internal member is not read, and every other type of an
/// app from its source. The server names a value it sends by the members eqc found (<c>HydrationContract</c>), so both
/// ask the one list.
/// </para>
/// </summary>
internal static class RuntimeAssemblyNames
{
    public static readonly string[] All =
        ["eQuantic.UI.Primitives", "eQuantic.UI.Code", "eQuantic.UI.Sheet", "eQuantic.UI.Masking", "eQuantic.UI.Components",
            "eQuantic.UI.Charts", "eQuantic.UI.Spreadsheets"];
}
