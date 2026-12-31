using System.Linq.Expressions;
using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;
using static eQuantic.UI.Components.UI;
using FactorySurface = eQuantic.UI.Components.UI;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The declarative factory contract (<see cref="UI"/>): every factory is named EXACTLY like the
/// type it returns and mirrors one of that type's public constructors parameter-for-parameter
/// (same names, same types, same defaults) — named arguments must carry between `new X(…)` and
/// `X(…)` unchanged. A knob is a constructor parameter the factory mirrors (#2122, #2350). Two
/// legal tails may follow the mirrored prefix: OPTIONAL parameters that each correspond to a public
/// init-only property of the type (same name PascalCased, same type — the factory applies them via
/// an object initializer), which is the node's key everywhere, and still a layout node's sizes
/// (#2146) and an engine surface's settings (#2150); and, on containers, one final <c>children</c>
/// parameter. And because the class transpiles to a JS twin, no factory may overload — JS methods
/// cannot.
/// </summary>
public class UiFactoryConformanceTests
{
    /// <summary>
    /// Every surface that MAKES this promise, not only the one that made it first.
    /// <c>eQuantic.UI.Charts.ChartsUI</c> states the identical contract in its own doc — "every
    /// chart and every chart value as a factory named exactly like its type, mirroring its
    /// constructor parameter for parameter" — and nothing read it: before this list, no test in
    /// the tree so much as named the class. A rule that holds on one surface and is unchecked on
    /// the next is a convention, not a contract.
    /// </summary>
    private static readonly Type[] Surfaces =
        [typeof(FactorySurface), typeof(eQuantic.UI.Charts.ChartsUI), typeof(eQuantic.UI.Spreadsheets.SpreadsheetsUI)];

    private static MethodInfo[] AllFactoriesOf(Type surface) =>
        surface.GetMethods(BindingFlags.Public | BindingFlags.Static);

    /// <summary>
    /// Factories that deliberately do NOT mirror a constructor, each for a stated reason. The rule
    /// below is the contract; this is its one documented exception, kept as a list of names so a
    /// second one cannot slip in unnoticed.
    /// <list type="bullet">
    /// <item><c>Gap</c> — wraps the STATIC factory <c>Spacer.Fixed</c>, and cannot be called
    /// <c>Spacer</c> because that name is already the flex factory (no overloads here). Without a
    /// name of its own the rigid spacer is unreachable in any file importing this surface: the
    /// mirrored method shadows the type, so <c>Spacer.Fixed(34)</c> stops compiling.</item>
    /// <item><c>DotBadge</c> — the same shape, for <c>Badge.AsDot</c>. The rule below is what
    /// FINDS these: any type whose static factory sits behind a mirrored name needs one of
    /// these, and <see cref="AStaticFactoryBehindAMirroredName_HasANamedFactory"/> fails until
    /// it gets one.</item>
    /// </list>
    ///
    /// <para>
    /// The list SHRANK once, and how is worth keeping: <c>Glyph</c> was here for an icon PACK's
    /// glyph, because <c>Icon</c> mirrored the curated-enum constructor and this surface has no
    /// overloads. The hole was one layer down — <c>Icon</c> having a constructor per glyph family —
    /// and a curated glyph converting to an <c>IconGlyph</c> implicitly closed it, so the mirrored
    /// name reaches both spellings and the exception had nothing left to do. An entry leaves here
    /// by the shape it names going away, never by being waved through.
    /// </para>
    /// </summary>
    private static readonly HashSet<string> NamedFactories = new() { "Gap", "DotBadge" };

    private static MethodInfo[] FactoriesOf(Type surface) =>
        AllFactoriesOf(surface).Where(method => !NamedFactories.Contains(method.Name)).ToArray();

    /// <summary>Every mirrored factory on every surface — what the contract rules are asked of.</summary>
    private static IEnumerable<MethodInfo> Factories => Surfaces.SelectMany(FactoriesOf);

    [Fact]
    public void EveryFactory_IsNamedExactlyLikeItsReturnType()
    {
        foreach (var factory in Factories)
            factory.Name.Should().Be(factory.ReturnType.Name,
                "a factory is its type minus `new` — any other name breaks the mental model");
    }

    [Fact]
    public void ANamedFactory_StillReturnsAVocabularyNode()
    {
        // The exception is about the NAME, never about what comes back: every factory — mirrored
        // or named — hands back a node the vocabulary already knows.
        foreach (var name in NamedFactories)
        {
            var factory = AllFactoriesOf(typeof(FactorySurface)).Single(m => m.Name == name);
            typeof(eQuantic.UI.Primitives.VisualNode).IsAssignableFrom(factory.ReturnType)
                .Should().BeTrue($"{name} must return a vocabulary node");
        }
    }

