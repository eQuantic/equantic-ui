using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// The members of JSON the server read: one asked by a name every object of JavaScript's answers to, held or not (#3331), by its place,
/// written, counted and walked, and the text of an array and of an object (#3399).
/// </summary>
[Page("/crossing-node-members")]
public sealed class CrossingNodeMembersPage : StatefulComponent, IServerPrefetch
{
    private JsonNode? _node;
    private JsonObject? _named;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _node = JsonNode.Parse("""{"b":1,"all":[1,"x",null,{"k":true}],"text":"é<&'\"+/","none":null,"empty":{},"spare":{},"bare":[],"toString":"own"}""");
        _named = (JsonObject)JsonNode.Parse("""{"__proto__":7,"constructor":"held","length":3,"half":0.5}""")!;
        return Task.CompletedTask;
    }

    private static string Told(Func<object?> read)
    {
        try
        {
            return "" + read();
        }
        catch (InvalidOperationException refused)
        {
            return refused.Message;
        }
        catch (ArgumentOutOfRangeException refused)
        {
            return refused.Message;
        }
    }

    private static string Line(string text) => text.Replace("\r", "").Replace("\n", "~");

    private string Named()
    {
        JsonNode node = _node!, named = _named!;
        return $"{node["constructor"] == null} {node["__proto__"] == null} {node["hasOwnProperty"] is null} {(string?)node["toString"]} {(int)named["__proto__"]!} "
            + $"{(string?)named["constructor"]} {(int)named["length"]! + 1} {named["toString"] == null} {node["gone"]?["k"] == null} {(int)(node["gone"] ?? 4)}";
    }

    private string Placed()
    {
        var all = (JsonArray)_node!["all"]!;
        return $"{(int)all[0]!} {(string?)_node["all"]![1]} {all[2] == null} {(bool)all[^1]!["k"]!} {(int)_node[0]!} {all.Count} {all.Any()} {((JsonArray)_node["bare"]!).Count}";
    }

    private string Written()
    {
        // One no other text prints, since a page may be built more than once.
        var node = _node!["spare"]!;
        var answered = (int)(node["__proto__"] = 5)!;
        node["constructor"] = "x";
        node["kept"] ??= 1;
        node["kept"] ??= 2;
        node[1] = "y";
        var text = Line(node.ToString()!);
        var counted = ((JsonObject)node).Count;
        node["__proto__"] = null;
        return $"{answered} {counted} {text} {node["__proto__"] == null} {node["toString"] == null}";
    }

    private string Walked()
    {
        var said = "";
        foreach (var (name, one) in _named!) said += $"{name}={one},";
        foreach (var one in _named!) said += one.Key;
        IEnumerable<KeyValuePair<string, JsonNode?>> pairs = _named!;
        return $"{said} {_named!.Count} {string.Join(",", _named!.Select(one => one.Key))} {pairs.Count()} {_named!.First()} {string.Join(",", from one in _named! where one.Key != "half" select one.Value)}";
    }

    private string Texts()
    {
        object held = _node!["all"]!, half = _named!["half"]!;
        return $"{Line($"{_node!["all"]}")} {Line("" + _node!["all"])} {Line(held + "")} {half} {_node!["text"]} {Line(new List<JsonNode?> { _node["empty"], _node["bare"], _node["none"] }.Aggregate("", (all, one) => all + one + ";"))}";
    }

    private IEnumerable<string> Refused() =>
    [
        Told(() => _node!["all"]!["k"]), Told(() => _node!["b"]!["k"]), Told(() => _node!["b"]![0]), Told(() => _node!["all"]![9]), Told(() => _node!["all"]![-1]), Told(() => _node![99]),
        Told(() => _node!["all"]![9] = 1), Told(() => _node!["b"]!["k"] = 1),
    ];

    public override VisualNode Build(ComponentContext context) =>
        new Text($"named {Named()} | placed {Placed()} | walked {Walked()} | texts {Texts()} | written {Written()} | {string.Join(" | ", Refused())}", TypeRole.BodyM);
}
