using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// Every operator of LINQ's that takes a comparer reads the one it is handed, or refuses it (#3282): <c>Contains</c> left it out, and
/// answered by the element type's own equality with nothing said. The overloads are read from the .NET the tests run on, so one the
/// next .NET brings is asked too.
/// </summary>
public class LinqComparerOverloadsTests
{
    // A comparer the app writes, whose answer is not the element type's own.
    private const string Comparer = "new Loose()";

    public static TheoryData<string> Overloads()
    {
        var data = new TheoryData<string>();
        foreach (var method in Compared()) data.Add(Signature(method));
        return data;
    }

    [Theory]
    [MemberData(nameof(Overloads))]
    public void AnOperatorHandedAComparer_ReadsItOrRefusesIt(string signature)
    {
        var method = Compared().Single(one => Signature(one) == signature);
        foreach (var call in new[] { Extension(method), Static(method) })
        {
            var (js, diagnostics) = (TestHelper.ConvertCodeBlock(call), TestHelper.DiagnosticsForBlock(call));
            var refusals = diagnostics.Where(diagnostic => diagnostic.Severity == ConversionSeverity.Error).ToList();
            // EQ1004 is any construct with no translation, so it answers where it names the comparer or the form alone.
            refusals.Where(refusal => refusal.Code is not ("EQ2004" or "EQ2007")
                    && !(refusal.Code == "EQ1004" && (refusal.Message.Contains("in its static form") || refusal.Message.Contains("with a comparer"))))
                .Should().BeEmpty($"'{call}' is refused for the comparer or for its form, and for nothing else");
            (refusals.Count > 0 || js.Contains("new Loose()")).Should().BeTrue($"'{call}' leaves its comparer out: {js}");
        }
    }

    [Fact]
    public void TheWalk_ReadsTheOverloads() =>
        Overloads().Count.Should().BeGreaterThan(40, "it reads .NET's own operators, and an empty walk would hold nothing");

    // An array's own, which C# binds to the ones spans have, are asked too where every argument has a text to be written as.
    private static IEnumerable<MethodInfo> Compared() => typeof(Enumerable).GetMethods(BindingFlags.Public | BindingFlags.Static)
        .Concat(typeof(MemoryExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.GetParameters().All(parameter => parameter.ParameterType.IsGenericParameter && method.GetGenericArguments().Length == 1
                || IsComparer(parameter.ParameterType) || IsSpan(parameter.ParameterType))))
        .Where(method => method.GetParameters().Any(parameter => IsComparer(parameter.ParameterType)));

    private static bool IsSpan(Type type) => type.IsGenericType
        && (type.GetGenericTypeDefinition() == typeof(ReadOnlySpan<>) || type.GetGenericTypeDefinition() == typeof(Span<>));

    private static bool IsComparer(Type type) => type.IsGenericType
        && (type.GetGenericTypeDefinition() == typeof(IEqualityComparer<>) || type.GetGenericTypeDefinition() == typeof(IComparer<>));

    private static string Extension(MethodInfo method) => Statement(method,
        $"{Argument(method.GetParameters()[0].ParameterType)}.{method.Name}({string.Join(", ", method.GetParameters().Skip(1).Select(parameter => Argument(parameter.ParameterType)))})");

    private static string Static(MethodInfo method) => Statement(method,
        $"{method.DeclaringType!.Name}.{method.Name}({string.Join(", ", method.GetParameters().Select(parameter => Argument(parameter.ParameterType)))})");

    private static string Statement(MethodInfo method, string call) => method.ReturnType == typeof(void) ? $"{call};" : $"var answer = {call};";

    /// <summary>An argument of a parameter, every type of the operator's being a text.</summary>
    private static string Argument(Type type)
    {
        if (type.IsGenericParameter) return "\"a\"";
        if (IsComparer(type)) return Comparer;
        if (IsSpan(type)) return "new[] { \"a\" }";
        if (type.IsGenericType && type.Name.StartsWith("Func`", StringComparison.Ordinal))
        {
            var taken = type.GetGenericArguments()[..^1];
            var names = Enumerable.Range(0, taken.Length).Select(at => $"p{at}").ToList();
            // What it answers is a text: the parameter that is one, whichever it is.
            var text = Array.FindIndex(taken, one => one.IsGenericParameter);
            return $"({string.Join(", ", names)}) => {names[text]}";
        }

        var element = type.GetGenericArguments()[0];
        var texts = element.IsGenericParameter ? "list1"
            : element.Name.StartsWith("KeyValuePair", StringComparison.Ordinal) ? "list1.Select(w => new KeyValuePair<string, string>(w, w))"
            : "list1.Select(w => (w, w))";
        return type.Name.StartsWith("IOrdered", StringComparison.Ordinal) ? $"{texts}.Order()" : texts;
    }

    private static string Signature(MethodInfo method) => $"{method.Name}({string.Join(", ", method.GetParameters().Select(parameter => Named(parameter.ParameterType)))})";

    private static string Named(Type type) => type.IsGenericType
        ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(Named))}>"
        : type.Name;
}