    /// <summary>
    /// The trap this whole surface carries, stated as a rule instead of a memory: a mirrored
    /// factory SHADOWS its own type, so any <c>Type.StaticFactory(…)</c> on that type stops
    /// compiling wherever the surface is imported — and the SDK imports it into every file of a
    /// consumer's project, so "wherever" means everywhere. Each one therefore needs a factory
    /// under a name of its own, or it is simply unreachable. <c>Spacer.Fixed</c> was found by a
    /// person writing a page; <c>Badge.AsDot</c> was found by a release review. This finds the
    /// third one on the push that introduces it.
    /// </summary>
    [Fact]
    public void AStaticFactoryBehindAMirroredName_HasANamedFactory()
    {
        var reachableByName = Surfaces.SelectMany(AllFactoriesOf)
            .Where(m => NamedFactories.Contains(m.Name))
            .Select(m => m.ReturnType)
            .ToHashSet();

        var stranded = new List<string>();
        foreach (var factory in Factories)
        {
            var shadowed = factory.ReturnType;
            // A static member of the type that HANDS BACK the type is a construction path — the
            // exact thing the shadowing puts out of reach.
            var staticFactories = shadowed
                .GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(member => member switch
                {
                    MethodInfo method => method.ReturnType == shadowed && !method.IsSpecialName,
                    PropertyInfo property => property.PropertyType == shadowed,
                    FieldInfo field => field.FieldType == shadowed,
                    _ => false,
                })
                .Select(member => $"{shadowed.Name}.{member.Name}");

            foreach (var member in staticFactories)
                if (!reachableByName.Contains(shadowed))
                    stranded.Add(member);
        }

        stranded.Should().BeEmpty(
            "each of these is unreachable while this surface is imported — give it a named factory "
            + "(the Gap/DotBadge shape) and list it in NamedFactories");
    }

    [Fact]
    public void NoFactoryOverloads_TheTwinIsJavaScript()
    {
        // Overloads are checked across EVERY factory, exception or not: the JS twin has one method
        // per name whatever the C# name rule says. Grouped per SURFACE, because each one transpiles
        // to a class of its own — two surfaces sharing a name is not an overload.
        foreach (var surface in Surfaces)
            AllFactoriesOf(surface).GroupBy(m => m.Name).Where(g => g.Count() > 1).Select(g => g.Key)
                .Should().BeEmpty(
                    $"JS class methods cannot overload — one canonical signature per node ({surface.Name})");
    }

    /// <summary>
    /// The mirrored PREFIX of a factory: every parameter but a container's trailing
    /// <c>children</c>, which mirrors no constructor parameter and is checked on its own.
    /// </summary>
    private static ParameterInfo[] MirroredParameters(MethodInfo factory)
    {
        var parameters = factory.GetParameters();
        var hasChildren = parameters.Length > 0 && parameters[^1].Name == "children";
        return hasChildren ? parameters[..^1] : parameters;
    }

    /// <summary>
    /// The public constructor a factory mirrors — the WIDEST one that does, which is the rule the
    /// generator already applies to an app's own components, and the one a factory body calls.
    /// <para>
    /// Both tests below read this same answer on purpose: one asserts that it exists, the other
    /// CALLS it. A mirroring rule that drifted between them would measure a factory against a
    /// constructor it does not actually mirror, and report the difference as the factory's fault.
    /// </para>
    /// </summary>
    private static ConstructorInfo? MirroredConstructor(MethodInfo factory)
    {
        var mirrored = MirroredParameters(factory);
        return factory.ReturnType.GetConstructors()
            .OrderByDescending(ctor => ctor.GetParameters().Length)
            .FirstOrDefault(ctor =>
            {
                var ctorParameters = ctor.GetParameters();
                if (ctorParameters.Length > mirrored.Length) return false;
                var prefixMirrors = ctorParameters.Zip(mirrored[..ctorParameters.Length]).All(pair =>
                    pair.First.Name == pair.Second.Name
                    && pair.First.ParameterType == pair.Second.ParameterType
                    && pair.First.HasDefaultValue == pair.Second.HasDefaultValue
                    && Equals(pair.First.RawDefaultValue, pair.Second.RawDefaultValue));
                if (!prefixMirrors) return false;

                // Parameters past the constructor are the SEMANTIC tail: each one must be optional
                // and land on a public INIT-ONLY property of the same name and type —
                // that is the object initializer the factory body writes, stated as a rule.
                return mirrored[ctorParameters.Length..].All(parameter =>
                    parameter.HasDefaultValue && TailProperty(factory.ReturnType, parameter) is not null);
            });
    }

