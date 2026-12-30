using System.Text.Json;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Tests;
using eQuantic.UI.Server;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The build refuses an action's parameter where a call of it reaches the action in no app, and nowhere else (#3166). The two
/// read one list of .NET's own types, and each says for itself whose a type is: the endpoint by the assembly that holds it when the app runs, and
/// eqc by the one the app compiles against, which for .NET's base library is another. A type of an assembly the app may opt in
/// builds, since only the app that runs says which it did.
/// </summary>
public class ActionParameterAgreementTests
{
    /// <summary>Which apps the endpoint takes a type from: every one, one that opted its assembly in, or none.</summary>
    public enum Taken { Always, OptedIn, Never }

    private static readonly ServerActionsEndpoint Endpoint = Of(new UIOptions());

    /// <summary>An app that opted in each assembly of .NET's the rows name, its base library's too.</summary>
    private static readonly ServerActionsEndpoint Opened = Of(new UIOptions().AllowServerActionTypesFrom(
        typeof(System.Text.Json.JsonElement).Assembly, typeof(System.Collections.Immutable.ImmutableList<>).Assembly,
        typeof(System.Collections.ObjectModel.ObservableCollection<>).Assembly,
        typeof(System.Collections.Concurrent.ConcurrentDictionary<,>).Assembly, typeof(object).Assembly, typeof(Stack<>).Assembly,
        typeof(Uri).Assembly, typeof(System.Numerics.BigInteger).Assembly));

    private static ServerActionsEndpoint Of(UIOptions options) => new(
        registry: null!,
        options: options.ScanAssembly(typeof(ActionParameterAgreementTests).Assembly),
        actions: new ServiceCollection().AddOptions().BuildServiceProvider().GetRequiredService<IOptionsMonitor<ServerActionsOptions>>(),
        logger: NullLogger<ServerActionsEndpoint>.Instance);

    /// <summary>Whether a call that sends <paramref name="sent"/> reaches an action that takes <paramref name="type"/>: the endpoint
    /// lets the type in, and the value, written as a page writes it, is read.</summary>
    private static bool Reads(ServerActionsEndpoint endpoint, Type type, string sent)
    {
        if (!endpoint.IsAllowedType(type)) return false;
        using var argument = JsonDocument.Parse(sent);
        try
        {
            return ServerActionsEndpoint.ReadArgument(argument.RootElement, type) is not null;
        }
        catch (Exception refused) when (refused is JsonException or NotSupportedException or InvalidOperationException)
        {
            return false;
        }
    }

    public static TheoryData<string, Type, Taken, string, bool> Asked()
    {
        var asked = new TheoryData<string, Type, Taken, string, bool>();
        foreach (var overTheReferencePack in new[] { false, true })
            foreach (var (written, type, taken, sent) in Rows)
                asked.Add(written, type, taken, sent, overTheReferencePack);
        return asked;
    }

