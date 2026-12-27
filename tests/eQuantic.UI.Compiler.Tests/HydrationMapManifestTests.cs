using eQuantic.UI.Compiler;
using eQuantic.UI.Primitives;
using Microsoft.CodeAnalysis;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A twin's hydration map lists what the hydration manifest says the server carries to the component,
/// under the names the twin declares. Built from the twin's own fields, the map never listed an
/// auto-property or a captured primary-constructor parameter, and the server named both after members
/// the twin does not have, so their values drew on the server and vanished on hydration.
/// </summary>
public class HydrationMapManifestTests
{
    private const string Source = """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        namespace Shop;

        public abstract class LoadingPage : StatelessComponent
        {
            protected string _status = "";
        }

        [Page("/stats")]
        public sealed class Stats : LoadingPage, IServerPrefetch
        {
            public long Downloads { get; private set; }

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                Downloads = 42;
                _status = "ready";
                return Task.CompletedTask;
            }

            public override VisualNode Build(ComponentContext context) => new Text($"{Downloads} {_status}", TypeRole.BodyM);
        }

        public sealed class Quote(string symbol) : StatelessComponent, IServerPrefetch
        {
            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                symbol = symbol.ToUpperInvariant();
                return Task.CompletedTask;
            }

            public override VisualNode Build(ComponentContext context) => new Text(symbol, TypeRole.BodyM);
        }

        public sealed class Badge(string text) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(text, TypeRole.BodyM);
        }
        """;

