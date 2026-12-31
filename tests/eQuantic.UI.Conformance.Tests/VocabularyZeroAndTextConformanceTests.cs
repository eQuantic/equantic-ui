using System.Reflection;
using System.Text;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A vocabulary struct's zero (#2837) and a vocabulary record's text (#2838) are .NET's in the browser. A hand-written
/// twin said neither: <c>default(TypeStyle).Size</c> threw, <c>new Transform2D().ScaleX</c> was 1, and
/// <c>new Point(1, 2.5f)</c> in a string was <c>[object Object]</c>.
/// <para>
/// Both are held over the vocabulary itself, by reflection: a struct added without a <c>$zero()</c>, and a record whose
/// twin writes another text, fail here by name. A type no page holds says so itself, with <c>[ServerOnly]</c>.
/// </para>
/// </summary>
public class VocabularyZeroAndTextConformanceTests
{
    [SkippableTheory]
    // ---- the zero, however a page asks for it (#2837) ----
    [InlineData("return default(Transform2D).ScaleX;")]
    [InlineData("var a = new Transform2D[2]; return a[0].ScaleX;")]
    [InlineData("return new Transform2D().ScaleX;")]
    [InlineData("return new Transform2D().IsIdentity;")]
    [InlineData("return default(SizeValue).Value;")]
    [InlineData("return default(TypeStyle).Size;")]
    [InlineData("return default(ShadowSpec).Blur;")]
    [InlineData("return default(CornerRadii).TopLeft;")]
    [InlineData("return default(FluidSize).Min;")]
    [InlineData("return default(TypeStop).Size;")]
    [InlineData("return (default(TypeScaling) == TypeScaling.Platform) + \"|\" + default(TypeScaling).Growth + \"|\" + (default(TypeScaling).Table is null);")]
    [InlineData("return default(TypeStyle).Scaling == TypeScaling.Platform;")]
    [InlineData("return default(GridTrack).Value;")]
    [InlineData("return default(ColorToken).Light.A;")]
    [InlineData("return default(StatusScale).Good.Light.A;")]
    [InlineData("return default(MotionSpec).DurationMs;")]
    [InlineData("return default(MotionVector).X;")]
    [InlineData("return default(VectorPaint).Kind;")]
    [InlineData("return default(BoxStyle).Opacity is null;")]
    [InlineData("return default(BoxStyle).Border.IsNone + \"|\" + new BoxStyle().Border.IsUniform + \"|\" + default(ThemeBorder).IsNone;")]
    [InlineData("return new Transform2D { TranslateX = 3 }.ToString();")]
    [InlineData("return new Transform2D(3).ToString();")]
    [InlineData("return default(Transform2D) == new Transform2D();")]
    [InlineData("return default(EdgeInsets) == EdgeInsets.Zero;")]
    [InlineData("var a = new Point[2]; return (a[0] == a[1]) + \"|\" + a.Length;")]
    [InlineData("TypeStyle style = default; var bigger = style with { Size = 12 }; return bigger.Size + \"|\" + style.Size;")]
    [InlineData("return new Box().Style.Border.IsNone + \"|\" + (new Box().Style with { Border = new Border(1, new ColorToken(Color.White)) }).Border.Top.Width;")]
    [InlineData("return new DrawingPattern(VectorDrawing.Empty, 1).Height.IsAuto;")]
    [InlineData("return (default(WebContent) == WebContent.Url(\"\")) + \"|\" + (WebContent.Url(\"\") == WebContent.Url(\"\")) + \"|\" + default(WebContent).Value.Length;")]
    // ---- the text (#2838) ----
    [InlineData("return new Point(1, 2.5f).ToString();")]
    [InlineData("return $\"{new Point(1, 2.5f)}\";")]
    [InlineData("object p = new Point(1, 2.5f); return \"\" + p;")]
    [InlineData("return EdgeInsets.All(3).ToString();")]
    [InlineData("return new KeyChord(\"a\").ToString();")]
    [InlineData("return Border.Only(BorderSides.Top | BorderSides.End, 1.5f, new ColorToken(Color.White), BorderLine.Dashed).ToString();")]
    [InlineData("return new ThemeBorder(new ThemeBorderSide(1.5f, ColorRole.OnBase), default, new ThemeBorderSide(2, ColorRole.Border), default).ToString();")]
    [InlineData("return TypeScaling.Platform + \"|\" + TypeScaling.Fixed + \"|\" + TypeScaling.Linear(0.3f) + \"|\" + TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(1.5f, 20, 25));")]
    [InlineData("return new KeyChord(\"a\", KeyModifiers.Command | KeyModifiers.Shift).ToString();")]
    [InlineData("return new CanvasPointer(1, 2, true, KeyModifiers.Shift).ToString();")]
    [InlineData("return new Rect(1, 2, 3, 4).ToString();")]
    [InlineData("return Motion.Press.ToString();")]
    [InlineData("return new ColorToken(Color.White).ToString();")]
    [InlineData("return string.Join(\", \", new[] { new Size(1, 2), new Size(3, 0.1f) });")]
    [InlineData("Point? none = null; Point? some = new Point(1, 2); return $\"[{none}|{some}]\";")]
    [InlineData("Func<string> text = new Size(1, 2).ToString; return text();")]
    [InlineData("return $\"{new Point(1, 2),30}\";")]
    [InlineData("return string.Format(\"{0} at {1}\", \"a\", new Point(1, 2));")]
    [InlineData("return new SortDrop(\"a\", \"b\", \"c\", 2).ToString();")]
    [InlineData("return default(IconGlyph).ToString();")]
    [InlineData("return new ThemeColor { }.ToString() + new TileLength { } + (new WebContent { } == default(WebContent));")]
    [InlineData("return new ServerTopic<Point>(\"room\").ToString() + $\"{new ServerTopic<int>(\"a\")}\";")]
    public void AVocabularyValue_AnswersAsInDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    /// <summary>A vocabulary record inside one of the app's own writes its text there too.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AVocabularyValueInsideARecord_AnswersAsInDotNet(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet("""
            using eQuantic.UI.Primitives;
            public record Pin(string Name, Point At);
            public record struct Edge(Point From, Point To);
            """, typeAnnotations,
            ("a record's member", "return new Pin(\"a\", new Point(1, 2.5f)).ToString();"),
            ("a record's member left at its zero", "return new Pin(\"a\", default).ToString();"),
            ("what the zero holds", "return new Pin(\"a\", default).At.X;"),
            ("the zero of a struct that holds two", "return default(Edge).ToString();"),
            ("one of them set", "return (new Edge { To = new Point(0, 0.1f) }).ToString();"));
    }

    /// <summary>A record's text writes its numbers as the page's culture does, inside another record's text, and inside a format
    /// asked for in the invariant culture too: .NET hands that culture to a value that takes one, which a record is not.</summary>
    [SkippableTheory]
    [InlineData("return new Point(1, 2.5f).ToString();")]
    [InlineData("return new Rect(1, 2.5f, 3, 4).ToString();")]
    [InlineData("return TypeScaling.Linear(0.3f, 1.15f).ToString();")]
    [InlineData("return new MotionReading(new MotionVector(0.5f, 0, 0), default, default).ToString();")]
    [InlineData("return string.Format(System.Globalization.CultureInfo.InvariantCulture, \"{0} {1} {2:0.0}\", new Point(1, 2.5f), 1.5, 2.5);")]
    [InlineData("return string.Create(System.Globalization.CultureInfo.InvariantCulture, $\"{new Point(1, 2.5f)} {1.5}\");")]
    [InlineData("return string.Format(System.Globalization.CultureInfo.InvariantCulture, \"{0} {1}\", (1.5, \"a\"), new KeyValuePair<string, double>(\"b\", 2.5));")]
    public void AVocabularyRecordsText_WritesItsNumbersInTheCulture(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements, "pt-BR");
    }

    [SkippableTheory]
    [MemberData(nameof(Structs))]
    public void AStructsZero_IsDotNets(string type)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            $"return default({type}).ToString() + \"\\n\" + new {type}().ToString() + \"\\n\" + (new {type}[2])[1].ToString();");
    }

    /// <summary>What a struct's text does not tell: a member at null writes nothing, and so does an empty string.</summary>
    [SkippableTheory]
    [MemberData(nameof(StructsThatHoldANull))]
    public void AStructsZero_HoldsNullWhereDotNetsDoes(string type)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var members = Nullables(Vocabulary().Single(held => held.Name == type)).ToList();
        string Of(string value) => string.Join(" + ", members.Select(member => $"\" {member}=\" + ({value}.{member} is null)"));
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            $"var held = new {type}[2]; return {Of($"default({type})")} + {Of($"new {type}()")} + {Of("held[1]")};");
    }

    [SkippableTheory]
    [MemberData(nameof(Records))]
    public void ARecordsText_IsDotNets(string type)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var sample = VocabularySample.Of(Vocabulary().Single(held => held.Name == type));
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            $"var value = {sample}; object held = value; return value.ToString() + \"\\n\" + $\"{{value}}\" + \"\\n\" + held;");
    }

    /// <summary>The text of a record built from what its constructor requires, whose other members are null or their
    /// type's zero.</summary>
    [SkippableTheory]
    [MemberData(nameof(Records))]
    public void ARecordsTextWithItsOptionsLeftOut_IsDotNets(string type)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var sample = VocabularySample.Required(Vocabulary().Single(held => held.Name == type));
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet($"return {sample}.ToString();");
    }

    /// <summary>A module that names a zero nowhere in its C# imports the twin it is built by, each struct's in its own case:
    /// the graph loads the module as a page does, where the rows above are handed every export.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStructsZero_IsImportedWhereNoCSharpNamesItsTwin(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var structs = Vocabulary().Where(type => type.IsValueType).Select(type => type.Name).ToList();
        ModuleGraph.AssertSameAsDotNet($$"""
            using eQuantic.UI.Primitives;
            {{string.Join("\n", structs.Select(type => $"public class Holds{type} {{ public {type} Value; public string Text() => Value.ToString(); }}"))}}
            """, typeAnnotations,
            [.. structs.Select(type => (type, $"return new Holds{type}().Text();"))]);
    }

    /// <summary>The generic records, which the theories above cannot build by their name, each with its text here.</summary>
    [Fact]
    public void EveryGenericRecord_HasItsTextReadHere() =>
        typeof(VisualNode).Assembly.GetExportedTypes().Where(type => type.IsGenericType && (type is { IsValueType: true } || IsRecord(type)) && !StaysOnTheServer(type))
            .Select(type => type.Name).Should().Equal(typeof(ServerTopic<>).Name);

    public static TheoryData<string> Structs() =>
        [.. Vocabulary().Where(type => type.IsValueType).Select(type => type.Name)];

    public static TheoryData<string> StructsThatHoldANull() =>
        [.. Vocabulary().Where(type => type.IsValueType && Nullables(type).Any()).Select(type => type.Name)];

    /// <summary>The members of a type a page reads that may hold null.</summary>
    private static IEnumerable<string> Nullables(Type type) =>
        type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.GetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0
                && !property.IsDefined(typeof(ServerOnlyAttribute), inherit: false)
                && (!property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) is not null))
            .Select(property => property.Name);

    /// <summary>The records whose text a hand-written twin writes: not one eqc writes the twin of, with its text, nor a value
    /// held as plain data, whose text eqc writes where its type says it (<c>VocabularyValueConformanceTests</c>) and nothing
    /// writes where it is held as an <c>object</c> (#2992).</summary>
    public static TheoryData<string> Records() =>
        [.. Vocabulary().Where(type => IsRecord(type)
            && !type.IsDefined(typeof(TwinIsTranspiledAttribute)) && !type.IsDefined(typeof(TwinIsDataAttribute))).Select(type => type.Name)];

    /// <summary>Every value type and every record of the vocabulary a page may name.</summary>
    private static IEnumerable<Type> Vocabulary() =>
        typeof(VisualNode).Assembly.GetExportedTypes()
            .Where(type => (type is { IsValueType: true, IsEnum: false } || IsRecord(type))
                && !type.IsAbstract && !type.IsGenericType && !StaysOnTheServer(type))
            .OrderBy(type => type.Name, StringComparer.Ordinal);

    private static bool IsRecord(Type type) =>
        type.GetMethod("PrintMembers", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(StringBuilder)]) is not null;

    private static bool StaysOnTheServer(Type? type) =>
        type is not null && (type.IsDefined(typeof(ServerOnlyAttribute), inherit: false) || StaysOnTheServer(type.DeclaringType));
}
