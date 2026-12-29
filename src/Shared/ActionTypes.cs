using System;
using System.Collections.Generic;
using System.Reflection;

namespace eQuantic.UI;

/// <summary>
/// The types of .NET's own a Server Action may take: each one crosses whole, from the browser to the server and back. An enum
/// and an array are taken too, and a generic one here is taken where each of its type arguments is.
///
/// <para>
/// ONE list, which the endpoint reads before it reads an argument and eqc reads where the action is declared. The endpoint's
/// was its own and eqc knew nothing of it, so an action that took a <c>DateOnly</c> built, and every call of it was refused
/// (#3166). It is a security boundary, so a type enters it by name, with a test that it crosses, and never by a rule that
/// would let in a type nobody looked at. A type of any other assembly is the endpoint's to answer for, by the
/// assemblies the app scans and opts in.
/// </para>
/// </summary>
internal static class ActionTypes
{
    /// <summary>
    /// Whether the list alone answers for a type of <paramref name="assembly"/>, which is .NET's base library: the core library, and
    /// the assemblies its Uri, its collections and its numbers are in. An app opts in the assembly of its models, and one of these
    /// holds every type of the framework's, so a type of theirs is taken by its name here and by nothing the app says.
    /// </summary>
    internal static bool AnswersFor(Assembly assembly) =>
        assembly == typeof(object).Assembly || assembly == typeof(Uri).Assembly || assembly == typeof(SortedSet<>).Assembly
        || assembly == typeof(System.Numerics.BigInteger).Assembly;

    /// <summary>The values among them, which JSON writes as one token: a number, a text, a date. A value held as an <c>object</c> crosses
    /// as one of these by its name too (<see cref="HeldPositions"/>), so a value that joins the list crosses both ways.</summary>
    internal static readonly IReadOnlyList<Type> Values =
    [
        typeof(bool), typeof(char), typeof(string),
        typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong),
        typeof(float), typeof(double), typeof(decimal),
        typeof(DateTime), typeof(DateTimeOffset), typeof(DateOnly), typeof(TimeOnly), typeof(TimeSpan),
        typeof(Guid), typeof(Uri), typeof(Version),
    ];

    internal static readonly IReadOnlyList<Type> OfThePlatform =
    [
        .. Values,
        typeof(Nullable<>), typeof(KeyValuePair<,>),
        typeof(ValueTuple<>), typeof(ValueTuple<,>), typeof(ValueTuple<,,>), typeof(ValueTuple<,,,>), typeof(ValueTuple<,,,,>),
        typeof(ValueTuple<,,,,,>), typeof(ValueTuple<,,,,,,>), typeof(ValueTuple<,,,,,,,>),
        typeof(IEnumerable<>), typeof(ICollection<>), typeof(IReadOnlyCollection<>),
        typeof(List<>), typeof(IList<>), typeof(IReadOnlyList<>),
        typeof(HashSet<>), typeof(ISet<>), typeof(SortedSet<>),
        typeof(Queue<>), typeof(Stack<>), typeof(LinkedList<>),
        typeof(Dictionary<,>), typeof(IDictionary<,>), typeof(IReadOnlyDictionary<,>), typeof(SortedDictionary<,>), typeof(SortedList<,>),
    ];
}
