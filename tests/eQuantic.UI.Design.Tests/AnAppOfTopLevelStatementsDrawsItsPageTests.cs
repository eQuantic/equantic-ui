using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A native frame of a page whose project is an app as <c>dotnet new equantic-app</c> writes it: a <c>Program.cs</c> of
/// top-level statements, which C# compiles into a program and refuses to compile into a library. The entry point is the
/// template's own file, read from the repository, so what is drawn beside is what an app has.
/// </summary>
public sealed class AnAppOfTopLevelStatementsDrawsItsPageTests : IDisposable
{
    private readonly ProbeProject _probe = new();

    public void Dispose() => _probe.Dispose();

    private static string TemplatesProgram([CallerFilePath] string sourcePath = "") => File.ReadAllText(Path.Combine(
        Path.GetDirectoryName(sourcePath)!, "..", "..", "src", "eQuantic.UI.Templates", "templates", "equantic-app", "Program.cs"));

    /// <summary>Whether a file of the shared framework is an assembly: on Windows ASP.NET Core's folder holds IIS's native
    /// module too, which a build never hands the compiler.</summary>
    private static bool IsManaged(string path)
    {
        using var file = new PEReader(File.OpenRead(path));
        return file.HasMetadata;
    }

    /// <summary>The project as a build leaves it: the entry point, and beside the reference list what
    /// <c>ImplicitUsings</c> writes for a web project.</summary>
    private DesignSession App(string program)
    {
        File.WriteAllText(Path.Combine(_probe.Directory, "Program.cs"), program);
        var intermediate = Directory.CreateDirectory(Path.Combine(_probe.Directory, "obj", "Debug", "net10.0")).FullName;
        File.WriteAllLines(Path.Combine(intermediate, "Probe.GlobalUsings.g.cs"), new[]
        {
            "System", "System.Collections.Generic", "System.IO", "System.Linq", "System.Threading", "System.Threading.Tasks",
            "Microsoft.AspNetCore.Builder", "Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Http",
            "Microsoft.Extensions.Configuration", "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting",
        }.Select(name => $"global using {name};"));
        var references = Path.Combine(intermediate, "equantic.refs.txt");
        File.WriteAllLines(references, File.ReadAllLines(_probe.RefsFile)
            .Append(typeof(eQuantic.UI.Server.UIOptions).Assembly.Location)
            .Concat(Directory.GetFiles(Path.GetDirectoryName(typeof(WebApplication).Assembly.Location)!, "*.dll").Where(IsManaged))
            .DistinctBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase));

        var session = Sessions.AnyPath();
        session.Initialize(_probe.Directory, references, generatedDir: null);
        return session;
    }

    [Fact]
    public void ThePageOfATemplatesApp_IsDrawn()
    {
        var program = TemplatesProgram();
        program.Should().Contain("WebApplication.CreateBuilder(args)", "the template's entry point is top-level statements");

        var frame = App(program).RenderNative(_probe.Page, ProbeProject.Source, 200, 120, density: null);

        frame.Success.Should().BeTrue(frame.Reason);
        frame.Nodes.Should().Contain(node => node.Name == "Text");
    }

    [Fact]
    public void WhatTheEntryPointsFileDeclares_IsInTheFrame()
    {
        var session = App("""
            WebApplication.CreateBuilder(args).Build().Run();

            public static class Titles { public const string Home = "From Program.cs"; }
            """);

        var frame = session.RenderNative(_probe.Page,
            ProbeProject.Source.Replace("new Text(\"Photon\"", "new Text(Titles.Home"), 200, 120, density: null);

        frame.Success.Should().BeTrue(frame.Reason);
    }
}
