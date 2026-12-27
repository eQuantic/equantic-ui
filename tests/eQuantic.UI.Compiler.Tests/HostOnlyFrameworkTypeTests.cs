using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A FRAMEWORK type marked <c>[ServerOnly]</c> must not be reachable from a component.
///
/// <para>
/// eqc routes the whole <c>eQuantic.UI.Primitives</c> namespace to <c>@equantic/runtime</c> without
/// an attribute on every type — that is what lets the shared vocabulary work. The cost is that the
/// routing is a NAMESPACE test, so it also routed the two types the runtime deliberately exports no
/// twin for. A component naming one compiled, emitted, and died at hydration on "does not provide
/// an export named", while SSR kept answering 200 with correct markup: everything looks right until
/// the screen is blank. <c>RouteValues</c> shipped exactly that way.
/// </para>
///
/// <para>
/// The attribute was INERT on a framework type until now — it declared host-only and nothing
/// enforced it. That is worse than saying nothing: a promise to catch something for you is one you
/// stop checking by hand. This is the test that makes the sentence true.
/// </para>
/// </summary>
public class HostOnlyFrameworkTypeTests
{
    /// <summary>
    /// A REAL compilation, referencing the real Primitives assembly. A minimal model is not enough
    /// and quietly answers the wrong question: with no reference the symbol does not bind, the
    /// converter takes its honest snippet-mode path, and the test passes while proving nothing. It
    /// did exactly that on the first attempt here.
    /// </summary>
    private static IReadOnlyList<ConversionDiagnostic> Diagnostics(string statement)
    {
        var tree = CSharpSyntaxTree.ParseText($$"""
            using System;
            using eQuantic.UI.Primitives;
            using static eQuantic.UI.Primitives.FaceName;

            public class Probe
            {
                public void Method()
                {
                    {{statement}}
                }
            }
            """);

        // TPA carries this test host's project references, Primitives included (measured), so the
        // repo's other harnesses get away with TPA alone. Named EXPLICITLY here anyway: the whole
        // point of this suite is that it must not quietly go back to measuring snippet mode, and
        // that should not rest on how a host happens to compose its trusted list.
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(
                typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));

