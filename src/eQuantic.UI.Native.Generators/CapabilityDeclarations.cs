using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Native.Generators;

/// <summary>What an app asked of the device, and the sentence it gave for it.</summary>
internal readonly struct CapabilityDeclaration(string? capability, string? reason, Location location)
{
    /// <summary>The capability's name, or null when it is chosen at run time.</summary>
    public string? Capability { get; } = capability;

    /// <summary>The sentence, or null when it is built at run time.</summary>
    public string? Reason { get; } = reason;

    /// <summary>
    /// Why the manifest cannot be written from this, or null when it can: the capability and its sentence are
    /// there, or nobody is ever shown one. A blank sentence is none, as the builder reads it.
    /// </summary>
    public string? Missing =>
        Capability is null ? "The capability asked for here is chosen at run time"
        : Reason is null ? $"The reason for {Capability} is built at run time"
        : string.IsNullOrWhiteSpace(Reason) && !CapabilityDeclarations.AsksNobody(Capability) ? $"The reason for {Capability} is blank"
        : null;

    public Location Location { get; } = location;
}

/// <summary>
/// Reads <c>builder.Capabilities.UseCamera("…")</c> out of the app's own source.
/// <para>
/// A permission has to be declared in a manifest the OS reads at INSTALL time — long before any of
/// this code runs — so something has to know at compile time. Reading the fluent calls is what lets
/// the app say it once, in the same place and the same shape as everything else it configures, and
/// still have the platform files written for it.
/// </para>
/// <para>
/// The price is that the capability and its reason must be constants. That is worth stating plainly
/// rather than working around: what is settled at run time could not reach the manifest at all, so a
/// missing permission would be discovered by a user, on a device, when the camera did not open.
/// </para>
/// </summary>
internal static class CapabilityDeclarations
{
    private const string BuilderType = "eQuantic.UI.Native.Hosting.PhotonCapabilitiesBuilder";

    internal static readonly DiagnosticDescriptor MustBeReadAtBuildTime = new(
        "EQ3003", "A capability and its reason must be constants",
        "{0}, and a permission is written into the app's manifest at BUILD time, with the sentence the "
        + "person reads as they decide — so this one would never reach the device. Use a member of "
        + "DeviceCapability and a sentence, each written there or in a const.",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor NoApiUsesIt = new(
        "EQ3008", "No API uses this capability",
        "No API of the SDK uses {0} yet, and App Review and Google Play both reject an app that asks for a "
        + "permission it does not use. Remove the declaration until the API lands. An app whose own platform "
        + "code uses it states Apple's sentence with builder.Bundle.Key and Android's permission with .NET for "
        + "Android's UsesPermission attribute.",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <summary>
    /// The capabilities the enum names and no contract realizes on any target (#779). Their members stay,
    /// since an enum is append-only (<c>EnumValueAbiTests</c>), and each goes from here with the API that
    /// uses it, which also says what it asks of each platform: <c>PhotoLibraryAdd</c> asked for
    /// <c>WRITE_EXTERNAL_STORAGE</c>, which has no effect from Android 11.
    /// </summary>
    internal static bool HasNoRealization(string capability) =>
        capability is "Microphone" or "PhotoLibraryAdd" or "Contacts" or "Notifications";

    /// <summary>Whether a syntax node is worth looking at — cheap, and runs on every keystroke.</summary>
    internal static bool MightDeclare(SyntaxNode node) =>
        BuilderCall.MethodName(node) is { } name && name.StartsWith("Use", System.StringComparison.Ordinal);

    /// <summary>The declaration a call makes, or null when the call is something else entirely.</summary>
    internal static CapabilityDeclaration? Read(GeneratorSyntaxContext context)
    {
        if (context.SemanticModel.GetOperation(context.Node) is not IInvocationOperation invocation)
            return null;
        if (invocation.TargetMethod.ContainingType?.ToDisplayString() != BuilderType) return null;

        // Every shape reaches here: the named `UseCamera(reason)`, `UseNetworkStatus()`, which has no
        // sentence to give, and the general `Use(DeviceCapability.Camera, reason)`. Each argument is
        // found by its parameter: their order is the caller's, and their number is no shape's own.
        IArgumentOperation? Given(string parameter) =>
            invocation.Arguments.FirstOrDefault(argument => argument.Parameter?.Name == parameter);

        var capability = Given("capability") is { } named ? NameOf(named) : invocation.TargetMethod.Name.Substring(3);
        var reason = Given("reason") is { } said ? said.Value.ConstantValue.Value as string : string.Empty;
        return new CapabilityDeclaration(capability, reason, context.Node.GetLocation());
    }

    /// <summary>
    /// Whether the system grants a capability without a word to anybody, so there is no sentence to give. Whether the
    /// device is online is the one there is: Apple has no key for it, and Android grants it when the app is installed.
    /// The builder says the same (<c>PhotonCapabilitiesBuilder.Use</c>).
    /// </summary>
    internal static bool AsksNobody(string capability) => capability is "NetworkStatus";

    /// <summary>
    /// The enum member a <c>Use(DeviceCapability.X, …)</c> names, there or through a constant of the app's: it is known
    /// by its value, as the compiler folds both. Null when the value is known only at run time.
    /// </summary>
    private static string? NameOf(IArgumentOperation argument) =>
        argument is { Value.ConstantValue: { HasValue: true, Value: { } value }, Parameter.Type: { } type }
            ? type.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(member => value.Equals(member.ConstantValue))?.Name
            : null;

    /// <summary>
    /// The keys an Apple platform reads. The name is not derivable from the capability — Apple's
    /// own spellings are historical (a photo library is "NSPhotoLibraryUsageDescription", adding to
    /// it is a different key entirely) — so they are simply stated.
    /// </summary>
    internal static string? AppleKey(string capability) => capability switch
    {
        "Camera" => "NSCameraUsageDescription",
        "PhotoLibrary" => "NSPhotoLibraryUsageDescription",
        "Location" => "NSLocationWhenInUseUsageDescription",
        "Motion" => "NSMotionUsageDescription",
        "Biometrics" => "NSFaceIDUsageDescription",
        _ => null,
    };

    /// <summary>The permissions Android reads. Some capabilities are several.</summary>
    internal static IEnumerable<string> AndroidPermissions(string capability) => capability switch
    {
        "Camera" => new[] { "android.permission.CAMERA" },
        // Android 13 split the media permissions by type; the old one still covers 12 and below.
        "PhotoLibrary" => new[] { "android.permission.READ_MEDIA_IMAGES" },
        "Location" => new[] { "android.permission.ACCESS_FINE_LOCATION", "android.permission.ACCESS_COARSE_LOCATION" },
        "Motion" => new[] { "android.permission.HIGH_SAMPLING_RATE_SENSORS" },
        "Biometrics" => new[] { "android.permission.USE_BIOMETRIC" },
        "NetworkStatus" => new[] { "android.permission.ACCESS_NETWORK_STATE" },
        _ => Enumerable.Empty<string>(),
    };
}
