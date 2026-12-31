namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Canonical JS paths for the runtime <c>$eq</c> namespace that the transpiler emits for .NET-compat
/// helpers. Emitting any of these requires a single import of <see cref="Import"/> from
/// <c>@equantic/runtime</c> (resolved by the page's import map) — a strategy signals that by adding
/// <see cref="Import"/> to <c>UsedHelpers</c>. One import per module instead of N loose helper imports,
/// and the <c>$eq.*</c> form can never collide with a user identifier in the generated scope.
/// </summary>
public static class Eq
{
    /// <summary>The single symbol imported from <c>@equantic/runtime</c> when any <c>$eq.*</c> is emitted.</summary>
    public const string Import = "$eq";

    /// <summary>
    /// Stamps a node with the source span that constructed it and returns the SAME node — emitted
    /// only by a design-mode compilation, so production output never mentions it. Two args: the node
    /// and its origin string (see <c>VisualNode.Origin</c>).
    /// </summary>
    public const string Origin = "$eq.origin";

    /// <summary>A resx accessor, resolved at CALL time against the active UI culture (Track L D2:
    /// rewritten, never inlined — an inlined accessor bakes the build machine's culture into the
    /// bundle). Two args: the catalog id and the resx key.</summary>
    public const string Str = "$eq.str";

    public const string Dec = "$eq.num.dec";
    /// <summary>An int added to <c>Enumerable.Sum</c>'s total, checked whatever the context of the call.</summary>
    public const string AddInt = "$eq.num.addInt";
    /// <summary>A long added to <c>Enumerable.Sum</c>'s total, checked whatever the context of the call.</summary>
    public const string AddLong = "$eq.num.addLong";
    /// <summary><c>decimal.Parse</c>: the text read by .NET's grammar, under the NumberStyles the
    /// call names, and rounded as .NET's parser rounds it.</summary>
    public const string DecParse = "$eq.num.decParse";
    /// <summary><c>decimal.TryParse</c>: the value, or undefined where Parse throws for the text.</summary>
    public const string DecTryParse = "$eq.num.decTryParse";
    /// <summary>A double into a decimal, to 15 digits by .NET's own steps.</summary>
    public const string DecFromDouble = "$eq.num.decFromDouble";
    /// <summary>A float into a decimal, to 7 digits by .NET's own steps.</summary>
    public const string DecFromSingle = "$eq.num.decFromSingle";
    /// <summary><c>Convert.ToDecimal</c> of a value whose type the call site cannot settle: null
    /// is 0, a string parses, a number is the double (or the single) the site names.</summary>
    public const string DecConvert = "$eq.num.decConvert";
    /// <summary>An integer type's <c>Parse</c>: the text read by .NET's grammar under the call's
    /// NumberStyles or <c>Integer</c>, held as the type named by its tag holds it, or .NET's
    /// exception. Three args: the text, the type's tag (<c>'int'</c>, <c>'ulong'</c>…), the style.</summary>
    public const string IntParse = "$eq.num.intParse";
    /// <summary>An integer type's <c>TryParse</c>: the value, or undefined where Parse throws for the text.</summary>
    public const string IntTryParse = "$eq.num.intTryParse";
    /// <summary><c>Convert.ToInt32(string)</c> and its siblings: a null text is 0, any other reads as Parse does.</summary>
    public const string IntConvert = "$eq.num.intConvert";
    /// <summary><c>bool.Parse</c>: "True" or "False" in any case, trimmed of white space and NULs, or
    /// .NET's exception (#402).</summary>
    public const string BoolParse = "$eq.bool.parse";
    /// <summary><c>bool.TryParse</c>: the value, or undefined where Parse throws for the text.</summary>
    public const string BoolTryParse = "$eq.bool.tryParse";
    /// <summary><c>Convert.ToBoolean(string)</c>: a null text is false, any other reads as Parse does.</summary>
    public const string BoolConvert = "$eq.bool.convert";
    /// <summary><c>double.Parse</c> and <c>float.Parse</c>: the text read by .NET's grammar under
    /// the call's NumberStyles or <c>Float | AllowThousands</c>, a float rounded once from the
    /// digits, or .NET's exception. Three args: the text, <c>'double'</c> or <c>'single'</c>, the style.</summary>
    public const string RealParse = "$eq.num.realParse";
    /// <summary><c>double.TryParse</c> and <c>float.TryParse</c>: the value, or undefined where Parse throws for the text.</summary>
    public const string RealTryParse = "$eq.num.realTryParse";
    /// <summary><c>Convert.ToDouble(string)</c> and <c>Convert.ToSingle(string)</c>: a null text is 0, any other reads as Parse does.</summary>
    public const string RealConvert = "$eq.num.realConvert";
    public const string Long = "$eq.num.long";
    /// <summary><c>Convert.To&lt;integer&gt;</c> of an integer of another width: its range checked, in .NET's words (#401).</summary>
    public const string IntegerFrom = "$eq.num.integerFrom";
    /// <summary><c>Convert.To&lt;integer&gt;</c> of a double or a float: rounded half to even, then .NET's checks.</summary>
    public const string IntegerFromDouble = "$eq.num.integerFromDouble";
    /// <summary><c>Convert.To&lt;integer&gt;</c> of a decimal: <c>decimal.Round</c>, then the range.</summary>
    public const string IntegerFromDecimal = "$eq.num.integerFromDecimal";
    /// <summary>A decimal cast to an integer or a char, and <c>decimal.ToInt32</c> and its siblings: toward zero
    /// from its own digits, then the range, in .NET's words (#1766).</summary>
    public const string TruncatedFromDecimal = "$eq.num.truncatedFromDecimal";
    /// <summary><c>Math.Clamp</c> and <c>decimal.Clamp</c> over a decimal, a minimum above the maximum refused (#1767).</summary>
    public const string DecClamp = "$eq.num.decClamp";
    /// <summary><c>Convert.To&lt;integer&gt;</c> of an <c>object</c>, by what it holds when the call runs.</summary>
    public const string IntegerFromObject = "$eq.num.integerFromObject";
    /// <summary><c>Convert.ToDouble</c> and <c>ToSingle</c> of an <c>object</c>, by what it holds when the call runs.</summary>
    public const string RealFromObject = "$eq.num.realFromObject";
    /// <summary><c>Convert.ToChar</c> of an integer: its code unit, in the char's range.</summary>
    public const string CharFrom = "$eq.num.charFrom";
    /// <summary><c>Convert.ToChar(string)</c>: a text of exactly one char.</summary>
    public const string CharFromText = "$eq.num.charFromText";
    /// <summary><c>Convert.ToChar</c> of an <c>object</c>, by what it holds when the call runs.</summary>
    public const string CharFromObject = "$eq.num.charFromObject";
    /// <summary><c>Convert.ToBoolean</c> of an <c>object</c>, by what it holds when the call runs.</summary>
    public const string BoolFromObject = "$eq.bool.fromObject";
    /// <summary>An explicit cast of a double or a float to an int, which saturates (#1015).</summary>
    public const string Saturate = "$eq.num.saturate";
    /// <summary>The same cast to a uint.</summary>
    public const string SaturateUnsigned = "$eq.num.saturateUnsigned";
    /// <summary>The same cast to a long or a ulong, a BigInt here.</summary>
    public const string SaturateLong = "$eq.num.saturateLong";
    /// <summary>The typed boundary: a server value (SSR state, a Server Action result) coerced
    /// ONCE to its runtime type, by the spec the compiler computed from the C# type.</summary>
    public const string Hydrate = "$eq.hydrate";