    /// <summary>
    /// The init-only property a tail parameter lands on: same name PascalCased, same type, and
    /// INIT-ONLY as claimed — the compiler marks an init accessor with the IsExternalInit modreq.
    /// A plain mutable setter is a different contract; the vocabulary's nodes are immutable after
    /// construction, and a tail that quietly landed on a mutable property would hide that a node
    /// broke the rule.
    /// </summary>
    private static PropertyInfo? TailProperty(Type node, ParameterInfo parameter) =>
        parameter.Name is { Length: > 0 } name
        && node.GetProperty(char.ToUpperInvariant(name[0]) + name[1..])
            is { SetMethod: { IsPublic: true } setter } property
        && property.PropertyType == parameter.ParameterType
        && setter.ReturnParameter.GetRequiredCustomModifiers()
            .Any(modifier => modifier.FullName == "System.Runtime.CompilerServices.IsExternalInit")
            ? property
            : null;

    [Fact]
    public void EveryFactory_MirrorsAPublicConstructorParameterForParameter()
    {
        foreach (var factory in Factories)
        {
            var parameters = factory.GetParameters();
            if (parameters.Length > 0 && parameters[^1].Name == "children")
            {
                parameters[^1].ParameterType.Should().Be(typeof(VisualNode[]),
                    $"{factory.Name}: children is always a VisualNode[] collection expression");
                parameters[^1].HasDefaultValue.Should().BeTrue(
                    $"{factory.Name}: children must be omittable");
            }

            MirroredConstructor(factory).Should().NotBeNull(
                $"{factory.Name} must mirror a public {factory.ReturnType.Name} constructor exactly "
                + "(names, types, defaults), optionally followed by a tail of optional parameters "
                + "that each match an init-only property (name, type) — named arguments carry "
                + "between the two forms");
        }
    }

    private static void Marked([System.ComponentModel.DataAnnotations.AllowedValues(1, 2, ErrorMessage = "One or two.")] int count) { }

    /// <summary>
    /// A mirrored parameter allows what its constructor's allows (#1776): the build reads a constant
    /// against the <c>[AllowedValues]</c> of the parameter the CALL binds (EQ3106), and a screen calls the
    /// factory, so a mark on the constructor alone let the factory take what
    /// <c>new</c> refused. Its words travel too, since they are what the error says.
    /// </summary>
    [Fact]
    public void EveryMirroredParameter_AllowsWhatItsConstructorAllows()
    {
        static (string Values, string? Why)? Allowed(ParameterInfo parameter) =>
            parameter.GetCustomAttribute<System.ComponentModel.DataAnnotations.AllowedValuesAttribute>() is { } allowed
                ? (string.Join(", ", allowed.Values), allowed.ErrorMessage)
                : null;

        foreach (var factory in Factories)
        {
            if (MirroredConstructor(factory) is not { } constructor) continue;
            var parameters = constructor.GetParameters();
            foreach (var (parameter, index) in parameters.Select((parameter, index) => (parameter, index)))
            {
                var mine = Allowed(factory.GetParameters()[index]);
                Allowed(parameter).Should().Be(mine,
                    $"{factory.Name}'s '{parameter.Name}' must allow what new {constructor.DeclaringType!.Name}(…)'s allows");
            }
        }

        // No parameter of the SDK's catalog is marked today (#2571 took the icon's), so the reader is shown a mark it
        // must find: a rule that found no mark would read nothing.
        Allowed(typeof(UiFactoryConformanceTests).GetMethod(nameof(Marked), BindingFlags.NonPublic | BindingFlags.Static)!
            .GetParameters()[0]).Should().Be(("1, 2", "One or two."));
    }

