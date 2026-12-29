using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The one list of what a Server Action may take of .NET's own (#3166), against what the wire carries: every type of the
/// base library System.Text.Json reads as one value or as a collection, with the wire's own options, is on the list, or here
/// with the reason it is not. A type a later .NET brings fails this until it is one or the other. The base library is the
/// assemblies the list answers for; one of any other assembly, a <c>JsonElement</c> or an <c>ImmutableList</c>, is the app's to opt in.
/// </summary>
public class ActionTypesTests
{
    private const string SaysNothingOfWhatItHolds = "it says nothing of what it holds, which the server settles before it reads what a browser sent: take the type it is";

    private static readonly Dictionary<Type, string> LeftOut = new()
    {
        [typeof(object)] = SaysNothingOfWhatItHolds,
        [typeof(System.Collections.IEnumerable)] = SaysNothingOfWhatItHolds,
        [typeof(System.Collections.ICollection)] = SaysNothingOfWhatItHolds,
        [typeof(System.Collections.IList)] = SaysNothingOfWhatItHolds,
        [typeof(System.Collections.IDictionary)] = SaysNothingOfWhatItHolds,
        [typeof(System.Collections.ArrayList)] = SaysNothingOfWhatItHolds,
        [typeof(System.Collections.Hashtable)] = SaysNothingOfWhatItHolds,
        [typeof(Int128)] = "a page has no number of its size",
        [typeof(UInt128)] = "a page has no number of its size",
        [typeof(Half)] = "a page computes with it as a double, so it is not the number C# holds: take a float",
        [typeof(Memory<>)] = "a page has none to send: take an array",
        [typeof(ReadOnlyMemory<>)] = "a page has none to send: take an array",
        [typeof(OrderedDictionary<,>)] = "a page has no dictionary that finds an entry by its place: take a List of pairs",
        [typeof(System.Collections.ObjectModel.Collection<>)] = "it is the base of a collection the app writes: take a List",
        [typeof(System.Collections.ObjectModel.ReadOnlyDictionary<,>)] = "it is a view of another dictionary: take an IReadOnlyDictionary",
        [typeof(System.Collections.Concurrent.ConcurrentQueue<>)] = "a request is one thread's alone: take a Queue",
        [typeof(IAsyncEnumerable<>)] = "a request carries the whole value at once: take an IEnumerable",
    };

    /// <summary>The assemblies of the runtime the list answers for.</summary>
    private static readonly List<Assembly> TheBaseLibrary = AnsweredFor();

    /// <summary>
    /// The list asked of an assembly it does not answer for compares it with each one it does, so all of them are loaded by then and
    /// are found among the loaded ones. None is loaded to be asked: another test of this suite holds that a browser's request loads
    /// none of the platform's assemblies, and one this test had loaded failed it.
    /// </summary>
    private static List<Assembly> AnsweredFor()
    {
        ActionTypes.AnswersFor(typeof(ActionTypesTests).Assembly).Should().BeFalse("this one is no part of .NET's");
        return [.. AppDomain.CurrentDomain.GetAssemblies().Where(ActionTypes.AnswersFor)];
    }

    [Fact]
    public void EachTypeTheWireReads_IsTaken_OrSaysWhyNot()
    {
        var read = TheBaseLibrary.SelectMany(assembly => assembly.GetExportedTypes()).Where(AnAppCanName).Where(IsRead).Distinct().ToList();

        read.Should().Contain([typeof(int), typeof(TimeOnly), typeof(Uri), typeof(List<>), typeof(SortedSet<>), typeof(IReadOnlyDictionary<,>)], "the walk reads the base library");
        TheBaseLibrary.Should().Contain(typeof(System.Numerics.BigInteger).Assembly, "an assembly none of whose types is taken is walked too");
        Names(read.Except(ActionTypes.OfThePlatform).Except(LeftOut.Keys))
            .Should().BeEmpty("the wire reads each of these, and an action neither takes it nor is it said why");
        Names(LeftOut.Keys.Except(read)).Should().BeEmpty("a reason is given for what the wire reads");
        Names(LeftOut.Keys.Intersect(ActionTypes.OfThePlatform)).Should().BeEmpty("a type is taken or left out");
    }

    [Fact]
    public void EachTypeTaken_IsOneTheWireReads()
    {
        ActionTypes.OfThePlatform.Should().OnlyHaveUniqueItems();
        Names(ActionTypes.OfThePlatform.Where(type => !IsRead(type))).Should().BeEmpty();
    }

    /// <summary>Two collections are public in .NET's own assemblies and in no reference assembly, so no app compiles against them.</summary>
    private static bool AnAppCanName(Type type) =>
        type.FullName is not ("System.Collections.ListDictionaryInternal" or "System.Collections.Generic.TreeSet`1");

    /// <summary>All of them in one line: a collection's BeEmpty names the first alone.</summary>
    private static string Names(IEnumerable<Type> types) => string.Join(", ", types.Select(type => type.FullName).Order());

    /// <summary>Whether the wire reads <paramref name="type"/>, a generic one with texts in it, as one value or a collection. What
    /// it reads member by member is no value of .NET's: an exception, a builder, a comparer, and the classes named <c>Tuple</c>, which
    /// a page writes as no value of C#'s.</summary>
    private static bool IsRead(Type type)
    {
        if (type is { IsAbstract: true, IsSealed: true } || type.IsEnum || type.IsByRefLike || type.IsPointer || type == typeof(void)) return false;
        if (Closed(type) is not { } closed) return false;
        try
        {
            var kind = EqJson.Options.GetTypeInfo(closed).Kind;
            if (kind is JsonTypeInfoKind.Object) return false;
            _ = JsonSerializer.Deserialize(kind is JsonTypeInfoKind.Dictionary ? "{}" : "[]", closed, EqJson.Options);
            return true;
        }
        catch (JsonException)
        {
            // Read, and not from an array: a number, a text, a date.
            return true;
        }
        catch (Exception refused) when (refused is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    private static Type? Closed(Type type)
    {
        if (!type.IsGenericTypeDefinition) return type.ContainsGenericParameters ? null : type;
        foreach (var argument in new[] { typeof(string), typeof(int) })
        {
            try
            {
                // A tuple of eight holds the rest of itself in a tuple.
                return type.MakeGenericType([.. type.GetGenericArguments().Select(each => each.Name == "TRest" ? typeof(ValueTuple<string>) : argument)]);
            }
            catch (ArgumentException)
            {
                // A constraint one of the two does not meet: a Nullable takes no text.
            }
        }
        return null;
    }
}