    /// <summary>Says how to build the types a module names where it holds a value as an <c>object</c> (<see cref="CodeGen.HeldTypes"/>).</summary>
    public const string HeldTypes = "$eq.heldTypes";
    /// <summary>The spec of a class that holds its own kind, which names itself.</summary>
    public const string NestedSpec = "$eq.nestedSpec";
    public const string Round = "$eq.math.round";
    /// <summary>MathF.Round's arithmetic: the scaling and the dividing back in single precision.</summary>
    public const string RoundSingle = "$eq.math.roundSingle";
    /// <summary>Round's overload with a mode and no digits, which reads the mode before the value.</summary>
    public const string RoundWithMode = "$eq.math.roundWithMode";
    /// <summary>MathF.Round's overload with a mode and no digits, in single precision.</summary>
    public const string RoundSingleWithMode = "$eq.math.roundSingleWithMode";
    /// <summary>Math.Pow, a whole power rounded once: an engine may multiply it out and round at every step.</summary>
    public const string Pow = "$eq.math.pow";
    /// <summary>Math.ScaleB: the power of two alone may be past what a double holds where the answer is not.</summary>
    public const string ScaleB = "$eq.math.scaleB";
    /// <summary>A checked arithmetic result — the value, or the OverflowException C# throws.</summary>
    public const string Checked = "$eq.num.checked";
    /// <summary>C#'s integer <c>/</c> for a width a plain number carries: the throws .NET throws for a
    /// zero divisor and for <c>int.MinValue / -1</c>.</summary>
    public const string IntDiv = "$eq.num.intDiv";
    /// <summary>C#'s integer <c>%</c>, with the same throws.</summary>
    public const string IntRem = "$eq.num.intRem";
    /// <summary>C#'s <c>/</c> for a long, with .NET's DivideByZeroException and OverflowException.</summary>
    public const string LongDiv = "$eq.num.longDiv";
    /// <summary>C#'s <c>%</c> for a long, with the same throws.</summary>
    public const string LongRem = "$eq.num.longRem";
    /// <summary>A long (a BigInt) as the single .NET's conversion answers: rounded ONCE, from all
    /// 64 bits, never through the double.</summary>
    public const string SingleFromLong = "$eq.num.singleFromLong";
    /// <summary>A float as text: the shortest decimal that reads back as the same single.</summary>
    public const string Single = "$eq.num.single";
    /// <summary>A double's text as .NET writes it: the shortest digits, in .NET's notation.</summary>
    public const string Double = "$eq.num.double";
    /// <summary><c>Convert.ToInt32(value, fromBase)</c> and its seven siblings: an integer read from
    /// text in base 2, 8, 10 or 16 as .NET reads it, a base other than 10 reading the type's bits.</summary>
    public const string FromBase = "$eq.num.fromBase";
    /// <summary><c>Convert.ToString(value, toBase)</c>: an integer written in base 2, 8, 10 or 16, a
    /// negative one as its bits in any base but 10.</summary>
    public const string ToBase = "$eq.num.toBase";
    /// <summary><c>Convert.ToBase64String</c>, every overload: the array, the offset, the length and the
    /// options, each <c>undefined</c> where the overload has none.</summary>
    public const string ToBase64String = "$eq.convert.toBase64String";
    /// <summary><c>Convert.ToBase64CharArray</c>: the characters written into the array handed over,
    /// and their count.</summary>
    public const string ToBase64CharArray = "$eq.convert.toBase64CharArray";
    /// <summary><c>Convert.ToHexString</c>, every overload: two uppercase digits a byte.</summary>
    public const string ToHexString = "$eq.convert.toHexString";
    /// <summary><c>Convert.ToHexStringLower</c>, every overload: two lowercase digits a byte.</summary>
    public const string ToHexStringLower = "$eq.convert.toHexStringLower";
    /// <summary>Substring that refuses an out-of-range index, the way .NET does.</summary>
    public const string Substring = "$eq.text.substring";
    /// <summary><c>char.IsWhiteSpace</c> over .NET's set, which JavaScript's <c>\s</c> is not: it leaves
    /// U+0085 NEXT LINE and takes U+FEFF. The runtime's <c>utils/white-space</c> keeps the one list.</summary>
    public const string IsWhiteSpace = "$eq.text.isWhiteSpace";
    /// <summary>Whether a string holds more than white space: <c>string.IsNullOrWhiteSpace</c> is its
    /// negation, reading its argument once, and a predicate that proves a string where it answers
    /// true and nothing where it answers false, as <c>[NotNullWhen(false)]</c> does in C#.</summary>
    public const string HasNonWhiteSpace = "$eq.text.hasNonWhiteSpace";
    /// <summary><c>string.Trim()</c> of .NET's white space.</summary>
    public const string Trim = "$eq.text.trim";
    /// <summary><c>string.TrimStart()</c> of .NET's white space.</summary>
    public const string TrimStart = "$eq.text.trimStart";
    /// <summary><c>string.TrimEnd()</c> of .NET's white space.</summary>
    public const string TrimEnd = "$eq.text.trimEnd";
    /// <summary><c>ToUpper</c>, <c>ToUpperInvariant</c> and <c>ToUpper(culture)</c> of a string and of a
    /// char, as .NET changes case: a code unit to one code unit, in the page's culture or, told so, the
    /// invariant one (#848, #725).</summary>
    public const string ToUpper = "$eq.text.toUpper";
    /// <summary><c>ToLower</c> and its overloads, as <see cref="ToUpper"/>.</summary>
    public const string ToLower = "$eq.text.toLower";
    /// <summary><c>string.Split</c> by one separator, a char or a string, with its count and its
    /// options: a null or an empty separator splits nothing.</summary>
    public const string StringSplit = "$eq.text.split";
    /// <summary><c>string.Split</c> by a set of separators, chars or strings, with its count and its
    /// options: the first in the set's order that matches at a place wins, and a null or an empty set
    /// is .NET's white space.</summary>
    public const string StringSplitAny = "$eq.text.splitAny";
    /// <summary>A dictionary's indexer read, which throws for a key that is not there.</summary>
    public const string MapGet = "$eq.mapGet";
    /// <summary>A dictionary's indexer write, through its <c>set</c>, answering the value written.</summary>
    public const string MapSet = "$eq.mapSet";
    /// <summary>LINQ Zip — pairs stop with the shorter sequence.</summary>
    public const string Zip = "$eq.zip";
    /// <summary>LINQ <c>Max</c>, by the ordering of the type it answers: an empty sequence of a value
    /// type throws, a NaN is passed over, a null is skipped.</summary>
    public const string LinqMax = "$eq.linq.max";
    /// <summary>LINQ <c>Min</c>, by the ordering of the type it answers: a NaN wins.</summary>
    public const string LinqMin = "$eq.linq.min";
    /// <summary><c>MaxBy</c>: the element of the greatest key, each key read once (<c>utils/linq.ts</c>).</summary>
    public const string LinqMaxBy = "$eq.linq.maxBy";
    /// <summary><c>MinBy</c>: the element of the least key, each key read once (<c>utils/linq.ts</c>).</summary>
    public const string LinqMinBy = "$eq.linq.minBy";
    /// <summary>LINQ <c>ToDictionary</c> into the runtime's dictionary class, refusing a null key and a
    /// key twice.</summary>
    public const string LinqToDictionary = "$eq.linq.toDictionary";
    /// <summary>LINQ <c>Average</c>, by the type of the values it means: a long's total exact, a
    /// nullable's over its values alone, an empty sequence refused where the answer is not nullable.</summary>
    public const string LinqAverage = "$eq.linq.average";
    /// <summary>LINQ <c>FirstOrDefault</c> with a default value, and a predicate or none.</summary>
    public const string LinqFirstOrDefault = "$eq.linq.firstOrDefault";
    /// <summary>LINQ <c>LastOrDefault</c> with a default value, and a predicate or none.</summary>
    public const string LinqLastOrDefault = "$eq.linq.lastOrDefault";
    /// <summary>LINQ <c>SingleOrDefault</c> with a default value, and a predicate or none.</summary>
    public const string LinqSingleOrDefault = "$eq.linq.singleOrDefault";
    /// <summary>LINQ <c>SequenceEqual</c>, element by element by the element type's default equality.</summary>
    public const string LinqSequenceEqual = "$eq.linq.sequenceEqual";
    /// <summary>LINQ <c>Zip</c> without a result selector: the pairs, or the triples, as arrays.</summary>
    public const string LinqZipTuples = "$eq.linq.zipTuples";

    /// <summary>A sequence as the array the lowered operators work on — see <c>seq</c> in utils/linq.ts.</summary>
    public const string LinqSeq = "$eq.linq.seq";

    /// <summary>A range of a string's or an array's chars, refused where it leaves its source:
    /// <c>new string(char[], int, int)</c> and <c>ToCharArray(int, int)</c>.</summary>
    public const string TextChars = "$eq.text.chars";

