using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// JSON the server read, which the page reads by a cast (#3257): each kind of value as the types that hold it, and what .NET refuses,
/// a value of another kind and a number the type does not hold.
/// </summary>
[Page("/crossing-node")]
public sealed class CrossingNodePage : StatefulComponent, IServerPrefetch
{
    private JsonNode? _node;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _node = JsonNode.Parse("""{"yes":true,"count":200,"below":-100,"most":4000000000,"half":0.5,"letter":"k","name":"tea","none":null,"all":[1,2,3]}""");
        return Task.CompletedTask;
    }

    private static string Told(Func<string> read)
    {
        try
        {
            return read();
        }
        catch (InvalidOperationException refused)
        {
            return refused.Message;
        }
    }

    private string Read()
    {
        var node = _node!;
        var total = 0;
        foreach (var one in (JsonArray)node["all"]!) total += (int)one!;
        return $"{(bool)node["yes"]!} {(byte)node["count"]!} {(sbyte)node["below"]!} {(short)node["below"]!} {(ushort)node["count"]!} {(int)node["below"]! - 1} "
            + $"{(uint)node["most"]!} {(double)node["count"]! / 3} {(double)node["half"]!} {(char)node["letter"]!} {(string?)node["name"]} {total} "
            + $"{((int?)node["none"]) == null} {((string?)node["none"]) == null} {((char?)node["none"]) == null} {((int?)node["gone"]) == null} {(char?)node["letter"]}";
    }

    private IEnumerable<string> Refused() =>
    [
        Told(() => "" + (byte)At("below")), Told(() => "" + (int)At("most")), Told(() => "" + (int?)At("half")), Told(() => "" + (int)At("name")),
        Told(() => "" + (string?)At("count")), Told(() => "" + (double)At("yes")), Told(() => "" + (char)At("name")), Told(() => "" + (int)At("all")), Told(() => "" + (string?)_node),
    ];

    private JsonNode At(string name) => _node![name]!;

    public override VisualNode Build(ComponentContext context) => new Text($"read {Read()} | {string.Join(" | ", Refused())}", TypeRole.BodyM);
}
