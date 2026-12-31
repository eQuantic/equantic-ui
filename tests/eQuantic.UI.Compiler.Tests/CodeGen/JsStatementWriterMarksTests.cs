using eQuantic.UI.Compiler.CodeGen.Ir;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.CodeGen;

/// <summary>
/// Where each statement that carries an origin lands in the text the writer produced (#293): the
/// mark is what the source map turns into a segment, so a stack frame or a breakpoint in a member's
/// body leads to the C# statement, not to the member's first line.
/// </summary>
public class JsStatementWriterMarksTests
{
    private static readonly StatementSyntax[] Origins = CSharpSyntaxTree
        .ParseText("class C { void M() { int a = 1; if (a > 0) { a++; } switch (a) { case 1: a--; break; } do { a++; } while (a < 9); return; } }")
        .GetRoot().DescendantNodes().OfType<StatementSyntax>().Where(s => s is not BlockSyntax).ToArray();

    private static T Origin<T>(int index = 0) where T : StatementSyntax => Origins.OfType<T>().ElementAt(index);

    private static JsStatement Call(string f) => JsStatement.Expression(JsExpr.Call(JsExpr.Identifier(f)));

    [Fact]
    public void EachStatement_IsMarkedWhereItBegins_NestedOnesIncluded()
    {
        var block = JsStatement.Block([
            JsStatement.Raw("let a = 1;") with { Origin = Origin<LocalDeclarationStatementSyntax>() },
            JsStatement.If(JsExpr.Binary(JsExpr.Identifier("a"), ">", JsExpr.Literal("0")),
                JsStatement.Block([JsStatement.Raw("a++;") with { Origin = Origin<ExpressionStatementSyntax>() }]), null)
                with { Origin = Origin<IfStatementSyntax>() },
            JsStatement.Switch(JsExpr.Identifier("a"),
                [new JsCase(["case 1"], [JsStatement.Raw("a--;") with { Origin = Origin<ExpressionStatementSyntax>(1) },
                    JsStatement.Break(null) with { Origin = Origin<BreakStatementSyntax>() }])])
                with { Origin = Origin<SwitchStatementSyntax>() },
            JsStatement.Return(null) with { Origin = Origin<ReturnStatementSyntax>() },
        ]);

        var marks = new List<JsLineMark>();
        var text = JsStatementWriter.WriteMarked(block, JsLayout.Pretty, 0, marks);

        text.Should().Be(JsStatementWriter.Write(block, JsLayout.Pretty),
            "marking a statement changes nothing the writer writes");
        text.Should().Be("{\n    let a = 1;\n    if (a > 0) {\n        a++;\n    }\n    switch (a) {\n        case 1:\n            a--;\n            break;\n    }\n    return;\n}");
        marks.Select(mark => (mark.Line, mark.Column, mark.Origin)).Should().Equal(
            (1, 4, (SyntaxNode)Origin<LocalDeclarationStatementSyntax>()),
            (2, 4, Origin<IfStatementSyntax>()),
            (3, 8, Origin<ExpressionStatementSyntax>()),
            (5, 4, Origin<SwitchStatementSyntax>()),
            (7, 12, Origin<ExpressionStatementSyntax>(1)),
            (8, 12, Origin<BreakStatementSyntax>()),
            (10, 4, Origin<ReturnStatementSyntax>()));
    }

    [Fact]
    public void AStatementWithNoOriginOfItsOwn_IsMarkedAsTheStatementAroundIt()
    {
        // A pattern switch's lowering: the subject bound once, then the arms. The binding and the
        // `else if` are no C# statement, and unmarked they read as `first()` above them.
        var @switch = Origin<SwitchStatementSyntax>();
        var lowered = JsStatement.Block([
            JsStatement.Raw("const _s = a;"),
            JsStatement.If(JsExpr.Binary(JsExpr.Identifier("_s"), "===", JsExpr.Literal("1")),
                JsStatement.Block([Call("first") with { Origin = Origin<ExpressionStatementSyntax>() }]),
                JsStatement.If(JsExpr.Binary(JsExpr.Identifier("_s"), "===", JsExpr.Literal("2")),
                    JsStatement.Block([Call("second")]), null)),
        ]) with { Origin = @switch };

        var marks = new List<JsLineMark>();
        var text = JsStatementWriter.WriteMarked(lowered, JsLayout.Pretty, 0, marks);

        text.Should().Be("{\n    const _s = a;\n    if (_s === 1) {\n        first();\n    } else if (_s === 2) {\n        second();\n    }\n}");
        marks.Select(mark => (mark.Line, mark.Column, mark.Origin)).Should().Equal(
            (1, 4, (SyntaxNode)@switch),
            (2, 4, @switch),
            (3, 8, Origin<ExpressionStatementSyntax>()),
            (4, 11, @switch),
            (5, 8, @switch));
    }

