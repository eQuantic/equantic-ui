using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>Where the service says a name is written, typed, implemented and used.</summary>
public class CSharpPlacesTests
{
    private const string Shapes = """
        public interface IShape { double Area(); }
        public partial class Circle : IShape
        {
            public virtual double Area() => 1;
            partial void Half();
        }
        public class Ring : Circle { public override double Area() => 2; }
        public partial class Circle { partial void Half() { Area(); } }
        public abstract class Base { public abstract void Draw(); }
        public class Drawn : Base { public override void Draw() { } }
        public static class More { public static int Twice(this Circle circle) => 2; }
        public record Point(int X);
        """;

    /// <summary>Each place as its file, its line and the text there.</summary>
    private static async Task<IEnumerable<string>> AtAsync(string marked, Func<CSharpFile, CodeDocument, CodePosition, Task<IReadOnlyList<CodeLocation>>> ask)
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", Shapes);
        var (document, caret) = Asked.At(marked);
        var found = await ask(project.File("Program.cs"), document, caret);
        return found.Select(place => $"{place.Document ?? "here"}:{place.Range.Start.Line}:{(place.Document is null ? document : CodeDocument.FromText(Shapes)).TextIn(place.Range)}");
    }

    private static Task<IEnumerable<string>> DefinitionsAsync(string marked, CodeDefinitionKind kind = CodeDefinitionKind.Definition) =>
        AtAsync(marked, (file, document, caret) => file.DefinitionsAsync(document, caret, kind, default));

    private static Task<IEnumerable<string>> ReferencesAsync(string marked) =>
        AtAsync(marked, (file, document, caret) => file.ReferencesAsync(document, caret, default));

    [Theory]
    [InlineData("class P { void M(Ring r) { r.Ar|ea(); } }", "Shapes.cs:6:Area")]
    [InlineData("class P { void M(IShape s) { s.Area|(); } }", "Shapes.cs:0:Area")]
    [InlineData("class P { void M(Circle c) { c.Tw|ice(); } }", "Shapes.cs:10:Twice")]
    [InlineData("class P { void M(Point p) { var x = p.|X; } }", "Shapes.cs:11:X")]
    [InlineData("class P { void M(int a) { } void M(string a) { }\nvoid N() { M|(\"\"); } }", "here:0:M")]
    [InlineData("class P { int a;\nvoid M() { { int b = a; }\n{ string b = \"\"; b|.ToString(); } } }", "here:2:b")]
    [InlineData("using Round = Circle;\nclass P { Rou|nd A; }", "Shapes.cs:1:Circle", "Shapes.cs:7:Circle")]
    [InlineData("class P { void M() { Cir|cle c; } }", "Shapes.cs:1:Circle", "Shapes.cs:7:Circle")]
    [InlineData("public partial class Circle { void Whole() { Ha|lf(); } }", "Shapes.cs:4:Half", "Shapes.cs:7:Half")]
    [InlineData("partial class P { partial int A { get; }\npartial int A => 1;\nint B => |A; }", "here:0:A", "here:1:A")]
    [InlineData("partial class P<T> { partial void N(); }\npartial class P<T> { partial void N() { } void M(P<int> p) { p.N|(); } }", "here:0:N", "here:1:N")]
    [InlineData("partial class P { partial void N<T>(T a); }\npartial class P { partial void N<T>(T a) { } void M() { N|(1); } }", "here:0:N", "here:1:N")]
    [InlineData("partial class P<T> { partial int A { get; } }\npartial class P<T> { partial int A => 1; int B(P<int> p) => p.A|; }", "here:0:A", "here:1:A")]
    [InlineData("class P { void M(string s) { s.Len|gth; } }")]
    [InlineData("class P { // Cir|cle\n}")]
    public async Task AName_LeadsToWhereItIsWritten(string code, params string[] places) => (await DefinitionsAsync(code)).Should().Equal(places);

    /// <summary>Where a double click on a name leaves the caret, whatever stands after it with no space between.</summary>
    [Theory]
    [InlineData("i|++")]
    [InlineData("i|+1")]
    [InlineData("i|*2")]
    [InlineData("i|==1")]
    [InlineData("i|<1")]
    [InlineData("i|=1")]
    [InlineData("M(i|)")]
    [InlineData("new int[]{i|}")]
    [InlineData("(int[])[i|]")]
    [InlineData("(int[])[..i|]")]
    [InlineData("this[i|]")]
    [InlineData("new List<int>()[i|]")]
    public async Task ACaretRightAfterAName_IsOnIt(string value)
    {
        var code = $"class P {{ int this[int a] => a; object M(int i)\n=> {value};\n}}";

        (await DefinitionsAsync(code)).Should().Equal("here:0:i");
        (await ReferencesAsync(code)).Should().BeEquivalentTo("here:0:i", "here:1:i");
    }

    [Fact]
    public async Task ACaretRightAfterAName_IsNotOnTheOperatorOfItsType() =>
        (await DefinitionsAsync("class P { public static P operator -(P a, P b) => a;\nP M(P i) => i|-i; }")).Should().Equal("here:1:i");

    /// <summary>A name alone in a tuple or an anonymous object names an element there too, and it is what it reads that a person
    /// asks for.</summary>
    [Theory]
    [InlineData("var b = (i|, 1);", "here:0:i")]
    [InlineData("var b = (1, |i);", "here:0:i")]
    [InlineData("var b = new { i| };", "here:0:i")]
    [InlineData("(i|, _j) = (_j, i);", "here:0:i")]
    [InlineData("var b = (i, _j|);", "here:0:_j")]
    [InlineData("var b = (p.X|, 1);", "Shapes.cs:11:X")]
    [InlineData("var b = new { p.|X };", "Shapes.cs:11:X")]
    [InlineData("var b = (p?.X|, 1);", "Shapes.cs:11:X")]
    [InlineData("var b = (i: 1, 2).i|;", "here:1:i")]
    [InlineData("var b = (i, 2).i|;", "here:1:i")]
    public async Task ANameAloneInATuple_LeadsToWhatItReads(string statement, string place) =>
        (await DefinitionsAsync($"class P {{ int _j; void M(int i, Point p)\n{{ {statement} }} }}")).Should().Equal(place);

    [Fact]
    public async Task TheReferencesOfANameAloneInATuple_AreThoseOfWhatItReads()
    {
        (await ReferencesAsync("class P { int M(int i, int j)\n{ (i|, j) = (j, i);\nreturn i; } }")).Should().BeEquivalentTo("here:0:i", "here:1:i", "here:1:i", "here:2:i");
        (await ReferencesAsync("class P { int M(int i)\n{ var b = new { i };\nreturn i|; } }")).Should().BeEquivalentTo("here:0:i", "here:1:i", "here:2:i");
    }

    [Theory]
    [InlineData("class P { void M(Ring r) { var x| = r; } }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(Ring r) => (r|, 1); }", "Shapes.cs:6:Ring")]
    [InlineData("class P { Task<List<Ring[]>> A|; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { void M(Circle c) { c.Area|(); } }")]
    [InlineData("class P { P Next() => this;\nvoid M() { Next|(); } }", "here:0:P")]
    [InlineData("class P { (Ring, Point) A|; }", "Shapes.cs:6:Ring", "Shapes.cs:11:Point")]
    [InlineData("class P { object M(Ring[] a) => from b in a where b|.Area() > 1 select b; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(Ring[] a) => from b| in a select 1; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(int[] a, Ring[] b) => from c in a let d| = b[c] select 1; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(int[] a, Ring[] b) => from c in a join d| in b on c equals d.GetHashCode() into e select 1; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(int[] a, Ring[] b) => from c in a join d in b on c equals d.GetHashCode() into e| select 1; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(Point[] a, Ring[] b) => from c in a select from c| in b select 1; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(Ring[] a) => from b| in a group b by 1 into b select 1; }", "Shapes.cs:6:Ring")]
    [InlineData("class P { object M(Ring[] a) => from b in a group \"\" by 1 into b| select 1; }")]
    public async Task ItsType_IsTheOneOfItsValue(string code, params string[] places) =>
        (await DefinitionsAsync(code, CodeDefinitionKind.TypeDefinition)).Should().Equal(places);

    [Theory]
    [InlineData("class P { void M(IShape s) { s.Area|(); } }", "Shapes.cs:3:Area", "Shapes.cs:6:Area")]
    [InlineData("class P { void M(Circle c) { c.Area|(); } }", "Shapes.cs:3:Area", "Shapes.cs:6:Area")]
    [InlineData("class P { void M(Base b) { b.Draw|(); } }", "Shapes.cs:9:Draw")]
    [InlineData("class P { ISh|ape A; }", "Shapes.cs:1:Circle", "Shapes.cs:7:Circle", "Shapes.cs:6:Ring")]
    [InlineData("class P { Cir|cle A; }", "Shapes.cs:1:Circle", "Shapes.cs:7:Circle", "Shapes.cs:6:Ring")]
    [InlineData("class P { void N() { }\nvoid M() { N|(); } }", "here:0:N")]
    public async Task WhatRuns_IsWhatImplementsIt(string code, params string[] places) =>
        (await DefinitionsAsync(code, CodeDefinitionKind.Implementation)).Should().BeEquivalentTo(places);

    [Fact]
    public async Task CSharp_DeclaresNothingApartFromItsDefinition() =>
        (await DefinitionsAsync("class P { void M(Circle c) { c.Area|(); } }", CodeDefinitionKind.Declaration)).Should().BeEmpty();

    [Theory]
    // Both parts of the method, and the call from the other file.
    [InlineData("class P { void M(Circle c) { c.Area|(); } }", "Shapes.cs:0:Area", "Shapes.cs:3:Area", "Shapes.cs:6:Area", "Shapes.cs:7:Area", "here:0:Area")]
    [InlineData("class P { void M(int a) { M(1); } void M(string a) { M|(\"\"); } }", "here:0:M", "here:0:M")]
    [InlineData("class P { void M() { { int a = 1; a++; }\n{ int a| = 2; a--; } } }", "here:1:a", "here:1:a")]
    [InlineData("class P { void M(Point p) { var x = p.X|; } }", "Shapes.cs:11:X", "here:0:X")]
    [InlineData("class P { P() { } static P Of() => n|ew(); }", "here:0:P", "here:0:new")]
    [InlineData("class P { void M(string s) { s.Len|gth; } }", "here:0:Length")]
    [InlineData("class P { int A| { get; set; }\nvoid M() { A = 1; } }", "here:0:A", "here:1:A")]
    [InlineData("class P { int A => 1 + 1;\nint B => A|; }", "here:0:A", "here:1:A")]
    [InlineData("class P { int _a; int this|[int a] { get => _a; set => _a = value; } }", "here:0:this")]
    [InlineData("class P { event Action A| { add { } remove { } }\nvoid M() { A += null; } }", "here:0:A", "here:1:A")]
    [InlineData("class P { using Sys|tem; }")]
    [InlineData("class P { // Cir|cle\n}")]
    public async Task ItsReferences_AreThoseOfTheProject_ItsDeclarationAmongThem(string code, params string[] places) =>
        (await ReferencesAsync(code)).Should().BeEquivalentTo(places);

    /// <summary>A file the project writes itself is in no editor: the usings of a new project.</summary>
    [Fact]
    public async Task WhatNoFileOfTheAppHolds_IsNoPlace() =>
        (await ReferencesAsync("using Sys|tem;\nclass P { System.Int32 A; }")).Should().BeEquivalentTo("here:0:System", "here:1:System");

    /// <summary>A place kept from before an edit may be past what the text holds now, and is the end of its line, as an editor's own
    /// is.</summary>
    [Theory]
    [InlineData(1, 99)]
    [InlineData(9, 99)]
    public async Task APlacePastTheEnd_IsTheEnd(int line, int column)
    {
        var file = new CSharpProject().Add("P.cs", "");
        var (document, at) = (CodeDocument.FromText("class Q { }\nclass P : Q"), new CodePosition(line, column));

        (await file.DefinitionsAsync(document, at, CodeDefinitionKind.Definition, default)).Should().ContainSingle().Which.Range.Start.Should().Be(new CodePosition(0, 6));
        (await file.ReferencesAsync(document, at, default)).Should().HaveCount(2);
        (await file.HoverAsync(document, at, default))!.Signature.Should().Be("class Q");
        (await file.SignatureHelpAsync(document, at, new CodeSignatureContext(CodeSignatureTrigger.Invoked), default)).Should().BeNull();
    }

    /// <summary>Roslyn ends a line where a text holds a U+2028, and an editor does not.</summary>
    [Fact]
    public async Task ALineIsTheEditors()
    {
        var text = "class P { string A = @\"\u2028\"; int B; int C => B; }\nclass Q { P A| ; }";

        (await DefinitionsAsync(text, CodeDefinitionKind.TypeDefinition)).Should().Equal("here:0:P");
        (await DefinitionsAsync("class P { string A = @\"\u2028\"; int B; int C => B|; }")).Should().Equal("here:0:B");
    }
}
