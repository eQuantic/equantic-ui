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

        (await new CSharpProject().File("P.cs").InvokedAsync(word)).Labels().Should().Contain("List<>");
        (await new CSharpProject(new() { ImplicitUsings = false }).File("P.cs").InvokedAsync(word)).Labels().Should().NotContain("List<>");
        (await new CSharpProject(new() { ImplicitUsings = false, Usings = ["System.Collections.Generic"] }).File("P.cs").InvokedAsync(word))
            .Labels().Should().Contain("List<>");
    }

    [Fact]
    public void ALanguageThatIsNone_IsSaidWhereItWasWritten()
    {
        var making = () => new CSharpProject(new() { LangVersion = "C# 13" });

        making.Should().Throw<ArgumentException>().WithMessage("*'C# 13'*LangVersion*");
    }
}