    [Fact]
    public void ABlockOrASequence_TakesNoMark_AndHandsItsOriginToItsStatements()
    {
        // A brace is no line to stop on; the statements in it take the origin around them, and the
        // first statement of a sequence begins where the sequence does, so it is marked once.
        var marks = new List<JsLineMark>();
        JsStatementWriter.WriteMarked(JsStatement.Block([JsStatement.Block([Call("go")])]) with { Origin = Origin<ReturnStatementSyntax>() },
            JsLayout.Pretty, 0, marks);
        marks.Select(mark => (mark.Line, mark.Column)).Should().Equal((2, 8));

        marks.Clear();
        JsStatementWriter.WriteMarked(new JsStatements([Call("first"), Call("second")]) with { Origin = Origin<ReturnStatementSyntax>() },
            JsLayout.Pretty, 0, marks);
        marks.Select(mark => (mark.Line, mark.Column)).Should().Equal((0, 0), (1, 0));
    }

    /// <summary>A local function is a const bound to a block arrow, as any lambda's block is (#384):
    /// its statements marked where they land, and its closing line handed back to the declaration.</summary>
    [Fact]
    public void ALocalFunctionsBody_IsMarkedStatementByStatement()
    {
        JsStatement Local(JsLayout layout) => JsStatement.Const("twice", JsExpr.ArrowBlock("x", JsStatement.Block([
            JsStatement.Raw("let doubled = x * 2;") with { Origin = Origin<LocalDeclarationStatementSyntax>() },
            JsStatement.Return(JsExpr.Identifier("doubled")) with { Origin = Origin<ReturnStatementSyntax>() },
        ]), layout, 0)) with { Origin = Origin<IfStatementSyntax>() };

        var marks = new List<JsLineMark>();
        var text = JsStatementWriter.WriteMarked(Local(JsLayout.Pretty), JsLayout.Pretty, 0, marks);

        text.Should().Be("const twice = (x) => {\n    let doubled = x * 2;\n    return doubled;\n};");
        JsStatementWriter.Write(Local(JsLayout.Compact), JsLayout.Compact).Should().Be("const twice = (x) => {let doubled = x * 2;return doubled;};");
        marks.Select(mark => (mark.Line, mark.Column, mark.Origin)).Should().Equal(
            (0, 0, (SyntaxNode)Origin<IfStatementSyntax>()),
            (1, 4, Origin<LocalDeclarationStatementSyntax>()),
            (2, 4, Origin<ReturnStatementSyntax>()),
            (3, 1, Origin<IfStatementSyntax>()));
    }

    [Fact]
    public void ADoWhilesCondition_IsMarkedOnTheLineItRunsOn_AsTheCSharpCondition()
    {
        var @do = Origin<DoStatementSyntax>();
        var loop = JsStatement.DoWhile(
            JsStatement.Block([JsStatement.Raw("a++;") with { Origin = Origin<ExpressionStatementSyntax>(2) }]),
            JsExpr.Binary(JsExpr.Identifier("a"), "<", JsExpr.Literal("9"))) with { Origin = @do };

        var marks = new List<JsLineMark>();
        var text = JsStatementWriter.WriteMarked(loop, JsLayout.Pretty, 0, marks);

        text.Should().Be("do {\n    a++;\n} while (a < 9);");
        marks.Select(mark => (mark.Line, mark.Column, mark.Origin)).Should().Equal(
            (0, 0, (SyntaxNode)@do),
            (1, 4, Origin<ExpressionStatementSyntax>(2)),
            (2, 2, @do.Condition));
    }