    /// <summary>The text of a part of an array of chars, its range refused as a <c>TextWriter</c> refuses it:
    /// <c>Console.Write(char[], int, int)</c>.</summary>
    public const string CharsWritten = "$eq.text.charsWritten";

    /// <summary>A sequence as a <c>foreach</c> enumerates it where its static type may hide a
    /// string: a string by its code units, anything else as it is.</summary>
    public const string LinqEnumerable = "$eq.linq.enumerable";

    /// <summary>A NEW array of a sequence's elements, as <c>ToList</c> and <c>ToArray</c> make.</summary>
    public const string LinqToArray = "$eq.linq.toArray";
    /// <summary>Where each text element (an extended grapheme cluster, UAX #29) of a string begins:
    /// <c>StringInfo.ParseCombiningCharacters</c>, answered by the platform's segmenter.</summary>
    public const string TextElementStarts = "$eq.text.textElementStarts";
    /// <summary>How many UTF-16 units the text element at an index spans:
    /// <c>StringInfo.GetNextTextElementLength</c>.</summary>
    public const string NextTextElementLength = "$eq.text.nextTextElementLength";
    /// <summary>A character's general category, as its <c>UnicodeCategory</c> member crosses:
    /// <c>CharUnicodeInfo.GetUnicodeCategory</c> and <c>char.GetUnicodeCategory</c>.</summary>
    public const string UnicodeCategory = "$eq.text.unicodeCategory";
    /// <summary>A value's text in a format C# names.</summary>
    public const string Format = "$eq.text.format";
    /// <summary>A value's own text, which C# gives no format (<c>utils/plain-text.ts</c>): it brings no formatter to the page.</summary>
    public const string PlainText = "$eq.text.plain";
    /// <summary>A text in a field of an alignment's width, as <c>{x,5}</c> writes it.</summary>
    public const string Aligned = "$eq.text.aligned";
    /// <summary>The record text .NET writes (<c>Color { R = 1, G = 2, B = 3, A = 4 }</c>) for a value the
    /// browser holds as plain data, and the empty string for a null one.</summary>
    public const string RecordText = "$eq.text.record";
    /// <summary>The members alone of a record's text (<c>R = 1, G = 2</c>), which a <c>PrintMembers</c> of the app's own
    /// is written beside.</summary>
    public const string MembersText = "$eq.text.members";
    /// <summary>The text of a value held as an interface of a collection's: what it was told, or one text of its own.</summary>
    public const string CollectionText = "$eq.text.collection";
    /// <summary>The method group <c>value.ToString</c> of a value the browser holds as plain data: a
    /// delegate writing <see cref="RecordText"/> of the value it was made with.</summary>
    public const string RecordTextGroup = "$eq.text.recordGroup";
    /// <summary>The text .NET writes for a value tuple (<c>(1, a)</c>), an array here, each element as
    /// its type writes it, and the empty string for a null one.</summary>
    public const string TupleText = "$eq.text.tuple";
    /// <summary>The method group <c>value.ToString</c> of a value tuple: a delegate writing
    /// <see cref="TupleText"/> of the value it was made with.</summary>
    public const string TupleTextGroup = "$eq.text.tupleGroup";

    /// <summary><c>KeyValuePair.ToString</c> (<c>utils/plain-text.ts</c>): <c>[key, value]</c>, each half as its
    /// type writes it.</summary>
    public const string PairText = "$eq.text.pair";

    /// <summary>The delegate of a <c>KeyValuePair</c>'s <c>ToString</c> method group, the
    /// <see cref="PairText"/> of the value it was made with.</summary>
    public const string PairTextGroup = "$eq.text.pairGroup";
    /// <summary>The method group <c>value.ToString</c> of a value whose text its type writes with no group of
    /// its own (an enum's member name, a type's name): a delegate writing the function handed second of the
    /// value it was made with.</summary>
    public const string TextGroup = "$eq.text.group";

    /// <summary>The text of an object of a generic type that says none of its own: the name of its type, with the arguments
    /// known where it is printed, and the empty string for a null one (#3313).</summary>
    public const string NamedText = "$eq.text.named";
    public const string StringFormat = "$eq.text.stringFormat";
    /// <summary><c>string.Compare</c> by a <c>StringComparison</c>: a null first, a culture comparison
    /// by the platform's collator, an ordinal one answering .NET's difference.</summary>
    public const string StringCompare = "$eq.text.compare";
    /// <summary><c>string.Compare</c> over two ranges in the current culture, clamped and checked as
    /// <c>CompareInfo</c> checks them.</summary>
    public const string StringCompareRange = "$eq.text.compareRange";
    /// <summary><c>string.Compare</c> over two ranges by a <c>StringComparison</c>, and
    /// <c>string.CompareOrdinal</c> over two ranges, whose checks run in their own order.</summary>
    public const string StringCompareRangeBy = "$eq.text.compareRangeBy";
    /// <summary><c>string.Equals(a, b, comparisonType)</c>.</summary>
    public const string StringEquals = "$eq.text.equals";
    /// <summary><c>string.Join(separator, value, startIndex, count)</c>: the range, checked.</summary>
    public const string StringJoinRange = "$eq.text.joinRange";
    /// <summary><c>string.Join</c> over any sequence or a params array: each value written as .NET's
    /// <c>ToString</c> writes it, by the conversion the compiler passes, and a null one as nothing.</summary>
    public const string StringJoin = "$eq.text.join";
    /// <summary>A string's own <c>StartsWith(value, comparisonType)</c>.</summary>
    public const string StringStartsWith = "$eq.text.startsWith";
    /// <summary>A string's own <c>EndsWith(value, comparisonType)</c>.</summary>
    public const string StringEndsWith = "$eq.text.endsWith";
    /// <summary>A string's own <c>IndexOf</c> by a comparison, with its start and count, and the char
    /// overload: the range checked as .NET checks it.</summary>
    public const string StringIndexOf = "$eq.text.indexOf";
    /// <summary>A string's own <c>LastIndexOf</c> by a comparison, with its start and count,
    /// normalized as .NET's <c>CompareInfo</c> normalizes them.</summary>
    public const string StringLastIndexOf = "$eq.text.lastIndexOf";
    /// <summary>A string's own <c>IndexOf(char, startIndex[, count])</c>: ordinal, the start and the
    /// count checked as .NET 10 checks a char's search.</summary>
    public const string StringIndexOfChar = "$eq.text.indexOfChar";
    /// <summary>A string's own <c>LastIndexOf(char, startIndex[, count])</c>: ordinal, -1 for an empty
    /// string, and a start that stands on a char of the string.</summary>
    public const string StringLastIndexOfChar = "$eq.text.lastIndexOfChar";
    /// <summary>A string's own <c>Contains(value, comparisonType)</c>, and the char overload.</summary>
    public const string StringContains = "$eq.text.contains";
    /// <summary>A string's own <c>Replace(oldValue, newValue[, comparisonType])</c>: the replacement
    /// is text, never a pattern.</summary>
    public const string StringReplace = "$eq.text.replace";
    /// <summary>A string's own <c>Equals(value, comparisonType)</c>: the static's rule, on an instance
    /// that must exist.</summary>
    public const string StringInstanceEquals = "$eq.text.instanceEquals";
    /// <summary>A string's own <c>CompareTo(strB)</c>: the current culture's comparison.</summary>
    public const string StringCompareTo = "$eq.text.compareTo";
    /// <summary><c>string.Format(CultureInfo.InvariantCulture, …)</c>: every placeholder in the
    /// invariant culture.</summary>
    public const string StringFormatInvariant = "$eq.text.stringFormatInvariant";
    /// <summary><c>string.Format</c> over an array handed whole, refused by its name when it is null, with
    /// <c>true</c> third for the invariant culture.</summary>
    public const string StringFormatArray = "$eq.text.stringFormatArray";
    /// <summary>A number on its way into <c>string.Format</c>, boxed with its .NET type
    /// (<see cref="Strategies.FormatKind"/>): a float writes its own digits, not those of the double
    /// underneath (#378), an integer rounds a formatted half away from zero (#393) and writes a
    /// negative one at its type's width under <c>X</c> (#445), and only an integer takes <c>D</c>,
    /// <c>X</c> and <c>B</c> (#455).</summary>
    public const string AsNumber = "$eq.text.asNumber";
    public const string StringBuilder = "$eq.text.stringBuilder";