    private static readonly (string Written, Type Type, Taken Taken, string Sent)[] Rows =
    [
        ("Basket", typeof(Microsoft.Contoso.Shop.Basket), Taken.Always, """{"name":"a"}"""),
        ("Dictionary<string, Basket[]>", typeof(Dictionary<string, Microsoft.Contoso.Shop.Basket[]>), Taken.Always, """[["a",[{"name":"a"}]]]"""),
        ("List<DateOnly>", typeof(List<DateOnly>), Taken.Always, """["2026-12-31"]"""),
        ("IReadOnlyList<int>", typeof(IReadOnlyList<int>), Taken.Always, "[1]"),
        ("SortedList<string, LinkedList<int>>", typeof(SortedList<string, LinkedList<int>>), Taken.Always, """[["a",[1]]]"""),
        ("(int, Uri)", typeof((int, Uri)), Taken.Always, """[1,"/a"]"""),
        ("DayOfWeek", typeof(DayOfWeek), Taken.Always, "\"friday\""),
        ("Stack<Basket>", typeof(Stack<Microsoft.Contoso.Shop.Basket>), Taken.Always, """[{"name":"a"}]"""),
        ("Basket.Many<int>", typeof(Microsoft.Contoso.Shop.Basket.Many<int>), Taken.Always, "[1]"),
        ("JsonElement", typeof(JsonElement), Taken.OptedIn, "1"),
        ("System.Collections.Immutable.ImmutableList<int>", typeof(System.Collections.Immutable.ImmutableList<int>), Taken.OptedIn, "[1]"),
        ("System.Collections.ObjectModel.ObservableCollection<int>", typeof(System.Collections.ObjectModel.ObservableCollection<int>), Taken.OptedIn, "[1]"),
        ("List<System.Collections.Immutable.ImmutableArray<int>>", typeof(List<System.Collections.Immutable.ImmutableArray<int>>), Taken.OptedIn, "[[1]]"),
        ("object", typeof(object), Taken.Never, "1"),
        ("Half", typeof(Half), Taken.Never, "1.5"),
        ("System.Text.StringBuilder", typeof(System.Text.StringBuilder), Taken.Never, "{}"),
        ("System.Text.UTF8Encoding", typeof(System.Text.UTF8Encoding), Taken.Never, "{}"),
        ("System.Numerics.Vector2", typeof(System.Numerics.Vector2), Taken.Never, "{}"),
        ("Basket.IPriced", typeof(Microsoft.Contoso.Shop.Basket.IPriced), Taken.Never, "{}"),
        ("Basket.Offer", typeof(Microsoft.Contoso.Shop.Basket.Offer), Taken.Never, "{}"),
        // What a page writes of one: the record's members, and no discriminator.
        ("Basket.Gift", typeof(Microsoft.Contoso.Shop.Basket.Gift), Taken.Never, "{}"),
        ("List<Basket.Offer>", typeof(List<Microsoft.Contoso.Shop.Basket.Offer>), Taken.Never, "[{}]"),
        ("Basket.Many<Basket.IPriced>", typeof(Microsoft.Contoso.Shop.Basket.Many<Microsoft.Contoso.Shop.Basket.IPriced>), Taken.Never, "[{}]"),
        ("Basket.Line", typeof(Microsoft.Contoso.Shop.Basket.Line), Taken.Never, "{}"),
        ("PriorityQueue<Basket, int>", typeof(PriorityQueue<Microsoft.Contoso.Shop.Basket, int>), Taken.Never, "{}"),
        ("List<Range>", typeof(List<Range>), Taken.Never, "[{}]"),
        ("ValueTuple<int, int, int, int, int, int, int, int>", typeof(ValueTuple<int, int, int, int, int, int, int, int>), Taken.Never, "{}"),
        ("System.Numerics.BigInteger", typeof(System.Numerics.BigInteger), Taken.Never, "{}"),
        ("System.Collections.Concurrent.ConcurrentQueue<int>", typeof(System.Collections.Concurrent.ConcurrentQueue<int>), Taken.Never, "[1]"),
        ("System.Collections.Concurrent.ConcurrentDictionary<string, int>", typeof(System.Collections.Concurrent.ConcurrentDictionary<string, int>), Taken.Never, """[["a",1]]"""),
        ("System.Collections.Immutable.ImmutableDictionary<string, int>", typeof(System.Collections.Immutable.ImmutableDictionary<string, int>), Taken.Never, """[["a",1]]"""),
        ("System.Collections.Immutable.ImmutableList<object>", typeof(System.Collections.Immutable.ImmutableList<object>), Taken.Never, "[1]"),
    ];

    [Theory]
    [MemberData(nameof(Asked))]
    public void TheBuildAndTheEndpoint_AnswerAlike(string written, Type type, Taken taken, string sent, bool overTheReferencePack)
    {
        var source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Text.Json;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;
            using Microsoft.Contoso.Shop;

            namespace Microsoft.Contoso.Shop
            {
                public sealed record Basket(string Name)
                {
                    public interface IPriced { }
                    public abstract record Offer;
                    [System.Text.Json.Serialization.JsonDerivedType(typeof(Wrapped), "wrapped")] public abstract record Gift;
                    public sealed record Wrapped : Gift;
                    public sealed class Many<T> : List<T>;
                    public ref struct Line { public int At; }
                }
            }

            namespace My.App
            {
                [Page("/shop")]
                public sealed class Shop : StatefulComponent
                {
                    [ServerAction]
                    public Task Run({{written}} value) => Task.CompletedTask;

                    public override VisualNode Build(ComponentContext context) => new Text("r");
                }
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Shop.cs", overTheReferencePack));
        var refused = compiler.CompileSource(source, "Shop.cs").SelectMany(result => result.Errors).Select(error => error.Code).ToList();

        Reads(Endpoint, type, sent).Should().Be(taken == Taken.Always);
        Reads(Opened, type, sent).Should().Be(taken != Taken.Never);
        refused.Should().BeEquivalentTo(taken == Taken.Never ? new[] { "EQ2023" } : []);
    }
}
