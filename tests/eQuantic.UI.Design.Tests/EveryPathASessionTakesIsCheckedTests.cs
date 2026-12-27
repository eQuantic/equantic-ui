using System.Reflection;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// Every path a public method of <see cref="DesignSession"/> takes is checked against the roots (#2587), read from the
/// class itself: a method added with a path nobody checks, or a new text parameter nobody said is not one, fails here.
/// </summary>
public sealed class EveryPathASessionTakesIsCheckedTests : IDisposable
{
    private static readonly string[] Paths =
        ["path", "origin", "target", "projectDir", "refsFile", "generatedDir", "runtimeModules"];

    // Text the engine never opens as a file: the buffer itself, C# to write, and names.
    private static readonly string[] NotPaths = ["text", "property", "value", "list", "snippet", "density"];

    private readonly ProbeProject _probe = new();

    public void Dispose() => _probe.Dispose();

    private static IEnumerable<MethodInfo> Methods() =>
        typeof(DesignSession).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            // Allows is the question itself: it answers for a path outside the roots, and refuses nothing.
            .Where(method => !method.IsSpecialName && method.Name != nameof(DesignSession.Allows));

    public static TheoryData<string, string> Taken()
    {
        var data = new TheoryData<string, string>();
        foreach (var method in Methods())
            foreach (var parameter in method.GetParameters().Where(parameter => Paths.Contains(parameter.Name)))
                data.Add(method.Name, parameter.Name!);
        return data;
    }

    [Theory]
    [MemberData(nameof(Taken))]
    public void APathOutsideTheRoots_IsRefused_NamingItsParameter(string method, string outside)
    {
        var session = new DesignSession(Options.Create(new DesignEngineOptions { Roots = { _probe.Directory } }));
        session.Initialize(_probe.Directory, _probe.RefsFile, generatedDir: null);
        var elsewhere = Path.Combine(Path.GetTempPath(), "eq-elsewhere-" + Guid.NewGuid().ToString("N"), "Secret.cs");
        var origin = _probe.OriginOf("new Text(\"Photon\", TypeRole.Heading, context.Theme.TextPrimary)");

        var info = Methods().Single(candidate => candidate.Name == method);
        var arguments = info.GetParameters().Select(parameter =>
        {
            var given = parameter.Name == outside;
            return parameter.Name switch
            {
                "path" => given ? elsewhere : _probe.Page,
                "origin" or "target" => given ? $"{elsewhere}|0:0|0:1" : origin,
                "projectDir" => given ? elsewhere : _probe.Directory,
                "refsFile" => given ? elsewhere : _probe.RefsFile,
                "generatedDir" or "runtimeModules" => given ? elsewhere : null,
                "text" => ProbeProject.Source,
                _ => parameter.ParameterType == typeof(int) ? 0 : parameter.ParameterType == typeof(string) ? "x" : (object?)null,
            };
        }).ToArray();

        var call = () => info.Invoke(session, BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);

        call.Should().Throw<InvalidOperationException>().Which.Message
            .Should().Contain($"'{outside}'").And.Contain("outside the directories");
    }

    [Fact]
    public void EveryTextParameter_IsAPathTheSessionChecks_OrSaysItIsNone()
    {
        var parameters = Methods().SelectMany(method => method.GetParameters())
            .Where(parameter => parameter.ParameterType == typeof(string)).Select(parameter => parameter.Name).Distinct().ToList();

        parameters.Should().Contain(Paths, "the paths this test asks about are the ones the session takes");
        parameters.Should().OnlyContain(name => Paths.Contains(name) || NotPaths.Contains(name),
            "a new text parameter is a path the theory above asks about, or is listed as none");
    }
}