    /// <summary><c>new CancellationTokenSource(delay?)</c> (<c>utils/cancellation.ts</c>).</summary>
    public const string CancellationSource = "$eq.cancellation.source";

    /// <summary><c>Task.Delay(delay, cancellationToken)</c> (<c>utils/cancellation.ts</c>): a <c>TimeSpan</c>
    /// or milliseconds, refused as .NET refuses them, and ended as cancelled by its token.</summary>
    public const string TaskDelay = "$eq.task.delay";

    /// <summary><c>Task.FromException</c> (<c>utils/cancellation.ts</c>): a task that ended faulted.</summary>
    public const string TaskFromException = "$eq.task.fromException";

    /// <summary><c>Task.FromCanceled</c> (<c>utils/cancellation.ts</c>): a task that ended canceled by a
    /// token that was, refused as .NET refuses one that was not.</summary>
    public const string TaskFromCanceled = "$eq.task.fromCanceled";

    /// <summary>The delegate of a method over a target (<c>utils/delegates.ts</c>): one function for a target
    /// and a method, so two delegates made over the same ones are equal, as .NET compares them.</summary>
    public const string DelegateBound = "$eq.delegates.bound";

    /// <summary>The delegate of a method no function of a twin stands for over a target (<c>utils/delegates.ts</c>), by the
    /// method's .NET signature: one for both, as <see cref="DelegateBound"/>'s is (#3329).</summary>
    public const string DelegateOf = "$eq.delegates.of";

    /// <summary>The delegate of such a static method (<c>utils/delegates.ts</c>), one for its .NET signature.</summary>
    public const string DelegateOfStatic = "$eq.delegates.ofStatic";

    /// <summary>A delegate built from another (<c>utils/delegates.ts</c>): one function for a source, a new
    /// one beside it, which the source is not equal to.</summary>
    public const string DelegateOver = "$eq.delegates.over";

    /// <summary><c>CancellationToken.None</c>, which is also <c>default(CancellationToken)</c>.</summary>
    public const string CancellationNone = "$eq.cancellation.none";

    /// <summary><c>new CancellationToken(canceled)</c>: the one cancelled token, or the one that never is.</summary>
    public const string CancellationToken = "$eq.cancellation.token";

    /// <summary><c>CancellationTokenSource.CreateLinkedTokenSource(…)</c>.</summary>
    public const string CancellationLinked = "$eq.cancellation.linked";

    /// <summary><c>default(CancellationTokenRegistration)</c>: the registration of nothing, whose token
    /// is <c>None</c>.</summary>
    public const string CancellationRegistration = "$eq.cancellation.registration";
    public const string DateTime = "$eq.time.dateTime";
    public const string TimeSpan = "$eq.time.timeSpan";
    public const string DateTimeOffset = "$eq.time.dateTimeOffset";
    /// <summary>An enum's text, as .NET writes it: a flags enum's set flags, a nullable one's null.</summary>
    public const string EnumText = "$eq.enums.text";

    /// <summary><c>Enum.Parse</c>, from the enum's shape (<c>utils/enums.ts</c>).</summary>
    public const string EnumParse = "$eq.enums.parse";

    /// <summary><c>Enum.TryParse</c>: the value, or undefined where .NET answers false.</summary>
    public const string EnumTryParse = "$eq.enums.tryParse";

    /// <summary><c>default(TEnum)</c>, as the browser holds it.</summary>
    public const string EnumZero = "$eq.enums.zero";

    /// <summary><c>Enum.GetNames</c>.</summary>
    public const string EnumNames = "$eq.enums.names";


    /// <summary><c>Enum.GetName</c>: the member's name for a value, or null.</summary>

    public const string EnumName = "$eq.enums.name";

    /// <summary>A cast from <c>object</c> to an enum: the boxed member, a boxed number's member, or
    /// .NET's refusal.</summary>
    public const string EnumUnbox = "$eq.enums.unbox";

    /// <summary><c>Enum.GetValues</c>.</summary>
    public const string EnumValues = "$eq.enums.values";

    /// <summary><c>Enum.IsDefined</c>.</summary>
    public const string EnumIsDefined = "$eq.enums.isDefined";

    /// <summary><c>HasFlag</c> where the value or the flag is held as <c>Enum</c>: both boxes asked (#2499).</summary>
    public const string EnumHasFlag = "$eq.enums.hasFlag";

    /// <summary><c>CompareTo</c> of a member held as <c>Enum</c>, or of a member or a float with a value held in a box: by
    /// the two boxes (#2499).</summary>
    public const string EnumCompareTo = "$eq.enums.compareTo";

    /// <summary>C# multicast delegates: `+=` composes an invocation list, `-=` drops the last
    /// occurrence. JavaScript has neither, and `+=` emitted literally is string concatenation.</summary>
    public const string CombineDelegate = "$eq.delegates.combine";
    public const string RemoveDelegate = "$eq.delegates.remove";

    /// <summary><c>target.Event += handler</c> where how the event is implemented is not known here: its
    /// add accessor where the twin wrote one, and its invocation list otherwise (#746).</summary>
    public const string AddToEvent = "$eq.delegates.addToEvent";

    /// <summary><c>target.Event -= handler</c>, by the same rule as <see cref="AddToEvent"/>.</summary>
    public const string RemoveFromEvent = "$eq.delegates.removeFromEvent";

    /// <summary>Lifted Nullable&lt;T&gt; arithmetic — <c>null</c> if either operand is null.</summary>
    public const string LiftArith = "$eq.nullable.arith";
    /// <summary>Lifted Nullable&lt;T&gt; relational — <c>false</c> if either operand is null.</summary>
    public const string LiftCmp = "$eq.nullable.cmp";
    /// <summary>A lifted Nullable&lt;T&gt; unary operator (<c>++</c>, <c>--</c>, <c>-</c>, <c>~</c>):
    /// <c>null</c> if the operand is null.</summary>
    public const string LiftUnary = "$eq.nullable.unary";
    /// <summary><c>Nullable&lt;T&gt;.Value</c>, and every unwrap C# applies through it: the value, or the
    /// <c>InvalidOperationException</c> .NET throws for an empty one.</summary>
    public const string NullableValue = "$eq.nullable.value";

    /// <summary>C#'s non-short-circuit <c>bool | bool</c> and <c>bool &amp; bool</c>: BOTH operands
    /// evaluated, in order, and a bool answered. JavaScript's <c>|</c>/<c>&amp;</c> answer a number,
    /// and <c>||</c>/<c>&amp;&amp;</c> skip the right side — neither is the C# operator.</summary>
    public const string LogicOr = "$eq.logic.or";
    public const string LogicAnd = "$eq.logic.and";

    /// <summary>C# <c>with</c> over a runtime VALUE TYPE (TypeStyle, ColorToken) — a hand-written
    /// twin has no generated <c>with</c>, and a spread would drop its prototype and its methods.</summary>
    public const string With = "$eq.withPatch";

    /// <summary>A generic record or struct built as the closed type C# names (<c>new Box&lt;int&gt;(1)</c>),
    /// marked with its type arguments, which its <c>equals</c> compares through <see cref="SameClosure"/>:
    /// one twin class serves every type argument, and <c>Box&lt;int&gt;</c> equalled <c>Box&lt;double&gt;</c> (#651).</summary>
    public const string Closing = "$eq.closing";

    /// <summary>The statics of a static generic class for one closed type (<c>Cache&lt;int&gt;</c>), an object
    /// made from the class once per closure, which its static members keep their state on: C# keeps one set
    /// of statics per closed type, and the twin, one class for every type argument, shared them (#1855).</summary>
    public const string Statics = "$eq.statics";

    /// <summary>Hands a derived type's first values to the constructor of the base that can read them (<see cref="HandedStarts"/>,
    /// #2772): the twin's class and a function that writes them on <c>this</c>. Answers what <see cref="StartsBack"/> takes.</summary>
    public const string StartsHand = "$eq.starts.hand";

    /// <summary>Takes back what <see cref="StartsHand"/> handed over, once the base's constructor returned or threw.</summary>
    public const string StartsBack = "$eq.starts.back";