    private static string Twin(string component)
    {
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(Source, "Shop.cs"));
        var result = compiler.CompileSource(Source, "Shop.cs").Single(r => r.ComponentName == component);
        Assert.True(result.Success, string.Join("\n", result.Errors.Select(e => e.Message)));
        return result.TypeScript;
    }

    [Fact]
    public void AnAutoProperty_AndAFieldABaseDeclares_AreListedUnderTheTwinsNames()
    {
        var twin = Twin("Stats");

        // The property by the name the twin reads it under, coerced by its type, and the base's field
        // beside it: the manifest describes the component with everything it inherits.
        Assert.Contains("return { _status: 'declared', downloads: $eq$hydrate$long };", twin);
        Assert.Contains("this.downloads", twin);
    }

    [Fact]
    public void ACapturedParameter_IsListed_SoTheTwinAdoptsItUnassigned()
    {
        // A twin assigns a captured parameter only when an argument arrived, so the runtime adopts it
        // because the map lists it, not because the instance holds it.
        var twin = Twin("Quote");

        Assert.Contains("return { symbol: 'declared' };", twin);
        Assert.Contains("this.symbol", twin);
    }

    [Fact]
    public void AComponentThatDoesNotPrefetch_ListsNothing()
    {
        // The server carries nothing to it, so there is nothing for its twin to adopt.
        Assert.DoesNotContain("$hydration", Twin("Badge"));
    }

    private const string ServerValues = """
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed class SiteOptions
        {
            public string Title { get; set; } = "";
            public long MaxUpload { get; set; }
            public string ApiKey { get; set; } = "";
            public string Display => Title.ToUpperInvariant();
        }

        public sealed class SiteIdentity
        {
            public string Authority { get; set; } = "";
        }

        [Page("/about")]
        public sealed class AboutPage : StatelessComponent
        {
            private readonly SiteOptions _options;

            public AboutPage(SiteOptions options) { _options = options; }

            public override VisualNode Build(ComponentContext context) =>
                new Text($"{_options.Title} {_options.MaxUpload}", TypeRole.BodyM);
        }

        [Page("/login")]
        public sealed class LoginPage(SiteIdentity? identity) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Text(identity is null ? "sign in" : "account", TypeRole.BodyM);
        }
        """;

    private static string ServerTwin(string component)
    {
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(ServerValues, "Server.cs"));
        var result = compiler.CompileSource(ServerValues, "Server.cs").Single(r => r.ComponentName == component);
        Assert.True(result.Success, string.Join("\n", result.Errors.Select(e => e.Message)));
        return result.TypeScript;
    }

    [Fact]
    public void AServerValue_IsAdoptedAsItsPlainProjection_WithTheLeavesItReadsCoerced()
    {
        // A plain object and never the class's twin: SiteOptions has one, whose getters would compute
        // from members that did not cross. The long it reads crosses as a string, so it is coerced.
        var twin = ServerTwin("AboutPage");

        Assert.Contains("return { _options: { members: { maxUpload: $eq$hydrate$long } } };", twin);
        Assert.DoesNotContain("_options: SiteOptions", twin);
    }

    [Fact]
    public void AServerValueReadOnlyForItsPresence_IsAnEmptyPlainProjection()
    {
        Assert.Contains("return { identity: { members: {} } };", ServerTwin("LoginPage"));
    }

    /// <summary>The twin of <paramref name="component"/>. What it says its parent hands it, the build's manifest says too:
    /// a component test reads there what the browser reads on the twin (#2726).</summary>
    private static string GeneratedTwin(string source, string component)
    {
        var compiler = new ComponentCompiler();
        var project = GeneratedProject.Of(source, "Generated.cs");
        compiler.SetProjectCompilation(project);
        var result = compiler.CompileSource(source, "Generated.cs").Single(r => r.ComponentName == component);
        Assert.True(result.Success, string.Join("\n", result.Errors.Select(e => e.Message)));
        Assert.Equal(NamesOf(result.TypeScript, "$handed"), HandedIn(project, component));
        return result.TypeScript;
    }

    /// <summary>The members the manifest of <paramref name="project"/> says <paramref name="component"/>'s parent hands it,
    /// by the slots of its twin: an override's store names its type, and so does a captured parameter a base has a member of
    /// the name of (#2772).</summary>
    private static string[] HandedIn(Compilation project, string component)
    {
        var entries = project.Assembly.GetAttributes().Where(entry => Of(entry, 0).Split('.', '+')[^1] == component).ToList();
        var kinds = entries.Where(entry => entry.AttributeClass!.Name == nameof(HydratedMemberAttribute))
            .ToDictionary(entry => (Of(entry, 1), Of(entry, 2)), entry => (HydratedMemberKind)(int)entry.ConstructorArguments[3].Value!);
        return [.. entries.Where(entry => entry.AttributeClass!.Name == nameof(HandedMemberAttribute))
            .Select(entry => Slot(Of(entry, 1), Of(entry, 2)))
            .Distinct().Order(StringComparer.Ordinal)];

        string Slot(string declaring, string member)
        {
            var type = project.GetTypeByMetadataName(declaring)!;
            var name = char.ToLowerInvariant(member[0]) + member[1..];
            return kinds.TryGetValue((declaring, member), out var kind) ? kind switch
            {
                HydratedMemberKind.BackingField => "$" + name + (type.GetMembers(member).Single().IsOverride ? "$" + type.Name : ""),
                HydratedMemberKind.CapturedParameter when IsInherited(type, member) => name + "$" + type.Name,
                _ => name,
            } : name;
        }

        static bool IsInherited(INamedTypeSymbol type, string member)
        {
            for (var holder = type.BaseType; holder is not null; holder = holder.BaseType)
                if (holder.GetMembers().Any(held => held.Name.Equals(member, StringComparison.OrdinalIgnoreCase))) return true;
            return false;
        }

        static string Of(AttributeData entry, int at) => (string)entry.ConstructorArguments[at].Value!;
    }

    [Fact]
    public void AMemberInheritedFromAGenericBase_IsCoercedAsTheComponentConstructsIt()
    {
        // The manifest names the base by its definition, LoadingPage`1, whose field is a List<T>: read
        // there, no spec says how to coerce it, and the longs the server writes as strings stay strings.
        var twin = GeneratedTwin("""
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public abstract class LoadingPage<T> : StatelessComponent
            {
                protected List<T> _items = new();
            }

            [Page("/counts")]
            public sealed class Counts : LoadingPage<long>, IServerPrefetch
            {
                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    _items.Add(9007199254740993);
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text($"{_items.Count}", TypeRole.BodyM);
            }
            """, "Counts");

        Assert.Contains("return { _items: [$eq$hydrate$long] };", twin);
    }

    [Fact]
    public void AMemberOfAGenericComponentsOwnParameter_NamesNoTwin()
    {
        // One class answers for every closing, so its map cannot say what a T is, and the browser reads the value as the
        // JSON it arrived as. The server writes such a member whole for that reason (HydratedValue.IsErased, #2357).
        var twin = GeneratedTwin("""
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public record Row(int Qty, int Price) { public int Total => Qty * Price; }

            public sealed class Feed<T> : StatelessComponent, IServerPrefetch where T : Row
            {
                private T? _best;
                private List<T> _rows = new();
                private Row? _own;

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;

                public override VisualNode Build(ComponentContext context) => new Text($"{_best?.Total} {_rows.Count} {_own?.Total}", TypeRole.BodyM);
            }
            """, "Feed");

        Assert.Contains("return { _best: 'declared', _own: Row, _rows: 'declared' };", twin);
    }

    [Fact]
    public void APropertyThatKeepsItsStoreThroughField_IsAdoptedIntoTheSlotTheTwinKeepsIt()
    {
        var twin = GeneratedTwin("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            [Page("/halves")]
            public sealed class Halves : StatelessComponent, IServerPrefetch
            {
                public long Half { get; set => field = value / 2; }

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    Half = 84;
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text($"half {Half}", TypeRole.BodyM);
            }
            """, "Halves");

        // The slot the twin's own accessors read and write, coerced by the property's type.
        Assert.Contains("return { $half: $eq$hydrate$long };", twin);
        Assert.Contains("this.$half", twin);
    }

    [Fact]
    public void WhatAParentHandsALoadingComponent_IsListed_AndWhatIsItsOwnIsNot()
    {
        // The runtime knows a component by what it was handed once its tree changes (#2677). A member that starts
        // from the time of the build differs on every one, and was taken for an argument the parent had changed.
        var twin = GeneratedTwin("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public interface IProduct { string Name { get; } }

            public abstract class Row(string id) : StatelessComponent
            {
                protected readonly string _id = id;
                protected DateTime _seenAt = DateTime.UtcNow;
            }

            public sealed class Quote : Row, IServerPrefetch
            {
                private readonly string _symbol;
                private readonly Guid _build;
                private readonly string _name = "";
                private DateTime _loadedAt = DateTime.UtcNow;
                private decimal _price;

                public Quote(string symbol, bool named) : base(symbol)
                {
                    var trimmed = symbol.Trim();
                    _symbol = trimmed;
                    _build = Guid.NewGuid();
                    if (named) _name = "named";
                }

                public bool Chosen { get; init; }
                public int Shares { get; private set; }
                public IProduct? Product { get; init; }
                public Action? OnPress { get; init; }

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    _price = 10;
                    _loadedAt = DateTime.UtcNow;
                    Shares = 3;
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) =>
                    new Text($"{_id} {_seenAt} {_symbol} {_build} {_name} {_loadedAt} {_price} {Shares} {Chosen}", TypeRole.BodyM);
            }
            """, "Quote");

        Assert.Contains("static get $handed()", twin);
        var line = twin.Split('\n').Single(text => text.Contains("return ['"));
        var names = System.Text.RegularExpressions.Regex.Matches(line, "'([^']+)'").Select(match => match.Groups[1].Value);
        Assert.Equal(["_id", "_name", "_symbol", "chosen", "product"], names.Order(StringComparer.Ordinal));
    }

    /// <summary>The members the twin of a loading component, written as <paramref name="members"/>, says its parent hands it.</summary>
    private static string[] Handed(string members, string bases = "", string above = "StatelessComponent") =>
        Named("$handed", members, bases, above);

    /// <summary>The names <paramref name="getter"/> of that twin answers, in order.</summary>
    private static string[] Named(string getter, string members, string bases = "", string above = "StatelessComponent")
    {
        var twin = GeneratedTwin($$"""
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            {{bases}}

            public sealed class Quote : {{above}}, IServerPrefetch
            {
                {{members}}

                public override VisualNode Build(ComponentContext context) => new Text("", TypeRole.BodyM);
            }
            """, "Quote");
        return NamesOf(twin, getter);
    }

    private static string[] NamesOf(string twin, string getter)
    {
        var body = System.Text.RegularExpressions.Regex.Match(
            twin, $@"static get {System.Text.RegularExpressions.Regex.Escape(getter)}\(\)\s*\{{\s*return \[([^\]]*)\]").Groups[1].Value;
        return [.. System.Text.RegularExpressions.Regex.Matches(body, "'([^']+)'").Select(match => match.Groups[1].Value).Order(StringComparer.Ordinal)];
    }

    private const string LoadsNothing = "[ServerOnly] public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;";

    [Theory]
    // Filled by a call, and through `out`: no assignment names either.
    [InlineData("private readonly List<string> _tags = new(); private DateTime _at = DateTime.UtcNow; public Quote(IEnumerable<string> tags) { _tags.AddRange(tags); }", "_tags")]
    [InlineData("private readonly List<string> _tags = new(); public Quote(string[] tags) { foreach (var tag in tags) _tags.Add(tag); }", "_tags")]
    [InlineData("private int _number; private int _tries = 1; public Quote(string id) { int.TryParse(id, out _number); }", "_number")]
    // Made from a member that holds an argument, however long the way.
    [InlineData("private string _symbol; private string _title; private DateTime _at; private DateTime _until; public Quote(string symbol) { _symbol = symbol; _title = _symbol.ToUpper(); _at = DateTime.UtcNow; _until = _at.AddHours(1); }", "_symbol,_title")]
    // After a return an argument decides.
    [InlineData("private string _kind = \"\"; public Quote(string symbol) { if (symbol.Length == 0) return; _kind = \"named\"; }", "_kind")]
    // Behind the accessors of a property the parent sets.
    [InlineData("private string _symbol = \"\"; private int _reads; public string Symbol { get => _symbol; init => _symbol = value.Trim(); }", "_symbol")]
    public void AMemberConstructionFillsFromAnArgument_IsHanded(string members, string handed) =>
        Assert.Equal(handed.Split(','), Handed(members + LoadsNothing));

    [Fact]
    public void AMemberADerivedConstructorGivesItsBase_IsHanded() =>
        Assert.Equal(["_symbol"], Handed(
            "public Quote(string symbol) { _symbol = symbol; }" + LoadsNothing,
            "public abstract class Row : StatelessComponent { protected string _symbol = \"\"; protected DateTime _seenAt = DateTime.UtcNow; }",
            "Row"));

    /// <summary>
    /// A value of an interface is behaviour, which no payload carries and a parent makes anew on every build, so it says
    /// nothing of whose the server's data is: a service, and one the author passes (<c>[NotAService]</c>, #2070) alike.
    /// </summary>
    [Theory]
    [InlineData("ITextInputFormatter")]
    [InlineData("IRank")]
    [InlineData("IClock")]
    public void AReadOnlyMemberOfAnInterface_IsNotHanded_WhateverTheInterfaceSays(string type) =>
        Assert.Equal(["_symbol"], Handed(
            $"private readonly string _symbol; private readonly {type} _rule; public {type} Rule {{ get; }} "
            + $"public Quote(string symbol, {type} rule) {{ _symbol = symbol; _rule = rule; Rule = rule; }}" + LoadsNothing,
            "[NotAService] public interface IRank { int Of(string symbol); }"));

    [Fact]
    public void ASettablePropertyTheServerLoadsOverTheTimeOfTheBuild_IsTheComponentsOwn() =>
        Assert.Equal(["price", "symbol"], Handed("""
            public DateTime LoadedAt { get; set; } = DateTime.UtcNow;
            public decimal Price { get; set; }
            public string Symbol { get; set; } = "";
            [ServerOnly] public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                LoadedAt = DateTime.UtcNow;
                Price = 10;
                Symbol = Symbol.ToUpperInvariant();
                return Task.CompletedTask;
            }
            """));

    /// <summary>A method an interface marks <c>[ServerOnly]</c> is the server's in whoever implements it, marked there or not (#2552).</summary>
    [Theory]
    [InlineData("[ServerOnly] ")]
    [InlineData("")]
    public void AMemberAServerOnlyContractWrites_IsTheComponentsOwn(string marked) =>
        Assert.Equal(["symbol"], Handed(
            LoadedAt + "public string Symbol { get; set; } = \"\"; " + marked + "public void Stamp() => LoadedAt = DateTime.UtcNow; " + LoadsNothing,
            "public interface IStamped { [ServerOnly] void Stamp(); }", "StatelessComponent, IStamped"));

    private const string LoadsTheTime = "[ServerOnly] public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) { LoadedAt = DateTime.UtcNow; return Task.CompletedTask; }";
    private const string LoadedAt = "public DateTime LoadedAt { get; set; } = DateTime.UtcNow; ";
    private const string TakesThroughAMethod = "private string _symbol = \"\"; public Quote(string symbol) { Take(symbol); } private void Take(string symbol) => _symbol = symbol; ";

    [Fact]
    public void ItIsTheComponentsOwn_WhereAConstructorCannotBeFollowed_AndTheServersCodeStandsAfterIt()
    {
        // The constructor ended the reading, so the prefetch below it was never seen: the time of each build was taken
        // for a new argument, and refused what the server loaded.
        Assert.Equal(["_symbol"], Handed(LoadedAt + TakesThroughAMethod + LoadsTheTime));
        Assert.Equal(["_symbol"], Handed(TakesThroughAMethod + LoadedAt + LoadsTheTime));
        Assert.Equal(["_symbol"], Handed(TakesThroughAMethod,
            "public abstract class Row : StatelessComponent { " + LoadedAt + LoadsTheTime + " }", "Row"));
        // A field nobody else sets, and a property that keeps its value in one.
        Assert.Equal(["_symbol"], Handed(TakesThroughAMethod + "private DateTime LoadedAt = DateTime.UtcNow; " + LoadsTheTime));
        Assert.Empty(Handed("private DateTime _at = DateTime.UtcNow; public DateTime LoadedAt { get => _at; set => _at = value; } " + LoadsTheTime));
    }

    [Theory]
    [InlineData("symbol.ToUpperInvariant()")]
    [InlineData("Trimmed(symbol)")]
    public void AMemberACallMakesFromAnArgument_IsHanded_ThoughTheServerWritesItToo(string made)
    {
        var twin = GeneratedTwin($$"""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Quote(string symbol) : StatelessComponent, IServerPrefetch
            {
                public string Title { get; set; } = {{made}};
                private static string Trimmed(string text) => text.Trim();

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    Title += "!";
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text(Title, TypeRole.BodyM);
            }
            """, "Quote");

        Assert.Equal(["title"], NamesOf(twin, "$handed"));
        Assert.Equal(["title"], NamesOf(twin, "$loads"));
    }

    [Theory]
    // A clock read beside an argument, and one a constructor reads, through a property's setter too.
    [InlineData("private DateTime _at; public DateTime LoadedAt { get => _at; set => _at = value; } public Quote(int days) { LoadedAt = DateTime.UtcNow.AddDays(days); }", "")]
    [InlineData("public DateTime LoadedAt { get; set; } private string _symbol; public Quote(string symbol) { _symbol = symbol; LoadedAt = DateTime.UtcNow; }", "_symbol")]
    [InlineData("public DateTime LoadedAt { get; set; } public Quote() { LoadedAt = DateTime.UtcNow; }", "")]
    // An argument, though the member had a start of its own: through a setter, and through a method.
    [InlineData("private DateTime _at = DateTime.UtcNow; public DateTime LoadedAt { get => _at; set => _at = value; } public Quote(DateTime at) { LoadedAt = at; }", "_at")]
    [InlineData("private DateTime LoadedAt = DateTime.UtcNow; public Quote(DateTime at) { Take(at); } private void Take(DateTime at) => LoadedAt = at;", "loadedAt")]
    public void WhatTheServerLoadsOverAStart_IsHanded_OnlyWhereAnArgumentSettlesIt(string members, string handed) =>
        Assert.Equal(handed.Split(',', StringSplitOptions.RemoveEmptyEntries), Handed(members + LoadsTheTime));

    [Theory]
    [InlineData("_flags[at] = true;")]
    [InlineData("_flags[at] ^= true;")]
    public void WhatAnArgumentIndexes_IsHanded(string constructs) =>
        Assert.Equal(["_flags"], Handed(
            "private readonly bool[] _flags = new bool[9]; private int _tries; public Quote(int at) { " + constructs + " _tries++; }" + LoadsNothing));

    [Fact]
    public void AnAbstractPropertyItsBaseLoads_IsNamed() =>
        Assert.Equal(["$price$Quote"], Named("$loads", "public override decimal Price { get; set; } public string Symbol { get; set; } = \"\";", """
            public abstract class Row : StatelessComponent
            {
                public abstract decimal Price { get; set; }
                [ServerOnly] public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) { Price = 10; return Task.CompletedTask; }
            }
            """, "Row"));

    [Fact]
    public void AMemberAConstructorGivesAnArgument_OverAStartOfItsOwn_IsHanded_ThoughTheServerWritesItToo() =>
        Assert.Equal(["_name", "symbol"], Handed("""
            public string Symbol { get; set; } = Guid.NewGuid().ToString();
            private readonly string _name;
            public Quote(string symbol) { _name = symbol; Symbol = _name.Trim(); }
            """ + SpellsTheSymbol));

    private const string SpellsTheSymbol = "[ServerOnly] public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) { Symbol = Symbol.ToUpperInvariant(); return Task.CompletedTask; }";

    [Fact]
    public void AnIndexAConstructorReads_IsNotWhatItIsHanded() =>
        Assert.Equal(["_counts"], Handed(
            "private int _at; private readonly int[] _counts = new int[3]; public Quote(int count) { _counts[_at] = count; }" + LoadsNothing));

    [Fact]
    public void WhatADerivedTypeLoads_ThroughTheMethodItsBaseCalls_IsNamed() =>
        Assert.Equal(["count", "price"], Named("$loads", """
            public decimal Price { get; set; }
            public string Symbol { get; set; } = "";
            private int _own;
            protected override void Load() { Price = 10; _own = 1; }
            protected override int Total { set => Count = value; }
            public int Count { get; set; }
            """, """
            public abstract class Row : StatelessComponent
            {
                protected abstract void Load();
                protected abstract int Total { set; }
                [ServerOnly] public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) { Load(); Total = 3; return Task.CompletedTask; }
            }
            """, "Row"));

    [Theory]
    [InlineData("Price = 10; Count++;", "count,price")]
    // A call for its effect fills, and one whose answer is read does not.
    [InlineData("Rows.AddRange(new[] { Symbol });", "rows")]
    [InlineData("Price = Rows.Count + Symbol.Length;", "price")]
    // An index is read, and what it indexes is written.
    [InlineData("Counts[Symbol.Length] = 3;", "counts")]
    [InlineData("int.TryParse(Symbol, out Number);", "number")]
    // Through a method of the component, and through the setter of another property.
    [InlineData("Load();", "price")]
    [InlineData("Spelled = Symbol;", "symbol")]
    // The component handed on, whole: any of them may be written.
    [InlineData("Filler.Fill(this);", "chosen,count,counts,number,price,rows,symbol")]
    [InlineData("this.Fill();", "chosen,count,counts,number,price,rows,symbol")]
    [InlineData("", "")]
    public void WhatTheServersCodeWrites_OfWhatAParentHands_IsNamed(string body, string loads) =>
        Assert.Equal(loads.Split(',', StringSplitOptions.RemoveEmptyEntries), Named("$loads", $$"""
            public int Number;
            public decimal Price { get; set; }
            public int Count { get; set; }
            public string Symbol { get; set; } = "";
            public bool Chosen { get; set; }
            public List<string> Rows { get; set; } = new();
            public List<int> Counts { get; set; } = new();
            private string Spelled { get => Symbol; set => Symbol = value.ToUpperInvariant(); }
            private int _own;
            private void Load() => Price = 10;
            [ServerOnly] public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) { _own = 1; {{body}} return Task.CompletedTask; }
            """, "public static class Filler { [ServerOnly] public static void Fill(this Quote quote) { } }"));

    [Fact]
    public void ACapturedParameterTheServersCodeWrites_IsNamed()
    {
        var twin = GeneratedTwin("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Quote(string symbol, bool chosen) : StatelessComponent, IServerPrefetch
            {
                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    symbol = symbol.ToUpperInvariant();
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text($"{symbol} {chosen}", TypeRole.BodyM);
            }
            """, "Quote");

        Assert.Equal(["chosen", "symbol"], NamesOf(twin, "$handed"));
        Assert.Equal(["symbol"], NamesOf(twin, "$loads"));
    }

    /// <summary>The container hands a page its service, which its twin keeps where the browser reads it alone. A parent
    /// hands the same to a component of its own, whose twin keeps it either way. <see cref="GeneratedTwin"/> holds the
    /// manifest to the same.</summary>
    [Theory]
    [InlineData("[Page(\"/about\")]", "_title", "")]
    [InlineData("[Page(\"/about\")]", "$\"{_title} {options.Title}\"", "options")]
    [InlineData("", "_title", "options")]
    public void AServiceAPageLoadsFrom_IsHanded_WhereItsBrowserReadsIt(string route, string drawn, string handed)
    {
        var twin = GeneratedTwin($$"""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class SiteOptions { public string Title { get; set; } = ""; }

            {{route}}
            public sealed class About(SiteOptions options) : StatelessComponent, IServerPrefetch
            {
                private string _title = "";

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    _title = options.Title;
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text({{drawn}}, TypeRole.BodyM);
            }
            """, "About");

        Assert.Equal(handed, string.Join(",", NamesOf(twin, "$handed")));
    }

    [Theory]
    [InlineData("CodeEditorController", "editor.Document.LineCount")]
    [InlineData("VisualNode", "(editor is Text ? 1 : 0)")]
    [InlineData("List<CodeEditorController>", "editor.Count")]
    public void ACapturedHandOfTheHost_IsHanded_ThoughItNeverCrosses(string type, string reads)
    {
        // A row is told by the controller its page gave it, as by any argument (#2771).
        var twin = GeneratedTwin($$"""
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Code;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Row({{type}} editor) : StatelessComponent, IServerPrefetch
            {
                private int _lines;

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    _lines = 2;
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text($"{_lines} {{{reads}}}", TypeRole.BodyM);
            }
            """, "Row");

        Assert.Equal(["editor"], NamesOf(twin, "$handed"));
        Assert.Contains("return { _lines: 'declared' };", twin);
    }

    [Fact]
    public void WhatAParentHands_IsNamedByTheSlotTheInstanceHoldsItIn()
    {
        // `title` is a member of the base, and `Kind` one it overrides, so each of the two is held in a slot of the
        // type's own (#2772). Named by its C# name, the parameter was taken for the server's, and what the parent
        // handed next was lost.
        var twin = GeneratedTwin("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public abstract class Shell(string title) : StatelessComponent
            {
                public string Title { get; } = title;
                public virtual string Kind { get; set => field = value.Trim(); } = "";
            }

            public sealed class Home(string title) : Shell("Shop"), IServerPrefetch
            {
                public override string Kind { get; set => field = value.ToUpperInvariant(); } = "";
                private int _visits;

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    _visits = 3;
                    title = title.Trim();
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text($"{title} {Title} {Kind} {_visits}", TypeRole.BodyM);
            }
            """, "Home");

        Assert.Equal(["$kind", "$kind$Home", "title", "title$Home"], NamesOf(twin, "$handed"));
        Assert.Equal(["title$Home"], NamesOf(twin, "$loads"));
        // Each by the name its value crosses under.
        var map = twin[twin.IndexOf("$hydration", StringComparison.Ordinal)..];
        map = map[..map.IndexOf(';')];
        Assert.All(NamesOf(twin, "$handed"), name => Assert.Contains($" {name}: ", map));
    }

    [Fact]
    public void ACapturedParameter_IsHanded_AndAComponentHandedNothing_SaysNothing()
    {
        Assert.Contains("return ['symbol'];", Twin("Quote"));
        Assert.DoesNotContain("$handed", Twin("Stats"));
        Assert.DoesNotContain("$handed", Twin("Badge"));
    }
}
