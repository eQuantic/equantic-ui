using FluentAssertions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>A project for each person who edits: it starts as the one it was forked from stands, keeps to itself what is typed in
/// it, and shares with the others all that nobody changed.</summary>
public class CSharpForkTests
{
    private const string Shapes = "class Circle { public double Radius; }";
    private const string UsesACircle = "class Program { void M(Circle circle) { circle.| } }";
    private const string UsesATypeByName = "class Program { void M() { Tri| } }";

    [Fact]
    public async Task WhatIsTypedInOneFork_IsInNoOther_NorInTheProject()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", Shapes);
        var (one, other) = (project.Fork(), project.Fork());

        await one.File("Program.cs").InvokedAsync("class Triangle; |");

        (await one.File("Other.cs").InvokedAsync(UsesATypeByName)).Labels().Should().Contain("Triangle");
        (await other.File("Program.cs").InvokedAsync(UsesATypeByName)).Labels().Should().NotContain("Triangle");
        (await project.File("Program.cs").InvokedAsync(UsesATypeByName)).Labels().Should().NotContain("Triangle");
        (await other.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Radius");
    }

    [Fact]
    public async Task AFork_IsTheProjectAsItStood()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", Shapes);
        var before = project.Fork();

        project.Add("Shapes.cs", "class Circle { public int Sides; }");
        var after = project.Fork();
        project.Remove("Shapes.cs");

        (await before.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Radius").And.NotContain("Sides");
        (await after.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Sides").And.NotContain("Radius");
        (await project.File("Program.cs").TypedAsync(UsesACircle)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task AFileOfAFork_IsItsOwn_WithTheTextItHad()
    {
        var project = new CSharpProject();
        var shapes = project.Add("Shapes.cs", Shapes);
        var fork = project.Fork();

        var forked = fork.File("Shapes.cs");
        forked.Should().NotBeSameAs(shapes);
        forked.Document.Text.Should().Be(Shapes);
        await forked.InvokedAsync("class Circle { public string Name; | }");

        shapes.Document.Text.Should().Be(Shapes);
        (await project.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Radius").And.NotContain("Name");
        (await fork.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Name").And.NotContain("Radius");
    }

    [Fact]
    public async Task AFileTakenOutOfAFork_StaysInTheProject()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", Shapes);
        var fork = project.Fork();
        await fork.File("Program.cs").TypedAsync(UsesACircle);

        fork.Remove("Shapes.cs").Should().BeTrue();

        (await fork.File("Program.cs").TypedAsync(UsesACircle)).Items.Should().BeEmpty();
        (await project.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Radius");
        (await project.Fork().File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Radius");
    }

    [Fact]
    public async Task AForkOfAFork_StartsAsThatOneStands()
    {
        var project = new CSharpProject(new CSharpProjectSettings { Usings = ["System.Globalization"] });
        var fork = project.Fork();
        fork.Add("Shapes.cs", Shapes);

        var again = fork.Fork();

        (await again.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Radius");
        (await again.File("Program.cs").InvokedAsync("class Program { void M() { Cul| } }")).Labels().Should().Contain("CultureInfo");
        (await project.File("Program.cs").TypedAsync(UsesACircle)).Items.Should().BeEmpty();
    }

    /// <summary>What several people's projects weigh is what each changed: the references are read once, and the files nobody
    /// touched are parsed once.</summary>
    [Fact]
    public async Task Forks_ShareTheReferences_AndTheFilesNobodyChanged()
    {
        var project = new CSharpProject();
        for (var i = 0; i < 20; i++) project.Add($"Type{i}.cs", $"class Type{i} {{ public int Member{i}; }}");
        await project.File("Type0.cs").InvokedAsync("class Type0 { public int Member0; | }");
        // One the project has not read when it is forked.
        project.Add("Late.cs", "class Late;");

        var read = new List<Compilation>();
        for (var i = 0; i < 3; i++) read.Add(await CompiledAsync(project.Fork(), $"class Program{i};"));

        var trees = read.Select(each => each.SyntaxTrees.ToHashSet<object>(ReferenceEqualityComparer.Instance)).ToList();
        trees[0].Intersect(trees[1], ReferenceEqualityComparer.Instance).Intersect(trees[2], ReferenceEqualityComparer.Instance)
            .Should().HaveCount(22, "the twenty-one files and the usings are one tree each");
        read.Select(Framework).Distinct(ReferenceEqualityComparer.Instance).Should().ContainSingle("the references are bound once");
    }

    /// <summary>Forked before anything was read, as the first question to a server that has just started does.</summary>
    [Fact]
    public async Task ForksMadeAtOnce_ShareTheReferencesToo()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", Shapes);
        var forks = Enumerable.Range(0, 4).Select(_ => project.Fork()).ToList();

        var read = await Task.WhenAll(forks.Select((fork, i) => CompiledAsync(fork, $"class Program{i};")));

        read.Select(each => each.References.First()).Distinct(ReferenceEqualityComparer.Instance).Should().ContainSingle();
        read.Select(each => each.GetTypeByMetadataName("Circle")).Should().NotContainNulls();
    }

    private static object Framework(Compilation compilation) => compilation.GetSpecialType(SpecialType.System_String).ContainingAssembly;

    private static async Task<Compilation> CompiledAsync(CSharpProject project, string program)
    {
        var file = project.File("Program.cs");
        file.Document = CodeDocument.FromText(program);
        return (await (await file.ReadAsync(file.Document, default)).Project.GetCompilationAsync())!;
    }
}