    /// <summary>Writes what the derived types handed over on the instance: the instance, the class being built
    /// (<c>new.target</c>) and the class whose constructor asks.</summary>
    public const string StartsTake = "$eq.starts.take";

    /// <summary>A copy of a generic record or struct, marked as the value it copies was: a struct's
    /// <c>$clone</c> and a record's <c>with</c> build it without the constructor, and an unmarked copy
    /// of a boxed <c>Pair&lt;double&gt;</c> equalled a <c>Pair&lt;int&gt;</c> (#751).</summary>
    public const string ClosingLike = "$eq.closingLike";

    /// <summary>Whether two values of one generic record or struct are of one closed type; an unmarked
    /// value (built in generic code, or rebuilt from the wire) is not taken for another.</summary>
    public const string SameClosure = "$eq.sameClosure";

    /// <summary>A twin's JSON, as System.Text.Json writes the C# value: the twin's own properties, a
    /// property's store (<c>$name</c>) written under the property's name and read through it (#591).
    /// What a twin that keeps a store answers <c>toJSON</c> with.</summary>
    public const string Json = "$eq.json";
    /// <summary><c>(int)node</c>: a value read out of a <c>JsonNode</c>, which throws as .NET does for one of another kind and for a
    /// number the type does not hold. Three args: the node, .NET's name of the type, and whether a null is one of its values.</summary>
    public const string ReadNode = "$eq.readNode";

    /// <summary><c>node = 3</c>: the node a page makes from a value, which keeps .NET's name of the type it had (#3330). Two args: the
    /// value and the name.</summary>
    public const string NodeOf = "$eq.nodeOf";

    /// <summary><c>node["name"]</c> and <c>node[0]</c>: a member of the JSON, or null where it holds none of the name, and an item of an
    /// array (#3331).</summary>
    public const string NodeAt = "$eq.nodeAt";

    /// <summary><c>node["name"] = value</c>, which answers the value.</summary>
    public const string SetNode = "$eq.setNode";

    /// <summary>The text of a <c>JsonNode</c>: a text's own, the JSON of any other, and nothing for a null.</summary>
    public const string NodeText = "$eq.nodeText";

    /// <summary>A <c>JsonNode</c> on its way into <c>object</c>, which still writes its own text there.</summary>
    public const string HeldNode = "$eq.heldNode";

    /// <summary>The members of a <c>JsonObject</c>, each a pair of its name and its node.</summary>
    public const string NodeMembers = "$eq.nodeMembers";

    /// <summary>Structural (value) equality for records/structs/tuples — backs ==, Contains, Distinct.
    /// <c>new</c> because this table names JS HELPERS, and one of them is called what
    /// <c>object</c> calls a method — hiding it is the point, and saying so is what stops the
    /// warning travelling to everyone who builds this assembly.</summary>
    public new const string Equals = "$eq.equals";

    /// <summary>The method group <c>value.Equals</c> of a value the browser holds as plain data: a
    /// delegate comparing the value it was made with as <see cref="Equals"/> does.</summary>
    public const string EqualsGroup = "$eq.equalsGroup";

    /// <summary>An instance <c>Equals</c> whose receiver may be null, an anonymous object's: the receiver
    /// refused as .NET refuses a call through null, after the argument is evaluated, then compared by the
    /// comparison passed third, or found unequal where that is null, the other value being of another type.</summary>
    public const string EqualsInstance = "$eq.equalsInstance";

    /// <summary><c>Equals</c> on a value whose own <c>Equals(object)</c> the app may have written, as
    /// <c>Nullable&lt;T&gt;.Equals(object)</c> and the default comparers call it: a null equal only to a null and
    /// never asked, and otherwise the value's own <c>equals</c>, asked every time, a value compared with itself
    /// included, where <see cref="Equals"/> and <see cref="SameItem"/> answer it at their identity check. A value
    /// with no <c>equals</c> of its own is compared by the comparison passed third, <see cref="SameKey"/> where
    /// none is.</summary>
    public const string EqualsOwn = "$eq.equalsOwn";

    /// <summary><c>EqualityComparer&lt;T&gt;.Default.Equals</c> in generic code, which .NET settles at run time: the
    /// value's own <c>IEquatable&lt;T&gt;</c> where its twin answers it, and <see cref="EqualsOwn"/> otherwise, each
    /// asked every time.</summary>
    public const string EqualsOwnGeneric = "$eq.equalsOwnGeneric";

    /// <summary>The receiver of an instance call that has no helper of its own, refused as .NET refuses a
    /// call through null (<c>NullReferenceException</c>), and handed on otherwise.</summary>
    public const string Receiver = "$eq.receiver";

    /// <summary>The instance a method group of a method .NET calls directly is made over, refused where the
    /// delegate is made when it is null (<c>ArgumentException</c>), as .NET's delegate constructor refuses it.</summary>
    public const string DelegateTarget = "$eq.delegateTarget";

    /// <summary><c>GetHashCode()</c> by .NET's contract: values <see cref="Equals"/> finds equal hash
    /// equal, and a value with its own <c>getHashCode</c> answers it.</summary>
    public const string Hash = "$eq.hash.of";

    /// <summary>An instance <c>GetHashCode()</c> on a receiver that may be null: its hash, and the
    /// refusal .NET's <c>NullReferenceException</c> is where it is null.</summary>
    public const string HashInstance = "$eq.hash.instance";

    /// <summary>The method group <c>value.GetHashCode</c>: a delegate over the receiver, refused where
    /// the delegate is made when the receiver is null; a second argument of <c>true</c> hashes an
    /// array's identity.</summary>
    public const string HashGroup = "$eq.hash.group";

    /// <summary><c>HashCode.Combine(…)</c>: the values' hashes, combined in order.</summary>
    public const string HashCombine = "$eq.hash.combine";

    /// <summary><c>object.GetHashCode()</c> for a class that does not override it: its identity's.</summary>
    public const string HashIdentity = "$eq.hash.identity";

    /// <summary><c>ValueType.GetHashCode()</c>, a struct's members, which its override reaches through
    /// <c>base</c> without calling itself back.</summary>
    public const string HashFields = "$eq.hash.fields";

    /// <summary><c>Guid.Parse</c>: the canonical text, or .NET's refusal.</summary>
    public const string GuidParse = "$eq.guid.parse";

    /// <summary><c>new Guid(string)</c>: as <see cref="GuidParse"/>, a null refused by the
    /// constructor's own parameter name, <c>g</c>.</summary>
    public const string GuidOf = "$eq.guid.of";

    /// <summary><c>Guid.TryParse</c>: the canonical text, or undefined where .NET answers false.</summary>
    public const string GuidTryParse = "$eq.guid.tryParse";

    /// <summary><c>new object()</c>: an identity of its own, which a plain <c>{}</c> is not here, being
    /// an anonymous type compared by its members.</summary>
    public const string NewObject = "$eq.newObject";

    /// <summary>A <c>lock</c> statement's gate, evaluated once and refused when null.</summary>
    public const string LockGate = "$eq.lockGate";

    /// <summary>Membership over a collection whose runtime shape is not knowable statically —
    /// an <c>IReadOnlyCollection&lt;T&gt;</c> is a Set as readily as an array.</summary>
    public const string Contains = "$eq.collections.contains";

    /// <summary><c>HashSet&lt;T&gt;.Add</c>, which answers whether the value was NEW — a JS
    /// <c>Set.add</c> returns the set, so the toggle idiom silently stops removing.</summary>
    public const string SetAdd = "$eq.collections.setAdd";

    /// <summary><c>new HashSet&lt;T&gt;(…)</c>: the runtime's set, its elements found by the element
    /// type's equality and held by slot as .NET's are (#438, #531). Args: the equality, then what the
    /// constructor is handed, if anything.</summary>
    public const string HashSet = "$eq.collections.hashSet";
    /// <summary>A set an initializer or a collection expression builds: made empty, each element added.
    /// Args: the elements, then the equality where it is not identity.</summary>
    public const string HashSetOf = "$eq.collections.hashSetOf";
    /// <summary>A tuple's <c>Equals</c>, generated from its element types' equalities (#425).</summary>
    public const string TupleEquality = "$eq.collections.tupleEquality";
    /// <summary>An anonymous type's <c>Equals</c>, generated from its members' equalities.</summary>
    public const string MemberEquality = "$eq.collections.memberEquality";

