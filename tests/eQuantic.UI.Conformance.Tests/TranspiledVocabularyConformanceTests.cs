using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The vocabulary's types the runtime transpiles from their C# (the forms' models, marked
/// <c>[TwinIsTranspiled]</c>, and the spreadsheet's engine, whose namespace says it) are built by an
/// app as its own types are: the constructor the call binds, then the object initializer applied to
/// what it built (#592). An app reaches them as metadata, and every one was taken for a hand-written
/// twin, so the initializer rode a trailing config object the transpiled constructor does not take.
/// Run through the module graph an app's build writes, against the runtime's own twins. An exception among them
/// is caught by the type it says it is, the way a page catches a Server Action's refusal.
/// </summary>
public class TranspiledVocabularyConformanceTests
{
    private const string App = """
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Sheet;
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a record struct's initializer", "var c = new CellRef(1, 2) { Col = 3 }; return c.Row + \"|\" + c.Col;"),
        ("a record's initializer", "var e = new FieldError(\"name\", \"required\") { Message = \"too short\" }; return e.Message;"),
        ("a class's init-only members", "var e = new SheetEdit { At = 3, Count = 2 }; return e.At + \"|\" + e.Count;"),
        ("a class's settable member", "var s = new SheetController(10, 4) { Changed = edit => { } }; return s.Changed is null ? \"none\" : \"set\";"),
        ("a record struct's with", "var c = new CellRef(1, 2) with { Col = 5 }; return c.Row + \"|\" + c.Col;"),
        ("a record struct's zero", "CellRef c = default; return c.Row + \"|\" + c.Col;"),
        // The refusal a Server Action's validation throws in the page (#1984), caught by its type as a C# catch takes it.
        ("a server refusal caught by its type",
            "try { throw new ServerValidationException(\"refused\", [new FieldError(\"Address.PostalCode\", \"too short\")]); } "
            + "catch (System.InvalidOperationException) { return \"wrong\"; } "
            + "catch (ServerValidationException e) { return e.Message + \"|\" + e.Errors.Count + \"|\" + e.Errors[0].Field + \"=\" + e.Errors[0].Message; }"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATranspiledVocabularyType_IsBuiltAsAnAppsTypeIs(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(App, typeAnnotations, Cases);
}
