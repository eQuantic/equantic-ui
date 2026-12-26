namespace eQuantic.UI.Compiler.Tests;

/// <summary>A page that prefetches and holds a member, compiled: what <see cref="HeldObjectsTests"/> and
/// <see cref="HeldWorkTests"/> ask of the build.</summary>
internal static class HeldPage
{
    /// <param name="members">The member it holds, after its accessibility, and any other the test needs.</param>
    /// <param name="prefetch">What its prefetch does.</param>
    /// <param name="build">What its <c>Build</c> does.</param>
    /// <param name="types">The types the page uses, declared beside it.</param>
    public static CompilationResult Page(string members, string prefetch, string build, string types = "")
    {
        var source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Globalization;
            using System.Linq;
            using System.Text.Json.Serialization;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Code;
            using eQuantic.UI.Primitives;
            using eQuantic.UI.Sheet;

            {{types}}

            [Page("/held")]
            public sealed class Held : StatefulComponent, IServerPrefetch
            {
                private string _team = "";
                private {{members}}

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    {{prefetch}}
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context)
                {
                    {{build}}
                }
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Held.cs"));
        return compiler.CompileSource(source, "Held.cs").Single(result => result.ComponentName == "Held");
    }
}