    /// <summary>
    /// The VALUE question the shape rule above cannot ask (#259): a tail parameter's default is
    /// written in the FACTORY's signature, and the body applies it through an object initializer —
    /// so an omitted argument OVERWRITES whatever the property initializes itself to. Where the two
    /// disagree, <c>X(…)</c> and <c>new X(…)</c> build different nodes from the same arguments,
    /// which is the one promise this surface exists to make.
    ///
    /// <para>
    /// Asked by INVOCATION rather than by reading the signature, because only invocation can see an
    /// initializer: reflection cannot read <c>= SizeValue.Fill</c> at all. So the factory is called
    /// with every optional argument omitted, the mirrored constructor is called with the SAME
    /// prefix, and each tail property is compared across the two. That also keeps a legitimate tail
    /// whose default REPEATS the initializer (<c>Slider.Max</c>) — a rule that merely banned
    /// tails over initialized properties would have failed that one and cost the parameter.
    /// </para>
    ///
    /// <para>
    /// Measured on the mutation #251 fenced by hand: adding
    /// <c>SizeValue width = default, SizeValue height = default</c> to <c>UI.WebFrame</c>, whose two
    /// sizes were init properties then, and applying them failed HERE, naming both properties.
    /// </para>
    /// </summary>
    [Fact]
    public void OmittingEveryTail_BuildsWhatNewBuilds()
    {
        var disagreements = new List<string>();
        var unmeasured = new List<string>();

        foreach (var factory in Factories)
        {
            // A factory that mirrors nothing is the test above's failure, not this one's.
            if (MirroredConstructor(factory) is not { } constructor) continue;

            var parameters = factory.GetParameters();
            var prefixParameters = constructor.GetParameters();
            var tail = MirroredParameters(factory)[prefixParameters.Length..];
            if (tail.Length == 0) continue;

            if (!FactoryArguments.For(prefixParameters, out var prefix, out var why))
            {
                unmeasured.Add($"{Named(factory)}: {why}");
                continue;
            }

            var arguments = new object?[parameters.Length];
            Array.Copy(prefix, arguments, prefix.Length);
            for (var i = prefix.Length; i < arguments.Length; i++)
                arguments[i] = FactoryArguments.Omitted(parameters[i]);

            object written, made;
            try
            {
                written = constructor.Invoke(prefix);
                made = factory.Invoke(null, arguments)!;
            }
            catch (TargetInvocationException failure)
            {
                unmeasured.Add($"{Named(factory)}: {failure.InnerException?.Message ?? failure.Message}");
                continue;
            }

            foreach (var parameter in tail)
            {
                var property = TailProperty(factory.ReturnType, parameter)!;
                var omitted = property.GetValue(made);
                var byNew = property.GetValue(written);
                if (!Equals(omitted, byNew))
                    disagreements.Add($"{Named(factory)}: omitting `{parameter.Name}` gives "
                        + $"{Show(omitted)} where new gives {Show(byNew)}");
            }
        }

        // Joined rather than asserted as collections: a sweep that found four disagreements must
        // NAME four, and an empty-collection failure prints one of them.
        string.Join("\n", unmeasured).Should().BeEmpty(
            "a factory this check cannot CALL is a factory nobody measured — teach FactoryArguments the "
            + "type it names, rather than letting the surface answer green for a tail no one read");
        string.Join("\n", disagreements).Should().BeEmpty(
            "a tail parameter's default IS the property's default once the factory applies it "
            + "through an object initializer — where the two differ, the same arguments build two "
            + "different nodes and every contract test stays green");
    }