    [Fact]
    public void AStatementThatWritesNothing_TakesNoMark()
    {
        var marks = new List<JsLineMark>();
        JsStatementWriter.WriteMarked(JsStatement.Block([JsStatement.Empty with { Origin = Origin<ReturnStatementSyntax>() }, Call("go")]),
            JsLayout.Pretty, 0, marks);
        marks.Should().BeEmpty("an empty statement takes no line, so there is nothing to stop on");
    }

    [Fact]
    public void AMemberBody_IsMarkedFromTheMembersOwnText()
    {
        var marks = new List<JsLineMark>();
        var text = JsMemberWriter.WriteMarked(JsClassMember.Method("", "run", "", "", "",
            JsStatement.Block([Call("first") with { Origin = Origin<LocalDeclarationStatementSyntax>() },
                Call("second") with { Origin = Origin<ReturnStatementSyntax>() }])), JsLayout.Pretty, marks);

        text.Should().Be("run() {\n    first();\n    second();\n}");
        marks.Select(mark => (mark.Line, mark.Column)).Should().Equal((1, 4), (2, 4));
    }

    /// <summary>
    /// A statement in an arrow's block is marked where the arrow landed (#384): after the text in
    /// front of it on the statement's first line, and at its own column further down. As text, the
    /// block was laid out before any writer saw it, and its lines carried no mark at all.
    /// </summary>
    [Fact]
    public void AStatementInAnArrowsBlock_IsMarkedWhereTheArrowLanded()
    {
        var arrow = JsExpr.ArrowBlock("x", JsStatement.Block([
            Call("first") with { Origin = Origin<LocalDeclarationStatementSyntax>() },
            Call("second") with { Origin = Origin<ReturnStatementSyntax>() }]), JsLayout.Pretty, 1);
        var statement = JsStatement.Block([
            JsStatement.Expression(JsExpr.Call(JsExpr.Member(JsExpr.Identifier("xs"), "forEach"), arrow))
                with { Origin = Origin<ExpressionStatementSyntax>() }]);

        var marks = new List<JsLineMark>();
        var text = JsStatementWriter.WriteMarked(statement, JsLayout.Pretty, 0, marks);

        text.Should().Be(JsStatementWriter.Write(statement, JsLayout.Pretty), "marking a statement changes nothing the writer writes");
        text.Should().Be("{\n    xs.forEach((x) => {\n        first();\n        second();\n    });\n}");
        marks.Select(mark => (mark.Line, mark.Column, mark.Origin)).Should().Equal(
            (1, 4, (SyntaxNode)Origin<ExpressionStatementSyntax>()),
            (2, 8, Origin<LocalDeclarationStatementSyntax>()),
            (3, 8, Origin<ReturnStatementSyntax>()),
            (4, 5, Origin<ExpressionStatementSyntax>()));
    }

    /// <summary>
    /// What follows an arrow's block on its closing line is the statement's again (found in review,
    /// #384): a mark at the brace hands the rest of the line back, so the call after it is not read as
    /// the block's last statement. An arrow in an arrow resumes its own statement first.
    /// </summary>
    [Fact]
    public void WhatFollowsAnArrowsBlock_IsMarkedAsTheStatementAgain()
    {
        var inner = JsExpr.ArrowBlock("y", JsStatement.Block([Call("second") with { Origin = Origin<ReturnStatementSyntax>() }]),
            JsLayout.Pretty, 1);
        var outer = JsExpr.ArrowBlock("x", JsStatement.Block([
            JsStatement.Expression(JsExpr.Call(JsExpr.Identifier("each"), inner)) with { Origin = Origin<LocalDeclarationStatementSyntax>() }]),
            JsLayout.Pretty, 0);
        var statement = JsStatement.Expression(JsExpr.Binary(JsExpr.Call(JsExpr.Identifier("run"), outer), "+",
            JsExpr.Call(JsExpr.Identifier("check")))) with { Origin = Origin<ExpressionStatementSyntax>() };

        var marks = new List<JsLineMark>();
        var text = JsStatementWriter.WriteMarked(statement, JsLayout.Pretty, 0, marks);

        text.Should().Be("run((x) => {\n    each((y) => {\n        second();\n    });\n}) + check();");
        marks.Select(mark => (mark.Line, mark.Column, mark.Origin)).Should().Equal(
            (0, 0, (SyntaxNode)Origin<ExpressionStatementSyntax>()),
            (1, 4, Origin<LocalDeclarationStatementSyntax>()),
            (2, 8, Origin<ReturnStatementSyntax>()),
            (3, 5, Origin<LocalDeclarationStatementSyntax>()),
            (4, 1, Origin<ExpressionStatementSyntax>()));
    }

