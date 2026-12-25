using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A component handed a value by its interface, read on both sides, in TypeScript and in plain JavaScript (#2070). An
/// interface that says it is not a service stays the caller's to pass, whether the app declares it or the vocabulary
/// does, beside a service the container fills and beside an object initializer. Read as a service, it left the twin's
/// constructor and the argument was dropped: a field's formatter was gone in the browser and nothing said so.
/// </summary>
public class AnInterfaceTheAuthorPassesConformanceTests
{
    private const string Source = """
        using eQuantic.UI.Primitives;
        [NotAService]
        public interface IMark { string Of(string text); }
        public sealed class Stars(int count) : IMark { public string Of(string text) => new string('*', count) + text; }
        public sealed class Upper : ITextInputFormatter
        {
            public TextEditingValue Format(TextEditingValue current, TextEdit edit) => current;
            public TextEditingValue? Command(TextEditingValue current, TextCommand command) => null;
            public bool Prose => false;
            public bool Overwriting => true;
            public bool IsLiteral(string text, int index) => text[index] == '-';
        }
        public sealed class Row(string label, IClock? clock, IMark mark, int size = 1) : StatelessComponent
        {
            public string Tone { get; init; } = "plain";
            public string Says() => mark.Of(label) + "|" + size + "|" + Tone + "|" + (clock is null);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class Field : StatelessComponent
        {
            private readonly ITextInputFormatter? _rule;
            public Field(ITextInputFormatter? rule = null, string text = "a-b") { _rule = rule; Text = text; }
            public string Text { get; }
            public string Says() => _rule is null ? "no rule" : _rule.Overwriting + "|" + _rule.IsLiteral(Text, 1);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public abstract class Ruled(IMark mark) : StatelessComponent
        {
            public string Marked(string text) => mark.Of(text);
        }
        public sealed class Twice(IMark mark, string text) : Ruled(mark)
        {
            public string Says() => Marked(Marked(text));
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("an interface of the app's, after a service", "return new Row(\"a\", null, new Stars(2)).Says();"),
        ("named, and out of order", "return new Row(size: 3, mark: new Stars(1), clock: null, label: \"b\").Says();"),
        ("beside an initializer", "return new Row(\"c\", null, new Stars(3)) { Tone = \"warm\" }.Says();"),
        ("an interface of the vocabulary's", "return new Field(new Upper()).Says();"),
        ("an interface of the vocabulary's, and what follows it", "return new Field(new Upper(), \"abc\").Says();"),
        ("one left out", "return new Field().Says();"),
        ("one handed to a base", "return new Twice(new Stars(1), \"d\").Says();"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnInterfaceThatIsNotAService_ReachesTheComponent(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
