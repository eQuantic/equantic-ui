using System;
using System.Collections.Generic;
using System.Reflection;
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
        IsAllowed(scanned, typeof((int, int, int, int, int, int, int, Uri))).Should().BeFalse();
        IsAllowed(scanned, typeof(KeyValuePair<string, Uri>)).Should().BeFalse();
    }

    [Fact]
    public void FrameworkType_IsRejected()
    {
        var mw = CreateEndpoint(scanTestAssembly: true);

        // Uri is a complex System type not in the application's assemblies.
        IsAllowed(mw, typeof(Uri)).Should().BeFalse();
    }
}
