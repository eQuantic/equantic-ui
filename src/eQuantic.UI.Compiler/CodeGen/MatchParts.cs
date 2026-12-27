using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where one pattern-matching operation, an <c>is</c>, a switch statement or a switch expression, holds
/// what each <c>Deconstruct</c> the app wrote hands back, so the operation calls it ONCE for each value it
/// deconstructs, however many arms or alternatives read its parts. .NET calls it once per operation,
/// measured: <c>t switch { (1, _) =&gt; …, (var a, var b) =&gt; … }</c>, the same as a switch statement,
/// and <c>t is (1, _) or (_, 4)</c> call it once, and two separate <c>is</c> tests twice. A temporary per
/// pattern called it once per arm or alternative, and an initializer, where no statement can declare
/// one, called it once per part (Copilot's second review of #696), so a <c>Deconstruct</c> with an
/// effect answered differently and ran its effect again.
/// <para>
/// A member a property pattern reads is read once too, where reading it may run the app's code: .NET's
/// decision graph fetches each member of each value once for the operation, however many alternatives,
/// conjuncts, bindings, arms or sections read it, so <c>c is { Corner: { X: 2 } or { Y: 2 } }</c> calls
/// the <c>Corner</c> getter once, where reading it again at each mention called it four times (#1150).
/// How many places read it is known only once the operation is written, so a pattern writes a NAME for the
/// member, and the operation settles its names last: a member mentioned once is read where it is mentioned,
/// and one mentioned more is held. So a member an override may answer for is asked about whoever declares
/// it, .NET included, and <c>{ Count: &gt; 0 }</c> holds nothing (#3058).
/// </para>
/// <para>
/// So is whatever else a pattern reads, a field, an element or a length, in an operation that may write between two reads
/// (<see cref="MatchEffects"/>): in <c>gate switch { { State: 1 } when gate.Move() =&gt; 10, { State: 1 } =&gt; 20 }</c> the
/// second arm tests the state the first one read (#3063). An operation that writes nothing reads them where they stand.
/// </para>
/// <para>
/// A temporary is named by the operation and kept for each value and <c>Deconstruct</c> or member it is
/// asked for. The pattern that first reads it there assigns it (<c>$p12_0 ?? ($p12_0 = t.deconstruct())</c>,
/// never null, since every method with outs answers an object), and every later one reads it. The
/// operation declares its temporaries itself, where each evaluation of it starts them over: the switch
/// expression's arrow, the switch statement's block, and an arrow of the <c>is</c>'s own. So none of it
/// asks for a statement around it, and an initializer is held as any method body is.
/// </para>
/// </summary>
internal sealed class MatchParts
{
    private readonly List<Operation> _operations = [];

    /// <summary><paramref name="convert"/> run as the operation <paramref name="match"/>: the text it writes, each member
    /// read where it is named, and the temporaries the operation declares.</summary>
    public (string Text, IReadOnlyList<string> Held) In(SyntaxNode match, ConversionContext context, Func<string> convert)
    {
        var (texts, held) = In(match, context, () => (IReadOnlyList<string>)[convert()]);
        return (texts[0], held);
    }

    /// <summary>As <see cref="In(SyntaxNode, ConversionContext, Func{string})"/>, for an operation written in several texts
    /// that read a member once between them: a switch statement's conditions.</summary>
    public (IReadOnlyList<string> Texts, IReadOnlyList<string> Held) In(SyntaxNode match, ConversionContext context,
        Func<IReadOnlyList<string>> convert)
    {
        var at = match.SpanStart;
        // A query clause's body and a `?.` tail are converted as copies, each a tree of its own that counts from its own
        // start, so an operation in one may start where one around it does in another. It takes the next number no
        // operation around it has: under the same name, the outer one settled what the inner one had declared.
        while (_operations.Any(open => open.At == at)) at++;
        var operation = new Operation(at, MatchEffects.Of(context.SemanticHelper.GetOperation(match), context.SemanticModel?.Compilation));
        _operations.Add(operation);
        try
        {
            return operation.Settle(convert());
        }
        finally
        {
            _operations.Remove(operation);
        }
    }