    /// <summary>
    /// The other half of the same question: a tail the factory DECLARES and never assigns. The
    /// shape rule cannot see a body, and <see cref="OmittingEveryTail_BuildsWhatNewBuilds"/> reads
    /// only what an omitted argument leaves behind — so a factory that takes <c>label</c> and
    /// forgets <c>Label = label</c> satisfies both, and drops the argument a screen passed it.
    ///
    /// <para>
    /// Each tail is varied ALONE, from the value omitting it gives, so a failure names the one
    /// parameter that went missing rather than the factory. Mutation: delete any single assignment
    /// from an initializer in <c>UI</c> and this names it.
    /// </para>
    /// </summary>
    [Fact]
    public void EveryTailTheFactoryDeclares_IsAppliedByItsBody()
    {
        var dropped = new List<string>();
        var unmeasured = new List<string>();

        foreach (var factory in Factories)
        {
            if (MirroredConstructor(factory) is not { } constructor) continue;

            var parameters = factory.GetParameters();
            var prefixParameters = constructor.GetParameters();
            var tail = MirroredParameters(factory)[prefixParameters.Length..];
            if (tail.Length == 0) continue;

            if (!FactoryArguments.For(prefixParameters, out var prefix, out var why))
            {
                unmeasured.Add($"{Named(factory)}: {why}");
                continue;
            }

            for (var t = prefix.Length; t < prefix.Length + tail.Length; t++)
            {
                var parameter = parameters[t];
                var omitted = FactoryArguments.Omitted(parameter);

                // A type with ONE inhabitant has no other value to arrive as, so a dropped tail
                // over it is unobservable — there is nothing to measure rather than something
                // unmeasured. Asked of the type rather than listed by name: the day the enum takes
                // a second member, this check starts varying it without anyone remembering to.
                if (parameter.ParameterType.IsEnum && Enum.GetValues(parameter.ParameterType).Length == 1)
                    continue;

                if (!FactoryArguments.TryVary(parameter.ParameterType, omitted, 0, out var varied))
                {
                    unmeasured.Add($"{Named(factory)}.{parameter.Name}: nothing tells a "
                        + $"{parameter.ParameterType.Name} apart from the value omitting it gives");
                    continue;
                }

                var arguments = new object?[parameters.Length];
                Array.Copy(prefix, arguments, prefix.Length);
                for (var i = prefix.Length; i < arguments.Length; i++)
                    arguments[i] = FactoryArguments.Omitted(parameters[i]);
                arguments[t] = varied;

                object made;
                try
                {
                    made = factory.Invoke(null, arguments)!;
                }
                catch (TargetInvocationException failure)
                {
                    unmeasured.Add($"{Named(factory)}.{parameter.Name}: "
                        + (failure.InnerException?.Message ?? failure.Message));
                    continue;
                }

                var landed = TailProperty(factory.ReturnType, parameter)!.GetValue(made);
                if (!Equals(landed, varied))
                    dropped.Add($"{Named(factory)}: `{parameter.Name}` = {Show(varied)} arrives as "
                        + $"{Show(landed)}");
            }
        }

        string.Join("\n", unmeasured).Should().BeEmpty(
            "a tail this check cannot vary is a tail nobody measured — teach FactoryArguments the type it "
            + "names");
        string.Join("\n", dropped).Should().BeEmpty(
            "a factory declaring a parameter it never applies takes an argument from a screen and "
            + "throws it away — silently, since the node it hands back is perfectly valid");
    }

    /// <summary>
    /// Every argument a factory takes for its type's constructor lands on the property it is named for, and on no
    /// other (#2350). The two tail checks above read what an object initializer sets, and a knob the constructor
    /// takes is not one: a constructor that assigned <c>enabled</c> to <c>Nests</c>, or a factory that handed the two
    /// on in the other order, passed every check here. Each argument is varied ALONE, from what leaving it out gives,
    /// and the properties named like the others are read again beside its own.
    /// <para>
    /// A component that keeps an argument to itself holds it in the field of its name, which is read where there is no
    /// property. A parameter held under neither is named in <see cref="HeldOtherwise"/> with where it is held, compared
    /// both ways, so a line that no longer holds fails.
    /// </para>
    /// </summary>
    [Fact]
    public void EveryArgument_LandsOnThePropertyItIsNamedFor_AndOnNoOther()
    {
        var astray = new List<string>();
        var unmeasured = new List<string>();
        var otherwise = new SortedSet<string>(StringComparer.Ordinal);
        var measured = 0;

        foreach (var factory in Factories)
        {
            if (MirroredConstructor(factory) is not { } constructor) continue;
            var mirrored = constructor.GetParameters();
            if (mirrored.Length == 0) continue;
            if (!FactoryArguments.For(mirrored, out var prefix, out var why))
            {
                unmeasured.Add($"{Named(factory)}: {why}");
                continue;
            }

            var parameters = factory.GetParameters();
            var arguments = prefix.Concat(parameters[prefix.Length..].Select(FactoryArguments.Omitted)).ToArray();
            var held = mirrored.Select(parameter => HeldAs(factory.ReturnType, parameter.Name!)).ToArray();

            object?[] Held(object?[] from)
            {
                var made = factory.Invoke(null, from)!;
                return held.Select(read => read?.Invoke(made)).ToArray();
            }

            for (var at = 0; at < mirrored.Length; at++)
            {
                var knob = $"{Named(factory)}.{mirrored[at].Name}";
                if (held[at] is null)
                {
                    otherwise.Add(knob);
                    continue;
                }
                var type = mirrored[at].ParameterType;
                if (type.IsEnum && Enum.GetValues(type).Length == 1) continue;
                var given = arguments;
                if (Beside.TryGetValue(knob, out var beside))
                {
                    given = [.. arguments];
                    given[Array.FindIndex(mirrored, parameter => parameter.Name == beside.Parameter)] = beside.Value;
                }
                if (!FactoryArguments.TryVary(mirrored[at], given[at], out var varied))
                {
                    unmeasured.Add($"{knob}: nothing tells a {type.Name} apart from the value omitting it gives");
                    continue;
                }

                object?[] before, after;
                try
                {
                    before = Held(given);
                    after = Held([.. given[..at], varied, .. given[(at + 1)..]]);
                }
                catch (TargetInvocationException failure)
                {
                    unmeasured.Add($"{knob}: {failure.InnerException?.Message ?? failure.Message}");
                    continue;
                }

                measured++;
                if (!Equals(after[at], varied)) astray.Add($"{knob} = {Show(varied)} arrives as {Show(after[at])}");
                for (var other = 0; other < mirrored.Length; other++)
                    if (other != at && !Equals(before[other], after[other]))
                        astray.Add($"{knob} = {Show(varied)} moves {mirrored[other].Name} from {Show(before[other])} to {Show(after[other])}");
            }
        }

        using var _ = new AssertionScope();
        string.Join("\n", unmeasured).Should().BeEmpty("an argument this check cannot vary is an argument nobody measured");
        string.Join("\n", astray).Should().BeEmpty("a screen names an argument for the property it reads back");
        otherwise.Should().BeEquivalentTo(HeldOtherwise.Keys, "a parameter is held under its own name, or the list says as what");
        measured.Should().BeGreaterThan(400, "the check reads every surface, or it holds on nothing");
    }

