using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.Windows;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Every function of Windows the shell declares is one Windows exports, under the name the declaration gives (#2735). A
/// <c>[LibraryImport]</c> looks for that name and no other, where a <c>[DllImport]</c> with Unicode text also tried it with
/// a <c>W</c>, and a name that is wrong is found by nobody until a person opens a file dialog or loses the network.
/// </summary>
[SupportedOSPlatform("windows")]
public class WindowsNativeImportsTests
{
    /// <summary>The passkeys' library grows with Windows, and <c>WindowsPasskeys</c> answers for what an older one lacks.</summary>
    private const string GrowsWithWindows = "webauthn.dll";

    [WindowsFact]
    public void EveryFunctionTheShellDeclares_IsOneWindowsExports()
    {
        const BindingFlags all = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var imports = typeof(Win32).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods(all))
            .Where(method => method.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
            .Select(method => (Method: method, Import: method.GetCustomAttribute<DllImportAttribute>()!))
            .Where(import => import.Import.Value != GrowsWithWindows)
            .ToList();
        imports.Should().HaveCountGreaterThan(100, "the shell declares its whole surface of Windows this way");

        var missing = imports.Where(import => !IsExported(import.Method))
            .Select(import => $"{import.Import.Value} {import.Import.EntryPoint}");

        missing.Should().BeEmpty();
    }

    /// <summary>Whether the runtime binds the declaration, which it does here without calling the function.</summary>
    private static bool IsExported(MethodInfo import)
    {
        try
        {
            Marshal.Prelink(import);
            return true;
        }
        catch (Exception failure) when (failure is EntryPointNotFoundException or DllNotFoundException)
        {
            return false;
        }
    }
}