    /// <summary>
    /// The temporary the operation being converted holds what <paramref name="deconstruct"/> hands back for the value
    /// at <paramref name="access"/> in: the same one for every pattern of the operation that deconstructs that value.
    /// </summary>
    public string Held(string access, IMethodSymbol deconstruct) => Current.NameOf(access, deconstruct, member: null);

    /// <summary>
    /// The name the operation being converted reads <paramref name="member"/> by, off the value at
    /// <paramref name="access"/>: the same one for every pattern of the operation that reads it. The operation writes
    /// <paramref name="read"/>, the member access as JavaScript, where the name stands. One the model does not bind, as an
    /// internal member of a library that the SDK's own twins read from its assembly, is known by <paramref name="name"/>.
    /// </summary>
    public string Member(string access, ISymbol? member, string name, string read) => Current.NameOf(access, member ?? (object)name, read);

    /// <summary>
    /// The name the operation being converted reads the value of <paramref name="type"/> at <paramref name="access"/> by, a
    /// copy of its own that every pattern of the operation reads: .NET keeps what it reaches in a temporary, so a getter or
    /// a <c>Deconstruct</c> that writes the value writes that one (#2963). <paramref name="copy"/> makes it.
    /// </summary>
    public string Copy(string access, ITypeSymbol type, string copy) => Current.NameOf(access, type, copy);

    /// <summary>
    /// The name the operation being converted reads an element of the list at <paramref name="access"/> by: the one
    /// <paramref name="index"/> places from its start, or from its end. <paramref name="count"/> is how many the list holds
    /// and <paramref name="read"/> the element at a position, both as JavaScript. .NET reads an element a second time only
    /// where it cannot tell it is the same one, and a pattern before this one that takes a list of one length
    /// (<see cref="Counted"/>) tells: the last of the three <c>[1, _, 3]</c> read is what <c>[.., 3]</c> tests.
    /// </summary>
    public string Element(string access, int index, bool fromEnd, string count, Func<string, string> read)
    {
        if (!fromEnd) return Current.NameOf(access, new Position(index, FromEnd: false), read(index.ToString(CultureInfo.InvariantCulture)));
        var written = read($"{count} - {index}");
        foreach (var length in Current.LengthsOf(access))
            if (Current.Named(access, new Position(length - index, FromEnd: false)) is { } same) written = $"({count} === {length} ? {same} : {written})";
        return Current.NameOf(access, new Position(index, FromEnd: true), written);
    }

    /// <summary>The name the operation being converted reads the slice of the list at <paramref name="access"/> by that leaves
    /// out <paramref name="before"/> elements at its start and <paramref name="after"/> at its end.</summary>
    public string Slice(string access, int before, int after, string read) => Current.NameOf(access, new Stretch(before, after), read);

    /// <summary>Says a pattern of the operation being converted takes the list at <paramref name="access"/> only where it holds
    /// <paramref name="length"/> elements, which the patterns after it know.</summary>
    public void Counted(string access, int length) => Current.LengthsOf(access).Add(length);

    /// <summary>What the operation being converted runs beside its tests.</summary>
    public MatchEffects Effects => Current.Effects;

    /// <summary>Whether <paramref name="text"/> is a name the operation being converted reads something by.</summary>
    public bool IsNamed(string text) => Current.IsNamed(text);

    private Operation Current => _operations is [.., var operation] ? operation
        : throw new InvalidOperationException(
            "A pattern names what it reads inside a pattern-matching operation, which declares the temporary "
            + "it is held in: convert it through MatchParts.In.");

    /// <summary>What an operation reads of one value, under the name its text reads it by: a member's or a type's symbol, a
    /// member's name where the model binds none, the <see cref="Position"/> of an element or a <see cref="Stretch"/>. <paramref name="Member"/> is the access or the value's
    /// copy as JavaScript, which the operation writes where the name stands, and null for a <c>Deconstruct</c>'s parts, which
    /// the pattern assigns to the name itself.</summary>
    private sealed record Part(string Access, object Read, string Name, string? Member);

    private sealed record Position(int Index, bool FromEnd);

