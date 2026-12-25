using eQuantic.UI.Compiler;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A plain class's property that guards its own store with <c>field</c>, run in the browser and
/// read back as .NET reads it. The statement harness emits a prelude's records alone, so the classes
/// go through the compiler the SDK runs, and the module it writes is executed with a driver (#483).
/// </summary>
public class PlainClassStoreConformanceTests
{
    private const string Source = """
        public static class Counter
        {
            public static int Total { get; set => field = value * 2; } = 5;
        }

        public enum Level { Low, High }

        public class Tally
        {
            public static int Count { get; set => field = value + 1; }
            public static Level Mode { get; set => field = value; }
            public Level Kind { get; set; }
        }
        """;

    /// <summary>
    /// The store starts as the initializer, or the type's default, and a write goes through the
    /// setter: the class wrote a field named like the property beside the setter, which shadowed it,
    /// so `Total = 3` read back 3 where C# reads 6. .NET answers 5, 6, 0 and 2. A property of an enum
    /// type starts as its zero member, held as its camelCase name: the default was read from the
    /// syntax alone, which cannot see an enum through its name, and the property read undefined.
    /// </summary>
    [SkippableFact]
    public void AStaticFieldBackedProperty_StartsAsItsInitializer_AndWritesThroughItsSetter()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var results = new ComponentCompiler { TypeAnnotations = false }.CompileSource(Source, "Stores.cs").ToList();
        Assert.Empty(Refusal.Of(results).Select(refusal => refusal.ToString()));
        var modules = results.Where(result => result.TypeScript.Length > 0).ToList();

        var program = string.Join("\n", modules.Select(module => module.TypeScript)) + """

            const total = Counter.total;
            Counter.total = 3;
            const count = Tally.count;
            Tally.count = 1;
            console.log(JSON.stringify([total, Counter.total, count, Tally.count, Tally.mode, new Tally().kind]));
            """;

        Assert.Equal("[5,6,0,2,\"low\",\"low\"]", JsExecutor.Run(program.Replace("\"@equantic/runtime\"", $"\"{ConformanceRunner.RuntimeJsUrl()}\"")));
    }
}