    /// <summary><c>List&lt;T&gt;.IndexOf</c> and its ranges, by the element type's equality (#425).</summary>
    public const string ListIndexOf = "$eq.collections.indexOf";
    /// <summary><c>List&lt;T&gt;.LastIndexOf</c> and its ranges, by the element type's equality.</summary>
    public const string ListLastIndexOf = "$eq.collections.lastIndexOf";
    /// <summary><c>Array.IndexOf</c> and its ranges, by the element type's equality.</summary>
    public const string ArrayIndexOf = "$eq.collections.arrayIndexOf";
    /// <summary><c>Array.LastIndexOf</c> and its ranges, by the element type's equality.</summary>
    public const string ArrayLastIndexOf = "$eq.collections.arrayLastIndexOf";
    /// <summary><c>List&lt;T&gt;.Find</c>: the first match, or the element type's default (#488).</summary>
    public const string ListFind = "$eq.collections.find";
    /// <summary><c>List&lt;T&gt;.FindLast</c>: the last match, or the element type's default.</summary>
    public const string ListFindLast = "$eq.collections.findLast";
    /// <summary><c>List&lt;T&gt;.FindIndex</c> over a range, checked as .NET checks it.</summary>
    public const string ListFindIndex = "$eq.collections.findIndex";
    /// <summary><c>List&lt;T&gt;.FindLastIndex</c> over a range, checked as .NET checks it.</summary>
    public const string ListFindLastIndex = "$eq.collections.findLastIndex";
    /// <summary><c>Array.Find</c>, which refuses a null array first.</summary>
    public const string ArrayFind = "$eq.collections.arrayFind";
    /// <summary><c>Array.FindLast</c>.</summary>
    public const string ArrayFindLast = "$eq.collections.arrayFindLast";
    /// <summary><c>Array.FindIndex</c> and its ranges.</summary>
    public const string ArrayFindIndex = "$eq.collections.arrayFindIndex";
    /// <summary><c>Array.FindLastIndex</c> and its ranges.</summary>
    public const string ArrayFindLastIndex = "$eq.collections.arrayFindLastIndex";
    /// <summary><c>List&lt;T&gt;.AddRange</c>: one element at a time, where a spread passed an engine's cap on a
    /// call's arguments, a null collection refused (#1060).</summary>
    public const string ListAddRange = "$eq.collections.addRange";
    /// <summary><c>List&lt;T&gt;.InsertRange</c>: as <see cref="ListAddRange"/>, the index checked as .NET checks it.</summary>
    public const string ListInsertRange = "$eq.collections.insertRange";
    /// <summary>LINQ's operators as .NET runs them (<c>utils/query.ts</c>): each checks its arguments when it is
    /// called and reads its source one element at a time when it is walked (#685).</summary>
    public const string Query = "$eq.query";
    /// <summary>A walk over a <c>List&lt;T&gt;</c> that compares the list's version at every step, as .NET's
    /// enumerator does (#863).</summary>
    public const string ListWalk = "$eq.collections.listWalk";
    /// <summary>The walk a <c>foreach</c> takes over a sequence held as an interface a list answers to, or as a
    /// class derived from a list: a list's own walk when the value is one, the sequence as it is otherwise (#863).</summary>
    public const string SequenceWalk = "$eq.collections.sequenceWalk";
    /// <summary><c>List&lt;T&gt;.Add</c>: appends and moves the version.</summary>
    public const string ListAdd = "$eq.collections.listAdd";
    /// <summary><c>List&lt;T&gt;.Clear</c>: empties the list and moves the version.</summary>
    public const string ListClear = "$eq.collections.listClear";
    /// <summary><c>List&lt;T&gt;</c>'s indexer written: the index checked, the version moved.</summary>
    public const string ListSet = "$eq.collections.listSet";
    /// <summary>An element of a <c>T[]</c> written, the position checked once the value ran (#2886).</summary>
    public const string ArraySet = "$eq.collections.arraySet";
    /// <summary>A position as a place a <c>T[]</c> has, checked before the value of the write that names it (#2886).</summary>
    public const string ArrayIndex = "$eq.collections.arrayIndex";
    /// <summary><c>List&lt;T&gt;.ForEach</c>: refuses a change the action makes, as .NET's does.</summary>
    public const string ListForEach = "$eq.collections.listForEach";
    /// <summary><c>List&lt;T&gt;.Insert</c> and <c>IList&lt;T&gt;.Insert</c>: the index checked as .NET checks it (#1160).</summary>
    public const string ListInsert = "$eq.collections.listInsert";

    /// <summary>A <c>T[]</c> on its way behind <c>ICollection&lt;T&gt;</c> or <c>IList&lt;T&gt;</c> (<c>utils/view.ts</c>),
    /// which refuses a change of its size from then on, as .NET's array does.</summary>
    public const string FixedSize = "$eq.collections.fixedSize";

    /// <summary>A boxing conversion of an enum member, a float or a char into <c>object</c>, <c>ValueType</c>, <c>Enum</c> or an
    /// interface, the box carrying the type its answers depend on (#552, #768, #954, #2499, #3169).</summary>
    public const string Box = "$eq.box";

    /// <summary>An unboxing to a primitive value type, which refuses a box of another type and a value that cannot be
    /// one (#2488).</summary>
    public const string Unbox = "$eq.unbox";

    /// <summary>An unboxing to a struct or a record struct of the app's, which refuses anything but an instance of its
    /// twin (#2488).</summary>
    public const string UnboxTo = "$eq.unboxTo";

    /// <summary>An unboxing to a value tuple or a pair, by the test of its items' types, each out of its box (#3169).</summary>
    public const string UnboxTuple = "$eq.unboxTuple";

    /// <summary>Whether an item of a tuple that is unboxed may be one of the type named, by its box where it has one (#3169).</summary>
    public const string IsItemOf = "$eq.isItemOf";

    /// <summary>A value out of the box it may be in, for a cast to a type parameter, which JavaScript does not hand the type to (#3169).</summary>
    public const string UnboxAny = "$eq.unboxAny";

    /// <summary>A sequence converted to a face that says nothing of what it holds, which keeps the box each element is handed over in
    /// (#3169).</summary>
    public const string BoxingItems = "$eq.boxingItems";

    /// <summary>A collection handed on as a sequence of a base of what it holds, which keeps the name of the type it is a collection of:
    /// LINQ's <c>Contains</c> asks an <c>ICollection&lt;T&gt;</c> of the type asked alone (#3315).</summary>
    public const string SequenceOf = "$eq.sequenceOf";

    /// <summary>A tuple or a pair on its way into an <c>object</c>, with the places of the items that went into a box with it (#3169).</summary>
    public const string BoxedAt = "$eq.boxedAt";

    /// <summary>Whether a value held as <c>object</c> is a value tuple of so many items (#3169).</summary>
    public const string IsTuple = "$eq.isTuple";

    /// <summary>Whether a value held as <c>object</c> is a <c>KeyValuePair</c> (#3169).</summary>
    public const string IsPair = "$eq.isPair";

    /// <summary><c>o is Tone</c>, <c>o is float</c> and <c>o is char</c> over a value held as <c>object</c>.</summary>
    public const string IsBox = "$eq.isBox";

    /// <summary>A list or an array converted to <c>object</c> or an interface, compared and hashed by its
    /// identity from then on (#954).</summary>
    public const string Reference = "$eq.reference";

    /// <summary>An object of a generic type converted to a base, an interface or <c>object</c>, which keeps the name .NET writes for
    /// it, its type arguments included (#3313).</summary>
    public const string Named = "$eq.named";

    /// <summary>What an object of a generic type answers its <c>ToString</c> with: the name it was given (<see cref="Named"/>).</summary>
    public const string NameOf = "$eq.nameOf";

    /// <summary>A value on its way into <c>object</c> with the text .NET writes for it, which only its static type says.</summary>
    public const string Held = "$eq.held";

    /// <summary>An anonymous object, never equal to a value held as data of the same members (#742).</summary>
    public const string Anonymous = "$eq.anonymous";