    /// <summary>A body C# wrote without braces keeps its own origin when a declaration it hoists
    /// braces it: the braces handed both of its lines to the <c>if</c> (found in review, #384).</summary>
    [Fact]
    public void ABodyBracedForWhatItHoists_KeepsItsOwnOrigin()
    {
        var body = JsStatement.Sequence(JsStatement.Raw("let n;"), Call("use")) with { Origin = Origin<ExpressionStatementSyntax>() };
        var @if = JsStatement.If(JsExpr.Identifier("ready"), body, null) with { Origin = Origin<IfStatementSyntax>() };

        var marks = new List<JsLineMark>();
        JsStatementWriter.WriteMarked(@if, JsLayout.Pretty, 0, marks).Should().Be("if (ready) {\n    let n;\n    use();\n}");
        marks.Select(mark => (mark.Line, mark.Column, mark.Origin)).Should().Equal(
            (0, 0, (SyntaxNode)Origin<IfStatementSyntax>()),
            (1, 4, Origin<ExpressionStatementSyntax>()),
            (2, 4, Origin<ExpressionStatementSyntax>()));
    }

    /// <summary>An arrow in a template's hole, the shape a LINQ operator writes, and one the
    /// template binds because it uses the part twice: each placed where the fill put it.</summary>
    [Fact]
    public void AStatementInAnArrowsBlock_IsMarkedWhereATemplatePlacedTheArrow()
    {
        JsExpr Arrow() => JsExpr.ArrowBlock("x", JsStatement.Block([
            JsStatement.Return(JsExpr.Identifier("x")) with { Origin = Origin<ReturnStatementSyntax>() }]), JsLayout.Pretty, 0);

        var filtered = JsStatement.Let("kept", "", JsExpr.Template("{0}.filter({1})", JsExpr.Identifier("xs"), Arrow()));
        var marks = new List<JsLineMark>();
        JsStatementWriter.WriteMarked(filtered, JsLayout.Pretty, 0, marks)
            .Should().Be("let kept = xs.filter((x) => {\n    return x;\n});");
        marks.Select(mark => (mark.Line, mark.Column)).Should().Equal((1, 4));

        var twice = JsStatement.Expression(JsExpr.Template("{0}.some({1}) && {0}.every({1})", JsExpr.Call(JsExpr.Identifier("items")), Arrow()));
        marks.Clear();
        JsStatementWriter.WriteMarked(twice, JsLayout.Pretty, 0, marks)
            .Should().Be("{ const $0 = items(), $1 = (x) => {\n    return x;\n}; $0.some($1) && $0.every($1); }");
        marks.Select(mark => (mark.Line, mark.Column)).Should().Equal((1, 4));
    }

    [Fact]
    public void AnArrowsBlock_InTheCompactLayout_MarksNothing()
    {
        var arrow = JsExpr.ArrowBlock("x", JsStatement.Block([Call("first") with { Origin = Origin<ReturnStatementSyntax>() }]), JsLayout.Compact, 0);
        var marks = new List<JsLineMark>();
        JsStatementWriter.WriteMarked(JsStatement.Expression(JsExpr.Call(JsExpr.Identifier("run"), arrow)), JsLayout.Compact, 0, marks)
            .Should().Be("run((x) => {first();});");
        marks.Should().BeEmpty("the compact layout puts a body on one line, which no debugger steps through");
    }

    [Fact]
    public void AStatementEqualsTheSameStatementFromAnywhere()
    {
        // The origin is where it came from, not what it is: nothing that compares statements by
        // value may start telling two identical ones apart.
        (JsStatement.Return(null) with { Origin = Origin<ReturnStatementSyntax>() }).Should().Be(JsStatement.Return(null));
    }
}
