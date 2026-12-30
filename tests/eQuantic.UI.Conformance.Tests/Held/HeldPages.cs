namespace eQuantic.UI.Conformance.Tests.Held;

/// <summary>The pages of <see cref="HeldApp"/>, in C#.</summary>
internal static class HeldPages
{
    /// <summary>A page that holds each of <paramref name="rows"/> in a field its prefetch fills, and writes what it reads of it.</summary>
    public static string Of(string name, HeldRow[] rows) =>
        $$"""
        [Page("/{{name.ToLowerInvariant()}}")]
        public sealed class {{name}} : StatefulComponent, IServerPrefetch
        {
        {{Lines(rows, row => $"    private {row.Held}? _{row.Name};")}}

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
        {{Lines(rows, row => $"        _{row.Name} = {row.Value};")}}
                return Task.CompletedTask;
            }

            private static string Of(Func<string> read) { try { return read(); } catch (Exception) { return "threw"; } }

            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
        {{Lines(rows.SelectMany(row => row.Lines), line => $"        page.Add(new Text(\"{line.Name}=\" + Of(() => {line.Code}), TypeRole.BodyM));")}}
                return page;
            }
        }
        """;

    private static string Lines<T>(IEnumerable<T> each, Func<T, string> write) => string.Join("\n", each.Select(write));

    /// <summary>What hands a page a value whose type its code does not name.</summary>
    public const string Vault =
        """
        public sealed record Sealed(string Word);

        [ServerOnly]
        public static class Vault
        {
            public static object Open() => new Sealed("tea");
        }
        """;

    /// <summary>A value held as a type parameter, by a component the page makes and by the page's own base; one an action answers; and one
    /// of a type no code of the page names.</summary>
    public const string Others =
        """
        public sealed class Feed<T>(string name, T first) : StatefulComponent, IServerPrefetch where T : notnull
        {
            private T? _kept;
            private List<T> _all = [];

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                _kept = first;
                _all = [first];
                return Task.CompletedTask;
            }

            public override VisualNode Build(ComponentContext context)
            {
                var feed = new Column();
                feed.Add(new Text($"{name}.text={_kept}", TypeRole.BodyM));
                feed.Add(new Text($"{name}.all={_all.Count} {_all[0]}", TypeRole.BodyM));
                feed.Add(new Text($"{name}.own={(object?)_kept is Dog { Legs: 9007199254740993L }}", TypeRole.BodyM));
                return feed;
            }
        }

        [Page("/feeds")]
        public sealed class Feeds : StatefulComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
                page.Add(new Feed<Dog>("dog", new Dog("Rex", 9007199254740993L)));
                page.Add(new Feed<long>("long", 9007199254740993L));
                page.Add(new Feed<Status>("status", Status.InProgress));
                page.Add(new Feed<DateOnly>("day", new DateOnly(2026, 12, 31)));
                return page;
            }
        }

        public abstract class Shelf<T> : StatefulComponent
        {
            protected T? Top;
            protected Dictionary<string, T> Named = [];
        }

        [Page("/dogs")]
        public sealed class Dogs : Shelf<Dog>, IServerPrefetch
        {
            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                Top = new Dog("Rex", 9007199254740993L);
                Named["a"] = Top;
                return Task.CompletedTask;
            }

            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
                page.Add(new Text($"top.text={Top}", TypeRole.BodyM));
                page.Add(new Text($"top.paws={Top!.Paws()}", TypeRole.BodyM));
                page.Add(new Text($"named.legs={Named["a"].Legs + 1} {Named["a"] == Top}", TypeRole.BodyM));
                return page;
            }
        }

        [Page("/asked")]
        public sealed class Asked : StatefulComponent
        {
            private object? _one;
            private Dictionary<string, object> _bag = [];

            [ServerAction]
            public Task<object> One() => Task.FromResult<object>(new KeyValuePair<string, long>("a", 9007199254740993L));

            [ServerAction]
            public Task<Dictionary<string, object>> Bag() => Task.FromResult(new Dictionary<string, object>
            {
                ["day"] = new DateOnly(2026, 12, 31), ["dog"] = new Dog("Rex", 9007199254740993L), ["$held"] = "System.Int64",
            });

            [ServerAction]
            public Task<object> Shut() => Task.FromResult(Vault.Open());

            public async Task AskOne() => _one = await One();

            public async Task AskBag() => _bag = await Bag();

            private static string Of(Func<string> read) { try { return read(); } catch (Exception) { return "threw"; } }

            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
                page.Add(new Text("one=" + Of(() => $"{_one} {((KeyValuePair<string, long>)_one!).Value + 1}"), TypeRole.BodyM));
                page.Add(new Text("bag=" + Of(() => $"{((DateOnly)_bag["day"]).AddDays(1).Year} {((Dog)_bag["dog"]).Legs + 1} {_bag["$held"]}"), TypeRole.BodyM));
                return page;
            }
        }

        [Page("/shut")]
        public sealed class Shut : StatefulComponent, IServerPrefetch
        {
            private object? _kept;
            private string _team = "";

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                _team = "core";
                _kept = Vault.Open();
                return Task.CompletedTask;
            }

            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
                page.Add(new Text($"team.text={_team}", TypeRole.BodyM));
                page.Add(new Text($"kept.none={_kept is null}", TypeRole.BodyM));
                return page;
            }
        }
        """;
}
