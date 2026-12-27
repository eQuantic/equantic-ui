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

    /// <summary><paramref name="convert"/> run as the operation that starts at <paramref name="at"/>: the text it
    /// writes, each member read where it is named, and the temporaries the operation declares.</summary>
    public (string Text, IReadOnlyList<string> Held) In(int at, Func<string> convert)
    {
        var (texts, held) = In(at, () => (IReadOnlyList<string>)[convert()]);
        return (texts[0], held);
    }

    /// <summary>As <see cref="In(int, Func{string})"/>, for an operation written in several texts that read a member
    /// once between them: a switch statement's conditions.</summary>
    public (IReadOnlyList<string> Texts, IReadOnlyList<string> Held) In(int at, Func<IReadOnlyList<string>> convert)
    {
        // A query clause's body and a `?.` tail are converted as copies, each a tree of its own that counts from its own
        // start, so an operation in one may start where one around it does in another. It takes the next number no
        // operation around it has: under the same name, the outer one settled what the inner one had declared.
        while (_operations.Any(open => open.At == at)) at++;
        var operation = new Operation(at);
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
    /// <paramref name="read"/>, the member access as JavaScript, where the name stands.
    /// </summary>
    public string Member(string access, ISymbol member, string read) => Current.NameOf(access, member, read);

    /// <summary>
    /// The name the operation being converted reads the value of <paramref name="type"/> at <paramref name="access"/> by, a
    /// copy of its own that every pattern of the operation reads: .NET keeps what it reaches in a temporary, so a getter or
    /// a <c>Deconstruct</c> that writes the value writes that one (#2963). <paramref name="copy"/> makes it.
    /// </summary>
    public string Copy(string access, ITypeSymbol type, string copy) => Current.NameOf(access, type, copy);

    private Operation Current => _operations is [.., var operation] ? operation
        : throw new InvalidOperationException(
            "A pattern names what it reads inside a pattern-matching operation, which declares the temporary "
            + "it is held in: convert it through MatchParts.In.");

    /// <summary>What an operation reads of one value, under the name its text reads it by. <paramref name="Member"/> is
    /// a member's access or a value's copy as JavaScript, which the operation writes where the name stands, and null for a
    /// <c>Deconstruct</c>'s parts, which the pattern assigns to the name itself.</summary>
    private sealed record Part(string Access, ISymbol Read, string Name, string? Member);

    private sealed class Operation(int at)
    {
        public int At { get; } = at;

        private readonly string _prefix = $"$p{at}_";
        private readonly List<Part> _parts = [];

        public string NameOf(string access, ISymbol read, string? member)
        {
            foreach (var part in _parts)
                if (part.Access == access && SymbolEqualityComparer.Default.Equals(part.Read, read)) return part.Name;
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