        var compilation = CSharpCompilation.Create("HostOnlyProbe", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        // The reference has to actually be there, or this measures snippet mode again.
        compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.FaceResolution")
            .Should().NotBeNull("the probe must compile against the real Primitives assembly");

        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));

        var body = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
            .First(method => method.Identifier.Text == "Method").Body!;
        converter.Convert(body.Statements.First());

        return converter.Diagnostics.ToList();
    }

    [Fact]
    public void AComponentTouchingTheFaceTally_IsStoppedAtCompileTime()
    {
        var reported = Diagnostics("FaceResolution.Missing(\"Ghost Sans\");")
            .Should().ContainSingle().Subject;

        reported.Code.Should().Be("EQ2010");
        reported.Message.Should().Contain("HOST ONLY", "the reader is told WHY, not just no");
        reported.Message.Should().Contain("hydration",
            "and where it would otherwise have failed, which is the part that costs an afternoon");
        reported.Message.Should().NotContain("add a strategy for it",
            "that remedy is for a type nobody decided about; this one was decided");
    }

    /// <summary>The boundary is a tree's own since #1452, so a client reaches its tally through an
    /// instance: the call and the read are refused all the same.</summary>
    [Theory]
    [InlineData("new ComponentBoundary().ClearContained();")]
    [InlineData("var contained = new ComponentBoundary().Contained;")]
    public void TheBoundaryTally_IsFencedTheSameWay(string statement)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010");
    }

    /// <summary>
    /// A READ, not a call — and the case this suite originally had and then lost. The first version
    /// of this test named <c>ComponentBoundary.Contained</c>, went red, and was changed to a method
    /// so it would pass: the test was fitted to the implementation instead of the implementation to
    /// the contract, and the property path stayed open. A fence that guards calls and not reads
    /// reads as protection while being none.
    /// </summary>
    [Theory]
    [InlineData("var seen = FaceResolution.Unresolved;")]
    public void AStaticPropertyRead_IsNamingItJustAsMuch(string statement)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010");
    }

    /// <summary>
    /// The MEMBER-level fence. <c>FaceName</c> itself crosses — the runtime exports it, and
    /// <c>IsWellFormed</c> is the rule both sides hold — while <c>Usable</c> writes the host's tally
    /// and does not. A type-only check accepts the containing type as provided and waves the member
    /// through, emitting a `faceName.usable` the runtime has never heard of.
    /// </summary>
    [Fact]
    public void AHostOnlyMEMBER_OnATypeThatCrosses_IsFencedByItself()
    {
        Diagnostics("var face = FaceName.Usable(\"IBM Plex Sans\");")
            .Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("HOST ONLY"));
    }

    [Fact]
    public void AndTheMemberBesideIt_StillCrosses()
    {
        Diagnostics("var ok = FaceName.IsWellFormed(\"IBM Plex Sans\");")
            .Should().BeEmpty("the rule is exactly what both sides are supposed to share");
    }

    /// <summary>
    /// The two branches that RETURN a name without going through the qualified path. Counting the
    /// ways a symbol can be named is the whole difficulty of this fence: each branch returns early
    /// on its own, so each has to be told, and a fence that guards three of four reads as protection
    /// for all four.
    /// </summary>
    [Theory]
    // `using static …FaceName;` — the call is unqualified and the declaring type never appears.
    [InlineData("var face = Usable(\"IBM Plex Sans\");")]
    // A method GROUP: named, not called, and emitted exactly the same way.
    [InlineData("Func<string, string> f = Usable;")]
    public void EveryWayOfNamingIt_IsTheSameNaming(string statement)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010");
    }

    [Fact]
    public void AnUnqualifiedCallToTheMemberThatCrosses_IsStillFine()
    {
        Diagnostics("var ok = IsWellFormed(\"IBM Plex Sans\");")
            .Should().BeEmpty("the fence is per symbol, not per import");
    }

    /// <summary>
    /// CONSTRUCTION, which the fence did not count. `Matrix2D.Identity` — a static read — was
    /// stopped, and `new Matrix2D(...)` two lines above it was not: it compiled, emitted an import
    /// of a name the runtime ships no export for, and took the page down at hydration. Measured on
    /// a real page before this branch existed.
    /// </summary>
    [Theory]
    [InlineData("var m = new Matrix2D(1, 0, 0, 1, 0, 0);")]
    [InlineData("var r = new RRect(new Rect(0, 0, 4, 4));")]
    // TARGET-TYPED, which is the same naming spelled shorter — and the shape the first version of
    // this fence missed, having guarded only the explicit one. Found in review.
    [InlineData("Matrix2D m = new(1, 0, 0, 1, 0, 0);")]
    [InlineData("RRect r = new(new Rect(0, 0, 4, 4));")]
    public void ConstructingAHostOnlyType_IsNamingItToo(string statement)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("HOST ONLY"));
    }

    /// <summary>
    /// A type TEST, which the fence did not count either (#2552): <c>node is FlexNode</c> was written
    /// <c>node instanceof FlexNode</c>, a class the runtime does not export, and the page stopped at a
    /// ReferenceError. And a type declared inside a host-only one, which is host-only with it, a struct's zero, which was
    /// written undefined, and the host's own scope of capabilities, of which a page reads <c>GetService</c>.
    /// </summary>
    [Theory]
    [InlineData("var flex = (object)new Text(\"a\") is FlexNode;", "FlexNode")]
    [InlineData("var one = (object)new Text(\"a\") as SingleChildNode;", "SingleChildNode")]
    [InlineData("var kind = (object)new Text(\"a\") switch { FlexNode => 1, Text => 2, _ => 3 };", "FlexNode")]
    [InlineData("if ((object)new Text(\"a\") is SingleChildNode { Child: Text }) return;", "SingleChildNode")]
    [InlineData("var settings = (object)1 is SystemSettings;", "SystemSettings")]
    [InlineData("var walk = new ComponentBoundary.Expansion();", "ComponentBoundary.Expansion")]
    [InlineData("var walk = (object)1 is ComponentBoundary.Expansion;", "ComponentBoundary.Expansion")]
    [InlineData("var stamped = VisualNode.DesignOrigin.Stamp(new Text(\"a\"), \"here\");", "VisualNode.DesignOrigin")]
    [InlineData("var none = default(VectorSegment);", "VectorSegment")]
    [InlineData("VectorSegment none = default;", "VectorSegment")]
    [InlineData("var none = new VectorSegment[2];", "VectorSegment")]
    [InlineData("var none = default(ComponentBoundary.Expansion);", "ComponentBoundary.Expansion")]
    [InlineData("var scope = CapabilityScope.Current;", "CapabilityScope")]
    [InlineData("using var held = CapabilityScope.With<IClock>(null!);", "CapabilityScope")]
    [InlineData("var clock = CapabilityScope.Require<IClock>(\"Card\");", "CapabilityScope")]
    public void TestingForAHostOnlyType_IsNamingItToo(string statement, string named)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("HOST ONLY")
            && d.Message.Contains($"eQuantic.UI.Primitives.{named}"));
    }

    /// <summary>A test for a node the runtime has is its <c>instanceof</c>, whatever its base is.</summary>
    [Theory]
    [InlineData("var row = (object)new Text(\"a\") is Row;")]
    [InlineData("var any = (object)new Text(\"a\") is VisualNode;")]
    [InlineData("var held = new Pressable(new Text(\"a\"), () => { }).Child is Text;")]
    public void TestingForANodeThatCrosses_Builds(string statement)
    {
        Diagnostics(statement).Should().BeEmpty("the runtime exports the class the test names");
    }

    /// <summary>
    /// An EXTENSION on a host-only home, which the fence did not count: the reduced call and its
    /// method group. Both name the HOME in C# (<c>style.WithThemeFace(theme)</c> is
    /// <c>EffectiveTypeStyle.WithThemeFace(style, theme)</c>), and the receiver is only its first
    /// argument, so the question "what was this reached through" asked about the wrong type: the
    /// receiver crosses, and the call was waved on. The home has no export to go to, so the call
    /// stayed on the receiver, built with no diagnostic and threw in the browser. It was found on
    /// <c>curve.Ease(t)</c>, which stayed <c>curve.ease(t)</c> while <c>CurveEvaluator</c> was host-only
    /// (#518): it crosses since #1559, and the case below holds what it does now.
    /// <para>
    /// The rows are the hole under the homes fenced before it, a reduced group among them: a
    /// <c>TypeStyle</c> and a <c>Text</c> cross, and <c>EffectiveTypeStyle</c> does not.
    /// </para>
    /// </summary>
    [Theory]
    [InlineData("var face = ((IAppTheme)null!).Type(TypeRole.BodyM).WithThemeFace((IAppTheme)null!);")]
    [InlineData("var style = new Text(\"hi\").Resolve((IAppTheme)null!, (IAppTheme)null!, null);")]
    [InlineData("Func<IAppTheme, IAppTheme, ContentStyle?, TypeStyle> resolve = new Text(\"hi\").Resolve;")]
    public void AnExtensionOnAHostOnlyHome_IsNamingTheHome(string statement)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("HOST ONLY"));
    }

    /// <summary>
    /// The curve crosses, and since #1559 so does its evaluator: an animated value eases in the browser
    /// as it does on Photon, so the runtime ships <c>CurveEvaluator</c>'s functions, and every way of
    /// naming one builds, the reduced call and the qualified group included. A curve's reduced GROUP
    /// is not here because C# refuses it (CS1113: an extension on a value type makes no delegate).
    /// </summary>
    [Theory]
    [InlineData("var x1 = Curve.Standard.X1;")]
    [InlineData("var made = new Curve(0.2f, 0.9f, 0.3f, 1.25f);")]
    [InlineData("var spec = new TransitionSpec(StyleChannels.Colors) { Easing = Curve.Decelerate };")]
    [InlineData("var eased = Curve.Standard.Ease(0.5f);")]
    [InlineData("var eased = ((Curve?)Curve.Standard)?.Ease(0.5f);")]
    [InlineData("var eased = CurveEvaluator.Ease(Curve.Standard, 0.5f);")]
    [InlineData("Func<Curve, float, float> ease = CurveEvaluator.Ease;")]
    public void TheCurveAndItsEvaluator_Cross(string statement)
    {
        Diagnostics(statement).Should().BeEmpty("the runtime ships the curve and the functions that evaluate it");
    }

    /// <summary>
    /// An OPERATOR, which the fence did not count either — and this one fails SILENTLY rather than
    /// loudly, which makes it the worse half. JavaScript cannot overload an operator, so `a + b` on
    /// two framework values emits JavaScript's own `+`: two `Point` objects concatenate into
    /// `"[object Object][object Object]"` and `a * 2` is `NaN`, in a page that compiled, rendered
    /// on the server and looked fine.
    ///
    /// <para>
    /// Measured, not reasoned: a page doing exactly this emitted `let sum = a + b;` and
    /// `let scaled = a * 2;`. Raised by Copilot on #135.
    /// </para>
    /// </summary>
    [Theory]
    [InlineData("var sum = new Point(1, 2) + new Point(3, 4);")]
    [InlineData("var diff = new Point(1, 2) - new Point(3, 4);")]
    [InlineData("var scaled = new Point(1, 2) * 2f;")]
    public void AFrameworkOperatorWithNoTwin_IsStoppedRatherThanEmitted(string statement)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("HOST ONLY"));
    }

    /// <summary>
    /// …and the type itself still crosses, which is the whole point of fencing the OPERATORS rather
    /// than the type. A page can hold a box and read its edges; it just cannot do arithmetic
    /// JavaScript would answer wrongly.
    /// </summary>
    [Theory]
    [InlineData("var p = new Point(1, 2);")]
    [InlineData("var box = new Rect(0, 0, 10, 10);")]
    [InlineData("var edge = new Rect(0, 0, 10, 10).Right;")]
    [InlineData("var hit = new Rect(0, 0, 10, 10).Contains(new Point(1, 1));")]
    [InlineData("Rect box = new(0, 0, 10, 10);")]
    [InlineData("Point p = new(1, 2);")]
    public void TheGeometryAPageCanHold_StillCrosses(string statement)
    {
        Diagnostics(statement).Should().BeEmpty(
            "Point, Size and Rect have twins — fencing the type would have taken those with it");
    }

    /// <summary>
    /// The control, and the one that matters more than the two above: the namespace is still routed.
    /// A fence that also blocked the ordinary vocabulary would be caught by every other test in the
    /// suite, but as a hundred confusing failures rather than as one clear one.
    /// </summary>
    [Fact]
    public void TheRestOfThePrimitivesNamespace_StillCrosses()
    {
        Diagnostics("var insets = EdgeInsets.All(8f);")
            .Should().BeEmpty("the shared vocabulary is exactly what the runtime does ship");
    }

    /// <summary>
    /// THE SHAPE IS FENCED, NOT THE NODES UNDER IT. <c>SingleChildNode</c> (#162) is the first
    /// host-only type that is a BASE rather than a sealed utility, and the type-level fence read it
    /// as "every member of this type", which is twenty client-visible nodes' <c>Child</c>.
    /// <para>
    /// Measured before it was fixed, which is the only reason it was found: the probe reported
    /// EQ2010 on <c>new Pressable(new Text("hi")).Child</c> — a read that compiled on the release
    /// before, names a property every wrapper's runtime twin carries, and was answered with "call
    /// it from server code — a [ServerAction]". Advice that makes no sense for reading a node's
    /// child is worse than no fence: it sends the reader somewhere there is nothing to do.
    /// </para>
    /// </summary>
    [Fact]
    public void AWrappersOwnChild_IsReachableThroughTheNodeThatInheritsIt()
    {
        Diagnostics("var child = new Pressable(new Text(\"hi\")).Child;")
            .Should().BeEmpty("Child is inherited into a client-visible node whose twin carries it");
    }

    /// <summary>
    /// And the other direction, because a fence that stops reporting is not a narrower fence, it is
    /// a removed one: the TYPE is still refused, which is the reason it carries the attribute at all
    /// — the runtime exports no <c>SingleChildNode</c>, so a component naming it emits an import of
    /// a missing export and dies at hydration.
    /// </summary>
    [Fact]
    public void TheShapeItself_IsStillRefusedWhenAComponentNamesIt()
    {
        Diagnostics("var child = ((SingleChildNode)new Pressable(new Text(\"hi\"))).Child;")
            .Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("SingleChildNode"),
                "the SAME read, reached by naming the shape, is what the runtime has no twin for");
    }

    /// <summary>
    /// THE SAME PAIR FOR <c>FlexNode</c> (#228), which is the shape <c>Row</c> and <c>Column</c>
    /// share. It waited a release behind <c>SingleChildNode</c> because fencing
    /// a type that has already shipped newly refuses code that compiles today, and #228 measured the
    /// radius before spending it: nothing in `samples`, `Components`, `Charts` or `Templates` names
    /// `FlexNode` — every reference is the framework's own machinery.
    /// </summary>
    [Fact]
    public void AFlexContainersOwnGap_IsReachableThroughTheNodeThatInheritsIt()
    {
        Diagnostics("var gap = new Row(gap: 8f).Gap;")
            .Should().BeEmpty("Gap is inherited into a client-visible node whose twin carries it");
    }

    /// <inheritdoc cref="TheShapeItself_IsStillRefusedWhenAComponentNamesIt"/>
    [Fact]
    public void TheFlexShapeItself_IsStillRefusedWhenAComponentNamesIt()
    {
        Diagnostics("var gap = ((FlexNode)new Row(gap: 8f)).Gap;")
            .Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("FlexNode"),
                "the SAME read, reached by naming the shape, is what the runtime has no twin for");
    }

    /// <summary>
    /// THE ONE PUBLIC SURFACE THAT NAMES THE FENCED SHAPE, and the reason #228 is cheap rather than
    /// breaking. <c>VisualNodeExtensions.With&lt;T&gt;(this T, VisualNode) where T : FlexNode</c> is
    /// public API, so a page can write <c>Row(...).With(child)</c> — and a constraint is a way of
    /// naming a type.
    /// <para>
    /// It compiles, and the fence is why: since #226 it asks what type a member was reached THROUGH.
    /// <c>With</c> is declared on <c>VisualNodeExtensions</c> and reached through <c>Row</c>, and
    /// neither is host-only. This is pinned rather than reasoned about, because the doc on
    /// <c>FlexNode</c> asserts it and a doc is not a test.
    /// </para>
    /// </summary>
    [Fact]
    public void TheFluentWith_StillCompiles_ThoughItsConstraintNamesTheFencedShape()
    {
        Diagnostics("var row = new Row(gap: 8f).With(new Text(\"hi\"));")
            .Should().BeEmpty("a generic constraint is not a call site; the page names Row, not the shape");
    }

    /// <inheritdoc cref="TheFlexShapeItself_IsStillRefusedWhenAComponentNamesIt"/>
    [Fact]
    public void TheFlexShapesOwnAdd_IsStillRefusedWhenAComponentNamesTheShape()
    {
        Diagnostics("((FlexNode)new Row(gap: 8f)).Add(new Text(\"hi\"));")
            .Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("FlexNode"),
                "the SAME call, reached by naming the shape, is what the runtime has no twin for");
    }

    /// <summary>
    /// An <c>UploadedFile</c> crosses, and its content does not (#1214): the page holds the upload's
    /// id, name, type, size and policy, and only a Server Action's parameter reads or deletes the file.
    /// The two members are <c>[ServerOnly]</c> on a type that crosses, which is the member-level fence,
    /// so client code that reaches for the content is stopped at the build rather than in the browser.
    /// </summary>
    [Theory]
    [InlineData("_ = new UploadedFile(\"id\", \"a.stl\", \"model/stl\", 1, \"models\").OpenRead();")]
    [InlineData("_ = new UploadedFile(\"id\", \"a.stl\", \"model/stl\", 1, \"models\").Delete();")]
    public void AnUploadedFilesContent_IsTheServers(string statement)
    {
        Diagnostics(statement).Should().Contain(d => d.Code == "EQ2010" && d.Message.Contains("HOST ONLY"));
    }

    [Fact]
    public void AndWhatThePageKnowsOfTheUpload_Crosses()
    {
        Diagnostics("var known = new UploadedFile(\"id\", \"a.stl\", \"model/stl\", 1, \"models\").Name;")
            .Should().BeEmpty("the page shows the file it uploaded, and hands it to a Server Action");
    }
}