    /// <summary>Reads what a type holds of a constructor's parameter: the property of its name, or the private field of
    /// its name. Null where it has neither.</summary>
    private static Func<object, object?>? HeldAs(Type type, string parameter)
    {
        if (type.GetProperty(char.ToUpperInvariant(parameter[0]) + parameter[1..]) is { } property) return property.GetValue;
        return type.GetField("_" + parameter, BindingFlags.Instance | BindingFlags.NonPublic) is { } field ? field.GetValue : null;
    }

    /// <summary>Where a type holds a parameter it keeps no property and no field of the name of.</summary>
    private static readonly Dictionary<string, string> HeldOtherwise = new(StringComparer.Ordinal)
    {
        ["UI.CustomMultiChildLayout.layoutDelegate"] = "Delegate: `delegate` is a word of C#'s, so no parameter takes it plain",
        ["UI.CustomSingleChildLayout.layoutDelegate"] = "Delegate: `delegate` is a word of C#'s, so no parameter takes it plain",
    };

    /// <summary>The argument given beside a varied one that means nothing, or something else, without it.</summary>
    private static readonly Dictionary<string, (string Parameter, object Value)> Beside = new(StringComparer.Ordinal)
    {
        // A repeat runs from `from` to the value, and is refused with nowhere to start.
        ["UI.AnimatedBuilder.repeat"] = ("from", 1d),
        // A vector given no height is a square of its size, so its size alone moves both.
        ["UI.Vector.size"] = ("height", 12f),
    };

    /// <summary>A factory as a reader finds it: the surface it is on, then its own name.</summary>
    private static string Named(MethodInfo factory) =>
        $"{factory.DeclaringType!.Name}.{factory.Name}";

    private static string Show(object? value) => value switch
    {
        null => "null",
        // Quoted, because the empty string a dropped tail answers with is otherwise invisible in
        // the failure — "arrives as " reads as a truncated message rather than as the finding.
        string text => $"\"{text}\"",
        _ => value.ToString() ?? value.GetType().Name,
    };

    /// <summary>
    /// The vocabulary nodes a consumer can still only reach with <c>new</c>, each with its reason: a
    /// new node with no factory has to be written down here.
    ///
    /// <para>
    /// "Trees are written with FACTORIES, never <c>new</c>" is the authoring rule, and until this
    /// test nothing checked it against the vocabulary — <see cref="TheCoreVocabulary_IsCovered"/>
    /// names seven factories every screen starts from and says nothing about the other thirty. A
    /// reviewer caught <c>LiveRegion</c> shipping without one, which is how the six that used to
    /// be listed here came to be counted at all (#251).
    /// </para>
    ///
    /// <para>
    /// Emptying it cost two SHAPE changes rather than six methods, which is what the list was for:
    /// <c>Navigable</c> took its rows FIRST, alone among the vocabulary's multi-child nodes, and
    /// <c>WebFrame</c> had no constructor at all — an address and an inline document as two
    /// nullable strings, with which one won written down in the web realizer's prose. A factory
    /// over that shape would have put the precedence in the SDK's public signature, so the
    /// exclusion became <see cref="WebContent"/> instead.
    /// </para>
    ///
    /// <para>
    /// <c>Theme</c> is here for a name: the SDK puts <c>using static UI</c> in
    /// every file of an app, so a factory called <c>Theme</c> shadows any type an app already calls
    /// <c>Theme</c>, and <c>Theme.Serif</c> stops compiling (CS0119), as a real app's did
    /// (<c>ReferencedProjectRefusalTests</c>). Nothing in the SDK places one yet; the slice that does
    /// (#1387) names its factory, and the entry leaves with it.
    /// </para>
    /// <para>
    /// <c>HeroPicture</c> is the other (#1561), and no screen reaches it at all: a flight makes it and hands it to the
    /// app's builders, and one an app made would hold a drawing no realizer knows.
    /// </para>
    /// </summary>
    private static readonly string[] ReachableOnlyByNew = ["HeroPicture", "Theme"];

