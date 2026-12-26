using System.Reflection;
using System.Reflection.Emit;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A transition's channels, duration, delay and curve are its FIRST entry's on a spec of several (#2728), so a realizer
/// reads them only of an entry <see cref="TransitionSpec.MotionOf"/> answered. Every method of the realizers that reads
/// one is listed here, with why what it reads is one entry.
/// </summary>
public class TransitionReadingTests
{
    private static readonly string[] Allowed =
    [
        // Writes an entry's time and curve: every caller hands it one MotionOf answered, or a spec of one entry.
        "TokenCss.Timing",
        // Asks only whether a spec is one entry, which writes what it always wrote.
        "TokenCss.WholeList",
        // Asks only whether a spec is several entries, which says none where all of them snap.
        "TokenCss.SaysNone",
        // Writes the theme's JSON, entry by entry.
        "ThemeBridge.TransitionJson",
        // The clock and its tracks take an entry, asked of BoxMotion.
        "TransitionClock.Resolve",
        // Whether one motion asks for any time at all, of the entry the clock was handed.
        "TransitionClock.IsAtOnce",
        "TransitionState.Resolve",
        "TransitionState.Retarget",
        // Takes a spec of one entry whole, whatever channels it names, as it always did.
        "WebLoweringVisitor.MotionTransition",
    ];

    [Fact]
    public void ARealizer_ReadsAnEntrysValues_OnlyWhereItHoldsOneEntry()
    {
        var readers = new[] { typeof(WebRealizer), typeof(BoxMotion), typeof(PhotonRealizer) }
            .SelectMany(type => Readers(type.Assembly))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        readers.Should().NotBeEmpty("the scan finds the clock's own reads");
        readers.Except(Allowed).Should().BeEmpty("a spec of several answers each channel through MotionOf");
    }

    private static readonly HashSet<string> Members =
        ["get_Channels", "get_DurationMs", "get_DelayMs", "get_Easing", "get_Others"];

    private static readonly OpCode[] OneByte = new OpCode[256];
    private static readonly OpCode[] TwoByte = new OpCode[256];

    static TransitionReadingTests()
    {
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var code = (OpCode)field.GetValue(null)!;
            (code.Size == 1 ? OneByte : TwoByte)[code.Value & 0xFF] = code;
        }
    }

    /// <summary>The methods of <paramref name="assembly"/> whose body calls one of the entry's getters.</summary>
    private static IEnumerable<string> Readers(Assembly assembly)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.DeclaredOnly;
        foreach (var type in assembly.GetTypes())
        {
            foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
            {
                if (method.GetMethodBody()?.GetILAsByteArray() is not { } il) continue;
                if (Calls(method, il).Any(called => called.DeclaringType == typeof(TransitionSpec) && Members.Contains(called.Name)))
                    yield return Owner(method);
            }
        }
    }

    // A lambda or a local function is compiled into a method of its own, named after the one that wrote it.
    private static string Owner(MethodBase method)
    {
        var type = method.DeclaringType!;
        while (type.Name.StartsWith('<') && type.DeclaringType is { } outer) type = outer;
        var name = method.Name.StartsWith('<') ? method.Name[1..method.Name.IndexOf('>')] : method.Name;
        return $"{type.Name}.{name}";
    }

    private static IEnumerable<MethodBase> Calls(MethodBase method, byte[] il)
    {
        var typeArguments = method.DeclaringType!.GetGenericArguments();
        var methodArguments = method is MethodInfo { IsGenericMethod: true } generic ? generic.GetGenericArguments() : null;
        for (var at = 0; at < il.Length;)
        {
            var code = il[at] == 0xFE ? TwoByte[il[at + 1]] : OneByte[il[at]];
            at += code.Size;
            if (code.OperandType == OperandType.InlineMethod)
                yield return method.Module.ResolveMethod(BitConverter.ToInt32(il, at), typeArguments, methodArguments)!;
            at += code.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, at),
                _ => 4,
            };
        }
    }
}