    private sealed record Stretch(int Before, int After);

    private sealed class Operation(int at, MatchEffects effects)
    {
        public int At { get; } = at;

        public MatchEffects Effects { get; } = effects;

        private readonly Dictionary<string, List<int>> _lengths = new(StringComparer.Ordinal);

        /// <summary>The lengths the patterns so far take the list at <paramref name="access"/> by, each the only one of its.</summary>
        public List<int> LengthsOf(string access) => _lengths.TryGetValue(access, out var known) ? known : _lengths[access] = [];

        public bool IsNamed(string text) => _parts.Any(part => part.Name == text);

        private readonly string _prefix = $"$p{at}_";
        private readonly List<Part> _parts = [];

        public string? Named(string access, object read) => _parts.FirstOrDefault(part => part.Access == access
            && (read is ISymbol symbol ? SymbolEqualityComparer.Default.Equals(part.Read as ISymbol, symbol) : read.Equals(part.Read)))?.Name;

        public string NameOf(string access, object read, string? member)
        {
            if (Named(access, read) is { } known) return known;
            _parts.Add(new Part(access, read, $"{_prefix}{_parts.Count}", member));
            return _parts[^1].Name;
        }

        /// <summary>
        /// The operation's texts with each member read where they name it, and the temporaries it declares. A member
        /// they mention more than once is held in a box, <c>($p ?? ($p = [read]))[0]</c>, assigned by whichever mention
        /// runs first: it may answer null, and held as it is, <c>$p ?? ($p = read)</c> read a null member again at the
        /// next mention.
        /// </summary>
        public (IReadOnlyList<string> Texts, IReadOnlyList<string> Held) Settle(IReadOnlyList<string> texts)
        {
            if (_parts.All(part => part.Member is null)) return (texts, _parts.Select(part => part.Name).ToList());

            // A read names only what was read before it, so from the last one back each count is whole when it is asked.
            // However often a read is written it runs once, so what it names is mentioned by it once.
            var mentions = new int[_parts.Count];
            foreach (var text in texts) Count(text, mentions);
            for (var i = _parts.Count - 1; i >= 0; i--)
                if (mentions[i] > 0 && _parts[i].Member is { } member) Count(member, mentions);

            var held = new List<string>();
            var written = new List<string>();
            for (var i = 0; i < _parts.Count; i++)
            {
                var (name, member) = (_parts[i].Name, _parts[i].Member);
                if (member is null || mentions[i] > 1) held.Add(name);
                written.Add(member is null ? name
                    : mentions[i] > 1 ? $"({name} ?? ({name} = [{Written(member, written)}]))[0]"
                    : Written(member, written));
            }
            return (texts.Select(text => Written(text, written)).ToList(), held);
        }

        private void Count(string text, int[] mentions)
        {
            foreach (var (_, part) in Mentions(text)) mentions[part]++;
        }

        /// <summary>The text with what each name stands for in its place.</summary>
        private string Written(string text, IReadOnlyList<string> written)
        {
            var filled = new StringBuilder(text.Length);
            var from = 0;
            foreach (var (name, part) in Mentions(text))
            {
                filled.Append(text, from, name.Index - from).Append(written[part]);
                from = name.Index + name.Length;
            }
            return filled.Append(text, from, text.Length - from).ToString();
        }

        /// <summary>Where the text's CODE names a part of this operation: never inside a string that spells such a name,
        /// nor what an operation inside this one holds, a guard's or an arm's own, which has a number of its own.</summary>
        private IEnumerable<(Match Name, int Part)> Mentions(string text) => Name.Matches(JsExprWriter.CodeOf(text))
            .Where(name => name.Value.StartsWith(_prefix, StringComparison.Ordinal))
            .Select(name => (name, int.Parse(name.ValueSpan[_prefix.Length..], CultureInfo.InvariantCulture)));

        /// <summary>A name an operation reads by: a whole one, never the head of a longer one.</summary>
        private static readonly Regex Name = new(@"(?<![\w$])\$p\d+_\d+(?![\w$])", RegexOptions.Compiled);
    }
}
