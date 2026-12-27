using System.Text.Json;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Conformance.Tests.Infrastructure;

/// <summary>
/// The .NET semantics of the runtime that emitted JavaScript names, with the members it reads of each, and which of
/// them the runtime the server serves does not have. A strategy writes such a path as text, some of them from a
/// member's name, so a path is a claim until the runtime is asked: nine of the BCL audit's lines read
/// <c>eq</c> over a member nobody had written, each one a TypeError on the page (#3034).
/// </summary>
internal static class RuntimePaths
{
    private static readonly Regex Path = new(@"(?<![\w$])\$eq\$[\w$]+(?:\.[A-Za-z_$][\w$]*)*", RegexOptions.CultureInvariant);

    /// <summary>
    /// The paths <paramref name="javaScript"/> names, once each, in the order it names them. A path ends
    /// where a call begins: what follows <c>$eq$time$dateTime.now()</c> is a member of the value it
    /// answered, which the runtime's names do not say.
    /// </summary>
    public static IReadOnlyList<string> In(string javaScript) =>
        Path.Matches(javaScript).Select(match => match.Value).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>
    /// Those of <paramref name="paths"/> the served runtime answers nothing for, each walked from the name it
    /// exports, one member at a time, in one program. A name every object or function answers in JavaScript
    /// (<c>toString</c>, <c>length</c>) is not the runtime's: a factory is a function, so a .NET member of
    /// such a name would pass over a twin that does not carry it.
    /// </summary>
    public static IReadOnlySet<string> Missing(IEnumerable<string> paths)
    {
        var asked = paths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        if (asked.Count == 0) return new HashSet<string>();
        var url = ConformanceRunner.RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js.");

        var answer = JsExecutor.Run($$"""
            import * as runtime from '{{url}}';
            const everyObjects = [Object.prototype, Function.prototype];
            const everyFunctions = ['length', 'name', 'prototype'];
            const holderOf = (value, name) => {
              let holder = Object(value);
              while (holder && !Object.hasOwn(holder, name)) holder = Object.getPrototypeOf(holder);
              return holder;
            };
            const has = (value, name) => {
              if (value === null || value === undefined) return false;
              const holder = holderOf(value, name);
              return !!holder && !everyObjects.includes(holder)
                && !(typeof holder === 'function' && everyFunctions.includes(name) && !Object.getOwnPropertyDescriptor(holder, name).enumerable);
            };
            const missing = {{JsonSerializer.Serialize(asked)}}.filter(path => {
              const [semantic, ...members] = path.split('.');
              if (!Object.hasOwn(runtime, semantic)) return true;
              let at = runtime[semantic];
              for (const name of members) {
                if (!has(at, name)) return true;
                at = at[name];
              }
              return at === undefined;
            });
            console.log(JSON.stringify(missing));
            """);
        return JsonSerializer.Deserialize<HashSet<string>>(answer)!;
    }
}
