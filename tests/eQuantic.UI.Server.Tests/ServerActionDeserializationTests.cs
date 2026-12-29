using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// Verifies the Server Action deserialization allow-list: complex types are only accepted
/// when declared in the application's scanned (or explicitly opted-in) assemblies. Framework,
/// system and third-party types are rejected by default.
/// </summary>
public class ServerActionDeserializationTests
{
    private sealed class SampleDto
    {
        public string Name { get; set; } = "";
    }

    private enum SampleEnum { A, B }

    private static readonly MethodInfo IsAllowedTypeMethod =
        typeof(ServerActionsEndpoint).GetMethod("IsAllowedType", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static ServerActionsEndpoint CreateEndpoint(bool scanTestAssembly)
    {
        var options = new UIOptions();
        if (scanTestAssembly)
        {
            options.ScanAssembly(typeof(ServerActionDeserializationTests).Assembly);
        }

        return new ServerActionsEndpoint(
            registry: null!,
            options: options,
            actions: new FixedOptions<ServerActionsOptions>(new ServerActionsOptions()),
            logger: NullLogger<ServerActionsEndpoint>.Instance);
    }

    private static bool IsAllowed(ServerActionsEndpoint endpoint, Type type) =>
        (bool)IsAllowedTypeMethod.Invoke(endpoint, new object[] { type })!;

    [Fact]
    public void Primitives_Collections_And_Enums_AreAlwaysAllowed()
    {
        var mw = CreateEndpoint(scanTestAssembly: false);

        IsAllowed(mw, typeof(string)).Should().BeTrue();
        IsAllowed(mw, typeof(int)).Should().BeTrue();
        IsAllowed(mw, typeof(int?)).Should().BeTrue();
        IsAllowed(mw, typeof(Guid)).Should().BeTrue();
        IsAllowed(mw, typeof(List<string>)).Should().BeTrue();
        IsAllowed(mw, typeof(Dictionary<string, int>)).Should().BeTrue();
        IsAllowed(mw, typeof(SampleEnum)).Should().BeTrue();
    }

    [Fact]
    public void ApplicationDto_IsAllowed_WhenAssemblyScanned()
    {
        var mw = CreateEndpoint(scanTestAssembly: true);

        IsAllowed(mw, typeof(SampleDto)).Should().BeTrue();
        IsAllowed(mw, typeof(List<SampleDto>)).Should().BeTrue();
    }

    [Fact]
    public void ApplicationDto_IsRejected_WhenAssemblyNotAllowed()
    {
        var mw = CreateEndpoint(scanTestAssembly: false);

        IsAllowed(mw, typeof(SampleDto)).Should().BeFalse();
    }

    /// <summary>A tuple and a pair are read item by item, so each is as safe as what it holds (#3110).</summary>
    [Fact]
    public void ATupleAndAPair_AreAllowed_WhereEachItemIs()
    {
        var scanned = CreateEndpoint(scanTestAssembly: true);
        var alone = CreateEndpoint(scanTestAssembly: false);

        IsAllowed(alone, typeof((string, long))).Should().BeTrue();
        IsAllowed(alone, typeof((int, int, int, int, int, int, int, List<string>)?)).Should().BeTrue();
        IsAllowed(alone, typeof(List<KeyValuePair<string, decimal>>)).Should().BeTrue();
        IsAllowed(scanned, typeof((SampleDto, int))).Should().BeTrue();
        IsAllowed(alone, typeof((SampleDto, int))).Should().BeFalse();
        IsAllowed(scanned, typeof((int, int, int, int, int, int, int, System.IO.FileInfo))).Should().BeFalse();
        IsAllowed(scanned, typeof(KeyValuePair<string, System.IO.FileInfo>)).Should().BeFalse();
    }

    /// <summary>The endpoint takes every type of .NET's the list names, with no assembly opted in, and a generic one only when what it holds may be taken.</summary>
    [Fact]
    public void EachTypeOfTheList_IsTaken_HoldingWhatMayBe()
    {
        var endpoint = CreateEndpoint(scanTestAssembly: false);
        var generic = ActionTypes.OfThePlatform.Where(type => type.IsGenericTypeDefinition).ToList();

        string.Join(", ", ActionTypes.OfThePlatform.Except(generic).Concat(generic.Select(type => Holding(type, typeof(int))))
            .Where(type => !IsAllowed(endpoint, type))).Should().BeEmpty();
        string.Join(", ", generic.Select(type => Holding(type, typeof(System.Range))).Where(type => IsAllowed(endpoint, type))).Should().BeEmpty();
    }

    /// <summary>An app that opted in assemblies of .NET's, its base library's too.</summary>
    private static ServerActionsEndpoint Opened() => new(null!, new UIOptions().ScanAssembly(typeof(SampleDto).Assembly)
        .AllowServerActionTypesFrom(typeof(ImmutableList<>).Assembly, typeof(ConcurrentDictionary<,>).Assembly, typeof(object).Assembly),
        new FixedOptions<ServerActionsOptions>(new ServerActionsOptions()), NullLogger<ServerActionsEndpoint>.Instance);

    /// <summary>A generic collection of an assembly the app opted in is asked what it holds, as one of the list is, and a dictionary
    /// the wire reads none back into is refused (#3166).</summary>
    [Fact]
    public void ACollectionOfAnAssemblyOptedIn_IsTakenWithWhatItHolds()
    {
        var opened = Opened();

        IsAllowed(opened, typeof(ImmutableList<SampleDto>)).Should().BeTrue();
        IsAllowed(opened, typeof(ImmutableArray<ImmutableHashSet<int>>)).Should().BeTrue();
        IsAllowed(opened, typeof(Sampled<SampleDto>)).Should().BeTrue();
        foreach (var refused in new[] { typeof(ImmutableList<object>), typeof(ImmutableArray<System.Text.StringBuilder>), typeof(Sampled<System.IO.FileInfo>),
            typeof(ImmutableDictionary<string, int>), typeof(FrozenDictionary<string, int>), typeof(ConcurrentDictionary<string, int>) })
            IsAllowed(opened, refused).Should().BeFalse($"{refused} holds what may not be taken, or is read from nothing");
    }

    /// <summary>The validation walk enters what a tuple holds, and took the tuple itself for a model of the app's once the app
    /// opted its assembly in, so a rule of a model inside it was never asked (#3166).</summary>
    [Fact]
    public void ATypeOfTheBaseLibrary_IsNoModelOfTheApps()
    {
        var opened = Opened();

        opened.IsModel(typeof((SampleDto, int))).Should().BeFalse();
        opened.IsModel(typeof(KeyValuePair<string, SampleDto>)).Should().BeFalse();
        opened.IsModel(typeof(SampleDto)).Should().BeTrue();
    }

    private sealed class Sampled<T> : List<T>;

    /// <summary>A sorted dictionary of keys that have no order is what the caller sent, and no failure of the action's (#3166).</summary>
    [Theory]
    [InlineData(typeof(SortedList<SampleDto, int>))]
    [InlineData(typeof(SortedDictionary<SampleDto, int>))]
    [InlineData(typeof(SortedSet<SampleDto>))]
    public void KeysWithNoOrder_AreAMalformedArgument(Type type)
    {
        using var sent = JsonDocument.Parse(type.GetGenericArguments().Length == 1 ? """[{"name":"b"},{"name":"a"}]""" : """[[{"name":"b"},1],[{"name":"a"},2]]""");

        var read = () => ServerActionsEndpoint.ReadArgument(sent.RootElement, type);

        read.Should().Throw<JsonException>();
    }

    /// <summary>Eight type arguments whose last is no tuple are no tuple of C#'s, and were read as one of zeros.</summary>
    [Fact]
    public void EightArgumentsWithNoTupleLast_AreNoTuple()
    {
        var endpoint = CreateEndpoint(scanTestAssembly: false);

        IsAllowed(endpoint, typeof(ValueTuple<int, int, int, int, int, int, int, int>)).Should().BeFalse();
        IsAllowed(endpoint, typeof((int, int, int, int, int, int, int, int))).Should().BeTrue();
    }

    private static Type Holding(Type generic, Type item) =>
        generic.MakeGenericType([.. generic.GetGenericArguments().Select(each => each.Name == "TRest" ? typeof(ValueTuple<>).MakeGenericType(item) : item)]);

    /// <summary>A type of the framework's is refused unless the list names it, whatever holds it (#3166).</summary>
    [Theory]
    [InlineData(typeof(object))]
    [InlineData(typeof(System.IO.FileInfo))]
    [InlineData(typeof(System.Text.StringBuilder))]
    [InlineData(typeof(Exception))]
    [InlineData(typeof(Type))]
    [InlineData(typeof(System.Numerics.BigInteger))]
    [InlineData(typeof(PriorityQueue<int, int>))]
    [InlineData(typeof(Delegate))]
    [InlineData(typeof(Func<int>))]
    [InlineData(typeof(System.Collections.IEnumerable))]
    [InlineData(typeof(System.Collections.Hashtable))]
    [InlineData(typeof(System.Data.DataSet))]
    [InlineData(typeof(IServiceProvider))]
    public void ATypeOfTheFrameworks_IsRefused_WhereverItIsHeld(Type type)
    {
        var endpoint = CreateEndpoint(scanTestAssembly: true);

        IsAllowed(endpoint, type).Should().BeFalse();
        IsAllowed(endpoint, type.MakeArrayType()).Should().BeFalse();
        IsAllowed(endpoint, typeof(List<>).MakeGenericType(type)).Should().BeFalse();
        IsAllowed(endpoint, typeof(SortedDictionary<,>).MakeGenericType(typeof(string), type)).Should().BeFalse();
        IsAllowed(endpoint, typeof(HashSet<>).MakeGenericType(typeof(KeyValuePair<,>).MakeGenericType(typeof(string), type))).Should().BeFalse();
    }
}