    /// <summary>
    /// Every node in the vocabulary is reachable through the declarative surface, or is named above.
    /// The set is compared BOTH WAYS on purpose: a node that gains a factory fails here too, so the
    /// list above cannot quietly keep an entry it no longer owns.
    /// </summary>
    [Fact]
    public void EveryVocabularyNode_IsReachableThroughTheSurface()
    {
        var factories = AllFactoriesOf(typeof(FactorySurface))
            .Select(method => method.Name).ToHashSet(StringComparer.Ordinal);

        var missing = typeof(VisualNode).Assembly.GetExportedTypes()
            .Where(type => type is { IsAbstract: false, IsPublic: true }
                && typeof(VisualNode).IsAssignableFrom(type))
            .Select(type => type.Name)
            .Where(name => !factories.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        missing.Should().BeEquivalentTo(ReachableOnlyByNew,
            "a node with no factory is a node a screen has to reach with `new`, against the one "
            + "authoring rule this surface exists to keep — add the factory, or add the name above "
            + "with the reason it cannot have one");
    }

    [Fact]
    public void TheCoreVocabulary_IsCovered()
    {
        var names = FactoriesOf(typeof(FactorySurface)).Select(m => m.Name).ToHashSet();
        names.Should().Contain(["Column", "Row", "Grid", "Stack", "Box", "Text", "Button"],
            "the layout containers and the flagship atoms are the factories every screen starts from");
    }

    [Fact]
    public void ContainerFactories_ActuallyCollectTheirChildren()
    {
        // Written exactly as a consumer writes it: `using static eQuantic.UI.Components.UI`.
        // children is TRAILING (the container contract), so it is named once a container takes more
        // than a gap — the alignment knobs sit between them.
        var column = Column(Space.S3, children: [Text("a"), Spacer()]);
        column.Gap.Should().Be((Space)Space.S3);
        column.Children.Should().HaveCount(2);

        Row().Children.Should().BeEmpty();
        Grid([GridTrack.Flex(), GridTrack.Flex()], Space.S2, children: [Text("x")])
            .Children.Should().HaveCount(1);
        Stack(Alignment.Center, children: [Text("y")]).Children.Should().HaveCount(1);
    }

    /// <summary>
    /// The other half of the tail rule (#2074): every knob a node takes at construction, an init-only property its type
    /// declares (its own bases included), is reached by its factory, as a constructor parameter the factory mirrors or
    /// as a tail of its own. The tail rule ALLOWED such a parameter and never REQUIRED one, so
    /// <c>Shortcut.FocusScoped</c> could only be set as <c>new Shortcut(…) { FocusScoped = true }</c>, against the
    /// rule that trees are written with factories. The knobs <see cref="VisualNode"/> and <see cref="SingleChildNode"/>
    /// carry for every node (<c>Key</c>, <c>Bookmark</c>, <c>AlignSelf</c>, <c>Child</c>…) are the whole vocabulary's
    /// and are not counted here; <c>Key</c> is every factory's last tail, which
    /// <see cref="EveryFactoryOfANode_TakesAKey_AsItsLastTail"/> holds.
    /// <para>
    /// The knobs no factory reached when the rule arrived are a LIST rather than a waiver,
    /// <c>Coverage/factory-knobs.baseline.txt</c>, which may ONLY SHRINK, each line with its reason. A knob that is not
    /// on it fails here: reach it from its factory. The regenerator (<c>EQ_UPDATE_FACTORY_KNOBS_BASELINE=1</c>) is for
    /// a removal: it keeps every reason and every line still measured, and writes no line for a new knob.
    /// </para>
    /// </summary>
    [Fact]
    public void EveryInitOnlyKnob_IsReachedByItsFactory()
    {
        var measured = UnreachedKnobs();
        var committed = CommittedKnobs();

        if (Environment.GetEnvironmentVariable(KnobsUpdateVariable) == "1")
        {
            File.WriteAllText(KnobsBaselinePath(),
                string.Join("\n", File.ReadAllLines(KnobsBaselinePath()).TakeWhile(line => line.StartsWith('#')))
                + "\n" + string.Join("\n", committed.Where(entry => measured.Contains(entry.Key))
                    .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                    .Select(entry => $"{entry.Key}  {entry.Value}")) + "\n");
            return;
        }

        var unlisted = measured.Where(knob => !committed.ContainsKey(knob)).Order(StringComparer.Ordinal).ToList();
        Assert.True(unlisted.Count == 0,
            "A factory reaches every knob its type takes at construction: a constructor parameter it mirrors, or an "
            + "optional tail named like the knob. The baseline is for the knobs measured when the rule arrived, never a "
            + "new one. Not reached:\n  " + string.Join("\n  ", unlisted));

        var stale = committed.Keys.Where(knob => !measured.Contains(knob)).Order(StringComparer.Ordinal).ToList();
        Assert.True(stale.Count == 0,
            $"These knobs are reached now, or gone: regenerate the baseline ({KnobsUpdateVariable}=1) so the removal "
            + "is on record:\n  " + string.Join("\n  ", stale));

        var unexplained = committed.Where(entry => entry.Value.Length == 0).Select(entry => entry.Key)
            .Order(StringComparer.Ordinal).ToList();
        Assert.True(unexplained.Count == 0,
            "A baseline line says why its knob is there:\n  " + string.Join("\n  ", unexplained));
    }

    /// <summary>
    /// Every factory that builds a node takes the node's key, as its last tail and before a container's
    /// <c>children</c> (#2500): the identity both targets match a list's children by, which an app could set only
    /// with <c>new</c> before. The mirrored factories are held to applying it by the tail tests above, as any tail;
    /// the named ones, which those leave out, are invoked here.
    /// </summary>
    [Fact]
    public void EveryFactoryOfANode_TakesAKey_AsItsLastTail()
    {
        var without = new List<string>();
        foreach (var factory in Surfaces.SelectMany(AllFactoriesOf).Where(factory => typeof(VisualNode).IsAssignableFrom(factory.ReturnType)))
        {
            var parameters = factory.GetParameters();
            var at = parameters.Length > 0 && parameters[^1].Name == "children" ? parameters.Length - 2 : parameters.Length - 1;
            if (at < 0 || parameters[at] is not { Name: "key", HasDefaultValue: true, DefaultValue: null } key
                || key.ParameterType != typeof(string))
                without.Add(Named(factory));
        }

        without.Should().BeEmpty("a node's key is every factory's last tail, so a tree keys a node without `new`");
        Gap(8, key: "gap").Key.Should().Be("gap");
        DotBadge(key: "dot").Key.Should().Be("dot");
    }

    private const string KnobsUpdateVariable = "EQ_UPDATE_FACTORY_KNOBS_BASELINE";

    /// <summary>The init-only knobs each factory's type declares, its own bases included and the node bases left
    /// out, that no parameter of the factory carries by name, as <c>Factory.Knob</c>.</summary>
    private static HashSet<string> UnreachedKnobs()
    {
        var everyNodes = new HashSet<Type> { typeof(VisualNode), typeof(SingleChildNode) };
        var unreached = new HashSet<string>(StringComparer.Ordinal);
        foreach (var factory in Factories)
        {
            var parameters = factory.GetParameters().Select(parameter => parameter.Name!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var property in factory.ReturnType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.DeclaringType is null || everyNodes.Contains(property.DeclaringType)) continue;
                if (property.SetMethod is not { IsPublic: true } setter
                    || !setter.ReturnParameter.GetRequiredCustomModifiers()
                        .Any(modifier => modifier.FullName == "System.Runtime.CompilerServices.IsExternalInit"))
                    continue;
                if (!parameters.Contains(property.Name)) unreached.Add($"{factory.Name}.{property.Name}");
            }
        }

        return unreached;
    }

    private static Dictionary<string, string> CommittedKnobs()
    {
        var committed = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadAllLines(KnobsBaselinePath()))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var fields = line.Split("  ", 2, StringSplitOptions.TrimEntries);
            committed[fields[0]] = fields.Length > 1 ? fields[1] : "";
        }

        return committed;
    }

    private static string KnobsBaselinePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("repository root not found"),
            "tests", "eQuantic.UI.Web.Tests", "Coverage", "factory-knobs.baseline.txt");
    }
}
