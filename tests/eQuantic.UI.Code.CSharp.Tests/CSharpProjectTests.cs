using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What a project is made of: its files, each as it was last said, and what its settings bring.</summary>
public class CSharpProjectTests
{
    private const string UsesACircle = "class Program { void M(Circle circle) { circle.| } }";

    [Fact]
    public async Task AFile_CompletesTheTypesOfAnother()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", "class Circle { public double Radius; }");

        (await project.File("Program.cs").TypedAsync(UsesACircle)).Labels().Should().Contain("Radius");
    }

    [Fact]
    public async Task AFileEditedInItsOwnEditor_IsReadAsItStands()
    {
        var project = new CSharpProject();
        var shapes = project.Add("Shapes.cs", "class Circle { public double Radius; }");
        var program = project.File("Program.cs");
        await program.TypedAsync(UsesACircle);

        // Asked itself, as the editor it is open in asks it, and set, as an app sets it.
        await shapes.InvokedAsync("class Circle { public double Radius; public string Name; | }");
        (await program.TypedAsync(UsesACircle)).Labels().Should().Contain(["Radius", "Name"]);

        shapes.Document = CodeDocument.FromText("class Circle { public int Sides; }");
        (await program.TypedAsync(UsesACircle)).Labels().Should().Contain("Sides").And.NotContain("Name");
    }

    [Fact]
    public async Task AFileTakenOut_IsGoneForTheOthers_AndStillAnswersItsEditor()
    {
        var project = new CSharpProject();
        var shapes = project.Add("Shapes.cs", "class Circle { public double Radius; }");
        var program = project.File("Program.cs");
        await program.TypedAsync(UsesACircle);

        project.Remove("Shapes.cs").Should().BeTrue();
        project.Remove("Shapes.cs").Should().BeFalse();

        (await program.TypedAsync(UsesACircle)).Items.Should().BeEmpty();
        (await shapes.InvokedAsync("class Circle { public double Radius; double Twice() => Ra| }")).Labels().Should().Contain("Radius");
        (await program.TypedAsync(UsesACircle)).Items.Should().BeEmpty("the question was the closed file's alone");
    }

    [Fact]
    public void AFileNamedTwice_IsOneFile()
    {
        var project = new CSharpProject();

        project.File("Program.cs").Should().BeSameAs(project.File("Program.cs"));
        project.Add("Program.cs", "class Program;").Should().BeSameAs(project.File("Program.cs"));
        project.File("Program.cs").Path.Should().Be("Program.cs");
        project.File("Program.cs").Document.Text.Should().Be("class Program;");
    }

    [Fact]
    public async Task TheSettings_AreWhatTheCodeIsReadWith()
    {
        const string code = """
            class Program
            {
            #if CHOSEN
                void M(eQuantic.UI.Code.CodeDocument document) { document.| }
            #endif
            }
            """;
        var bare = new CSharpProject().File("Program.cs");
        var full = new CSharpProject(new CSharpProjectSettings
        {
            References = [.. CSharpProjectSettings.FrameworkReferences, typeof(CodeDocument).Assembly.Location],
            DefineConstants = ["CHOSEN"],
        }).File("Program.cs");

        (await bare.InvokedAsync(code)).Items.Should().BeEmpty("the member is in no build of that project");
        (await full.InvokedAsync(code)).Labels().Should().Contain("LineCount");
    }

    /// <summary>A text set while a question is being read is in the project for the next one: one read into the question's own copy
    /// alone left the file an edit behind. The files after the one typed in are what the reading takes its time over.</summary>
    [Fact]
    public async Task ATextSetWhileAQuestionIsRead_IsReadByTheNext()
    {
        var project = new CSharpProject();
        var program = project.File("Program.cs");
        for (var i = 0; i < 3000; i++) project.Add($"F{i}.cs", "");
        await program.ReadAsync(program.Document, default);
        for (var round = 0; round < 200; round++)
        {
            var (first, then) = (CodeDocument.FromText($"class A{round};"), CodeDocument.FromText($"class B{round};"));
            program.Document = first;
            var asked = Task.Run(() => program.ReadAsync(first, default));
            Thread.SpinWait(round * 500);
            program.Document = then;
            await asked;

            var read = await program.ReadAsync(then, default);

            (await read.GetTextAsync()).ToString().Should().Be(then.Text, "round {0}", round);
        }
    }

    /// <summary>What a build of a new project defines, and none of it over references that are no .NET.</summary>
    [Theory]
    [InlineData("NET", true)]
    [InlineData("NET10_0", true)]
    [InlineData("NET8_0_OR_GREATER", true)]
    [InlineData("NET10_0_OR_GREATER", true)]
    [InlineData("NETCOREAPP3_1_OR_GREATER", true)]
    [InlineData("DEBUG", true)]
    [InlineData("NET9_0", false)]
    [InlineData("NET11_0_OR_GREATER", false)]
    [InlineData("RELEASE", false)]
    public async Task TheFrameworksSymbols_AreDefined(string symbol, bool defined)
    {
        var code = $"class P\n{{\n#if {symbol}\n    void M(string s) {{ s.| }}\n#endif\n}}";

        (await new CSharpProject().File("P.cs").InvokedAsync(code)).Items.Any().Should().Be(defined);
        FrameworkAssemblies.Symbols([typeof(CodeDocument).Assembly.Location]).Should().BeEmpty();
    }

    [Fact]
    public async Task AReferencesDocumentation_IsTheXmlFileBesideIt()
    {
        var folder = Directory.CreateTempSubdirectory("eq-references-");
        try
        {
            var assembly = Path.Combine(folder.FullName, "eQuantic.UI.Code.dll");
            File.Copy(typeof(CodeDocument).Assembly.Location, assembly);
            File.WriteAllText(Path.ChangeExtension(assembly, ".xml"), """
                <doc><assembly><name>eQuantic.UI.Code</name></assembly><members>
                <member name="P:eQuantic.UI.Code.CodeDocument.LineCount"><summary>Said in the file beside it.</summary></member>
                </members></doc>
                """);
            var file = new CSharpProject(new() { References = [.. CSharpProjectSettings.FrameworkReferences, assembly] }).File("P.cs");
            var list = await file.TypedAsync("class P { void M(eQuantic.UI.Code.CodeDocument document) { document.| } }");

            (await file.ResolveAsync(list.The("LineCount"), default)).Documentation.Should().Be("Said in the file beside it.");
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task TheUsings_AreThoseOfANewProject_AndTheOnesSaid()
    {
        const string word = "class Program { void M() { Li| } }";
        // A name that is not imported is offered too, with its namespace beside it.
        async Task<string?> NamespaceOfAList(CSharpProject project) => (await project.File("P.cs").InvokedAsync(word)).The("List<>").Detail;

        (await NamespaceOfAList(new CSharpProject())).Should().BeNull();
        (await NamespaceOfAList(new CSharpProject(new() { ImplicitUsings = false }))).Should().Be("System.Collections.Generic");
        (await NamespaceOfAList(new CSharpProject(new() { ImplicitUsings = false, Usings = ["System.Collections.Generic"] }))).Should().BeNull();
    }

    [Fact]
    public void ALanguageThatIsNone_IsSaidWhereItWasWritten()
    {
        var making = () => new CSharpProject(new() { LangVersion = "C# 13" });

        making.Should().Throw<ArgumentException>().WithMessage("*'C# 13'*LangVersion*");
    }
}