    /// <summary><c>ICollection&lt;T&gt;.IsReadOnly</c>, of what the interface holds when the code runs.</summary>
    public const string CollectionIsReadOnly = "$eq.collections.isReadOnly";

    /// <summary>A culture's <c>NumberFormatInfo</c>, the page's or (handed true) the invariant one's: the
    /// object the culture travels as, under .NET's names (#1765).</summary>
    public const string NumberFormat = "$eq.text.numberFormat";
    /// <summary>A culture's <c>DateTimeFormatInfo</c>, the page's or (handed true) the invariant one's: the object the
    /// culture travels as, whose separators are read by .NET's names (#1969).</summary>
    public const string DateTimeFormat = "$eq.text.dateTimeFormat";
    /// <summary>A culture's <c>TextInfo</c>, the page's or (handed true) the invariant one's: the object the culture
    /// travels as, whose list separator is read by .NET's name.</summary>
    public const string TextInfo = "$eq.text.textInfo";
    /// <summary><c>List&lt;T&gt;.RemoveAt</c> and <c>IList&lt;T&gt;.RemoveAt</c>: the index checked as .NET checks it (#1160).</summary>
    public const string ListRemoveAt = "$eq.collections.listRemoveAt";
    /// <summary><c>List&lt;T&gt;.RemoveRange</c>: the range checked as .NET checks it (#1160).</summary>
    public const string ListRemoveRange = "$eq.collections.listRemoveRange";
    /// <summary><c>List&lt;T&gt;.GetRange</c>: a new list of the range, checked as .NET checks it (#1160).</summary>
    public const string ListGetRange = "$eq.collections.listGetRange";
    /// <summary><c>List&lt;T&gt;.RemoveAll</c>: .NET's single pass, answering how many it removed.</summary>
    public const string ListRemoveAll = "$eq.collections.removeAll";
    /// <summary><c>List&lt;T&gt;.CopyTo(array)</c> and <c>CopyTo(array, arrayIndex)</c>, into the array handed.</summary>
    public const string ListCopyTo = "$eq.collections.copyTo";
    /// <summary><c>List&lt;T&gt;.CopyTo(index, array, arrayIndex, count)</c>.</summary>
    public const string ListCopyRangeTo = "$eq.collections.copyRangeTo";
    /// <summary>A type's default comparer for a sort or a search: its ordering and .NET's helper for it.</summary>
    public const string SortOrder = "$eq.collections.order";
    /// <summary>A <c>StringComparer</c> handed to a sort or a search, by its <c>StringComparison</c>.</summary>
    public const string StringOrder = "$eq.collections.stringOrder";
    /// <summary><c>IComparable&lt;T&gt;.CompareTo</c>, of a value whose own type says how it compares.</summary>
    public const string ComparedTo = "$eq.collections.comparedTo";
    /// <summary>An <c>IComparer&lt;T&gt;</c> value handed to a sort or a search, or the default for a null one.</summary>
    public const string ComparerOrder = "$eq.collections.comparerOrder";
    /// <summary>What LINQ's <c>Contains</c> asks of each element: whether an <c>IEqualityComparer&lt;T&gt;</c>, or the type's default for a null one, finds it equal to the value.</summary>
    public const string EqualTo = "$eq.collections.equalTo";
    /// <summary>A <c>StringComparer</c> as an equality comparer, by its <c>StringComparison</c>.</summary>
    public const string StringEquality = "$eq.collections.stringEquality";
    /// <summary><c>EqualityComparer&lt;T&gt;.Create(equals, getHashCode)</c>.</summary>
    public const string CreatedEquality = "$eq.collections.createdEquality";
    /// <summary><c>List&lt;T&gt;.Sort()</c>, <c>Sort(IComparer)</c> and <c>Sort(index, count, IComparer)</c>: .NET's introsort.</summary>
    public const string ListSort = "$eq.collections.listSort";
    /// <summary><c>List&lt;T&gt;.Sort(Comparison)</c>.</summary>
    public const string ListSortBy = "$eq.collections.listSortBy";
    /// <summary><c>Array.Sort(array)</c>, <c>(array, IComparer)</c> and <c>(array, index, length, IComparer)</c>.</summary>
    public const string ArraySort = "$eq.collections.arraySort";
    /// <summary><c>Array.Sort(array, Comparison)</c>.</summary>
    public const string ArraySortBy = "$eq.collections.arraySortBy";
    /// <summary><c>List&lt;T&gt;.Reverse()</c> and <c>Reverse(index, count)</c>: in place, the range checked (#1076).</summary>
    public const string ListReverse = "$eq.collections.listReverse";
    /// <summary><c>Array.Reverse(array)</c> and <c>Reverse(array, index, length)</c>: in place, a null array refused.</summary>
    public const string ArrayReverse = "$eq.collections.arrayReverse";
    /// <summary><c>Array.Clear(array)</c> and <c>Clear(array, index, length)</c>: each element its type's default again,
    /// in place, the range checked (#2666).</summary>
    public const string ArrayClear = "$eq.collections.arrayClear";
    /// <summary><c>Array.Resize(ref array, newSize)</c>: the array the variable holds from then on (#2693).</summary>
    public const string ArrayResize = "$eq.collections.arrayResize";
    /// <summary><c>List&lt;T&gt;.BinarySearch</c>: .NET's midpoint, the complement of the insertion point for a miss.</summary>
    public const string ListBinarySearch = "$eq.collections.binarySearch";

    /// <summary><c>List&lt;T&gt;.Remove</c>: takes out the first item <c>EqualityComparer&lt;T&gt;.Default</c>
    /// finds equal to the value, and answers whether there was one (#400).</summary>
    public const string ListRemove = "$eq.collections.remove";

    /// <summary><c>ICollection&lt;T&gt;.Add</c>, as the collection the interface holds when the call runs
    /// adds: an array appends, a set adds a value it lacks, a linked list adds last, a dictionary adds the
    /// pair, and a twin calls its own <c>add</c> (#593).</summary>
    public const string CollectionAdd = "$eq.collections.add";

    /// <summary><c>ICollection&lt;T&gt;.Clear</c>, as the collection the interface holds when the call runs
    /// empties itself (#593).</summary>
    public const string CollectionClear = "$eq.collections.clear";

    /// <summary>A list face's indexer read (<c>IList&lt;T&gt;</c>, <c>IReadOnlyList&lt;T&gt;</c>), for the
    /// list the face holds when it runs: an array's subscript, a twin's <c>item</c> (#586).</summary>
    public const string ListItem = "$eq.collections.item";

    /// <summary>A list face's indexer write, an array's subscript or a twin's <c>setItem</c>, which answers
    /// the value written, as C#'s assignment does (#586).</summary>
    public const string ListSetItem = "$eq.collections.setItem";

    /// <summary>The indexer read of an <c>IList</c>, whose element is an <c>object</c>, in its box where the list holds what is boxed (#3169).</summary>
    public const string ListItemOfAny = "$eq.collections.itemOfAny";

    /// <summary>The indexer write of an <c>IList</c>, which leaves in the list what it holds: a char in a list of chars, in no box (#3169).</summary>
    public const string ListSetItemOfAny = "$eq.collections.setItemOfAny";

    /// <summary><c>new List&lt;T&gt;(collection)</c>: the array of what the collection enumerates, a string's
    /// UTF-16 chars, and a null collection refused by its name, as .NET refuses it (#726).</summary>
    public const string ListCopy = "$eq.collections.listCopy";

    /// <summary><c>new List&lt;T&gt;(capacity)</c>'s check, which refuses a negative capacity in .NET's words:
    /// the capacity is evaluated where C# evaluates it, before the list's elements, and sizes nothing.</summary>
    public const string ListCapacity = "$eq.collections.listCapacity";

    /// <summary><c>EqualityComparer&lt;T&gt;.Default</c> for a type compared by reference or by its own
    /// <c>Equals</c>: identity, NaN equal to NaN, and a twin's own <c>equals</c>.</summary>
    public const string SameItem = "$eq.collections.sameItem";

    /// <summary><c>EqualityComparer&lt;T&gt;.Default</c> for a type that does not decide (<c>object</c>,
    /// an interface, a type parameter): a twin's own <c>equals</c>, a tuple's or an anonymous type's
    /// members, and identity for anything else.</summary>
    public const string SameKey = "$eq.collections.sameKey";

