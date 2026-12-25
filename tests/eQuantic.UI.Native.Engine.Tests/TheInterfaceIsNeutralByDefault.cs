using System.Globalization;
using System.Runtime.CompilerServices;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The suite runs with the interface's neutral language, English, unless a case names another, whatever the machine's is and
/// from before its first test: a formula is shown by its functions' names in that language (#2213), so a machine set to
/// Portuguese read <c>=SOMA(1;2)</c> where a case expects <c>=SUM(1;2)</c>. Numbers and dates keep the machine's culture, as
/// they had it.
/// </summary>
internal static class TheInterfaceIsNeutralByDefault
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
    }
}