    /// <summary>An interface's typed <c>Equals</c>, called or made a delegate of, by the contract the call binds:
    /// the method a twin's <c>static $equatable</c> maps it to, which decides a null argument itself
    /// (<c>utils/key-equality.ts</c>).</summary>
    public const string EquatableCall = "$eq.collections.equatableCall";

    /// <summary><c>EqualityComparer&lt;T&gt;.Default</c> for a type that answers <c>IEquatable&lt;T&gt;</c> with a typed
    /// <c>Equals</c> of the app's own: a null equal only to a null, and two values by that method.</summary>
    public const string Equatable = "$eq.collections.equatable";

    /// <summary><c>EqualityComparer&lt;T&gt;.Default</c> for a type parameter, which .NET settles at run time: the
    /// value's own <c>IEquatable&lt;T&gt;</c>, and what it turns out to be otherwise.</summary>
    public const string SameGeneric = "$eq.collections.sameGeneric";

    /// <summary>A <c>KeyValuePair&lt;K, V&gt;</c>'s comparer, from each half's (#421).</summary>
    public const string PairComparer = "$eq.collections.pairComparer";

    /// <summary>The container, for a constructor dependency — the browser's ActivatorUtilities.</summary>
    public const string ResolveService = "$eq.services.resolve";

    /// <summary>Registers a service the app registered when nothing has yet, and answers its key: what
    /// a resolution of an app's own service names in the browser (<see cref="BrowserServices"/>).</summary>
    public const string ProvideService = "$eq.services.provide";

    /// <summary>How many a collection holds, whichever shape it turned out to be.</summary>
    public const string Count = "$eq.collections.count";

    /// <summary>The dictionary behind an <c>IDictionary</c> or an <c>IReadOnlyDictionary</c>: the runtime's as it is, and one of the
    /// app's through its own members (#3288).</summary>
    public const string DictionaryOf = "$eq.collections.dictionaryOf";

    /// <summary><c>TryGetValue(key, out value)</c> of either.</summary>
    public const string TryGetValue = "$eq.collections.tryGetValue";

    /// <summary><c>CollectionExtensions.GetValueOrDefault</c> of either.</summary>
    public const string ValueOrDefault = "$eq.collections.valueOrDefault";

    /// <summary><c>CollectionExtensions.Remove(key, out value)</c> of either.</summary>
    public const string RemoveValue = "$eq.collections.removeValue";

    /// <summary>Factory for a dictionary (<c>Dictionary&lt;K, V&gt;</c> and its interfaces), held by slot
    /// as .NET's is, its keys found by value when its second argument says so.</summary>
    public const string Dictionary = "$eq.collections.dictionary";

    /// <summary><c>new KeyValuePair&lt;K, V&gt;(key, value)</c> and <c>KeyValuePair.Create</c>: the pair a
    /// dictionary yields, which destructures as <c>[key, value]</c> and reads <c>.key</c> and <c>.value</c>.</summary>
    public const string Pair = "$eq.collections.pair";

    /// <summary><c>new T[a, b]</c>: a rectangular array of the sizes it is handed, each element built by the
    /// function beside them.</summary>
    public const string Rectangular = "$eq.collections.rectangular";

    /// <summary><c>new T[,] { … }</c>: a rectangular array of the lengths it is handed over its elements, row
    /// after row.</summary>
    public const string RectangularOf = "$eq.collections.rectangularOf";

    /// <summary>Factory for a value-sorted set (<c>SortedSet&lt;T&gt;</c>).</summary>
    public const string SortedSet = "$eq.collections.sortedSet";
    /// <summary>Factory for a key-sorted dictionary (<c>SortedDictionary&lt;K, V&gt;</c>).</summary>
    public const string SortedDictionary = "$eq.collections.sortedDictionary";
    /// <summary>Factory for a key-sorted list (<c>SortedList&lt;K, V&gt;</c>).</summary>
    public const string SortedList = "$eq.collections.sortedList";

    /// <summary><c>new T(message)</c> for an exception type: a JavaScript Error carrying T and every type
    /// it derives from, the most derived first, as T's symbol says. Two args: the chain, the message.</summary>
    public const string ExceptionCreate = "$eq.exceptions.create";

    /// <summary>An exception of a type the runtime throws itself, by its full name, for a lowering that
    /// throws on .NET's behalf. Two args: the type, the message.</summary>
    public const string ExceptionOf = "$eq.exceptions.of";

    /// <summary>The class the twin of an exception class of the app's extends where its base is not the
    /// app's (#611): the browser's Error, carrying the .NET types the twin's <c>static $types</c> says.
    /// Its constructor is System.Exception's: the message, the inner exception.</summary>
    public const string ExceptionBase = "$eq.exceptions.Exception";

    /// <summary>A construction of a constructed generic exception class of the app's, which hands its base
    /// the types the construction is, which its twin's <c>$types</c> cannot say, before the constructor's
    /// body runs. Args: the class, the types, then the constructor's own arguments.</summary>
    public const string ExceptionConstruct = "$eq.exceptions.construct";

    /// <summary>Whether a value is of an exception type, by the type's full name: the test a typed
    /// <c>catch</c>, a type pattern and an <c>as</c> write.</summary>
    public const string ExceptionIs = "$eq.exceptions.is";

    /// <summary>The argument guards of .NET's argument exceptions, one function per method, named as the
    /// method in camelCase (<c>$eq.guard.throwIfNegative</c>): the arguments in parameter order, then
    /// what the compiler hands of the type, its equality or its ordering, and its text.</summary>
    public const string Guard = "$eq.guard";

    /// <summary><c>value.GetType()</c> as a runtime type the comparison reads, refused through null.</summary>
    public const string TypesOf = "$eq.types.of";

    /// <summary><c>typeof(X)</c> of a class twin, closed over the type arguments C# names.</summary>
    public const string TypesNamed = "$eq.types.named";

    /// <summary>Whether two runtime types are one, as <c>Type</c>'s <c>==</c> answers it.</summary>
    public const string TypesSame = "$eq.types.same";

    /// <summary>Whether a value implements an interface, by the <c>static $interfaces</c> its class's twin declares
    /// (<see cref="Strategies.InterfaceTests"/>, #1464).</summary>
    public const string TypesImplements = "$eq.types.implements";

    /// <summary>Whether a value says it is the .NET type of this name, one the browser holds as an object of the runtime's
    /// (<see cref="Strategies.TypesTheirValuesSay"/>, #3163).</summary>
    public const string TypesIs = "$eq.types.is";

    /// <summary>A <c>throw</c> expression: throws its one argument, which is evaluated where C#
    /// evaluates the exception, in the caller's own function.</summary>
    public const string Raise = "$eq.exceptions.raise";

    /// <summary>What a <c>throw</c> statement throws when its exception may be null: the exception, or the
    /// NullReferenceException the CLR throws in its place.</summary>
    public const string Thrown = "$eq.exceptions.thrown";

    /// <summary>The TypeInitializationException a type whose static initializers or static constructor
    /// threw throws on every use from then on, the first included. Two args: the type's full name, and
    /// the exception the initializer threw, its InnerException.</summary>
    public const string TypeInitialization = "$eq.exceptions.typeInitialization";

    /// <summary>An exception filter, <c>when (…)</c>: the filter's answer, or false where it throws, as
    /// .NET answers it. One arg: the filter, as a function.</summary>
    public const string ExceptionFilter = "$eq.exceptions.filter";

    /// <summary>What the console is handed for an exception: itself, whose stack the browser's tools show, or the text it writes of
    /// its own.</summary>
    public const string ExceptionShown = "$eq.exceptions.shown";

    /// <summary><c>Enumerable.Range(start, count)</c>, its arguments evaluated once.</summary>
    public const string LinqRange = "$eq.linq.range";

    /// <summary>The JavaScript iterator a twin's <c>[Symbol.iterator]</c> hands out, walking the enumerator
    /// its type's own <c>GetEnumerator()</c> returns (#612). One arg: the enumerator.</summary>
    public const string LinqIterate = "$eq.linq.iterate";

    /// <summary><c>Enumerable.Repeat(element, count)</c>: the one element, count times.</summary>
    public const string LinqRepeat = "$eq.linq.repeat";
}
