using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A default interface member reaches the twin of every class that relies on it (#414), whichever
/// emitter writes the class: a plain class, as <c>PlainTextLanguage</c> is, and a component. The
/// record and struct path is executed on both sides by <c>DefaultInterfaceMemberConformanceTests</c>.
/// </summary>
public class DefaultInterfaceMemberEmissionTests
{
    private static readonly Dictionary<string, string> Files = new()
    {
        ["IStyled.cs"] = """
            namespace App;
            public interface IStyled
            {
                string Name { get; }
                Spacing Gaps => new Spacing(4);
                string Caption() => Name + "!";
            }
            """,
        // Spacing is named only by the interface's default, never by a class that relies on it.
        ["Spacing.cs"] = "namespace App; public sealed record Spacing(int Width);",
        ["Plain.cs"] = """
            namespace App;
            public sealed class Plain : IStyled
            {
                public string Name => "plain";
            }
            """,
        ["Custom.cs"] = """
            namespace App;
            public sealed class Custom : IStyled
            {
                public string Name => "custom";
                public Spacing Gaps => new Spacing(8);
            }
            """,
        ["Badge.cs"] = """
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;
            namespace App;
            public sealed class Badge : StatelessComponent, IStyled
            {
                public string Name => "badge";
                public override VisualNode Build(ComponentContext context) => new Text(((IStyled)this).Caption());
            }
            """,
        // An app's own language, against the code engine's ASSEMBLY: ICodeLanguage is metadata here,
        // as it is in every app, and the runtime carries its defaults.
        ["Words.cs"] = """
            using System.Collections.Generic;
            using eQuantic.UI.Code;
            namespace App;
            public sealed class Words : ICodeLanguage
            {
                public string Name => "words";
                public CodeState Tokenize(string line, CodeState state, List<CodeToken> into) => state;
            }
            """,
        // Two defaults that lower to one name: the twin holds one member per name.
        ["Doubled.cs"] = """
            namespace App;
            public interface IAlpha { string Mark() => "a"; }
            public interface IBeta { string Mark() => "b"; }
            public sealed class Doubled : IAlpha, IBeta { public int N; }
            """,
        // A default that reaches a static of its interface, which the interface's module holds (#2655).
        ["Wrapped.cs"] = """
            namespace App;
            public interface IWrapping
            {
                string Show() => Wrap("x");
                private static string Wrap(string text) => "<" + text + ">";
            }
            public sealed class Wrapped : IWrapping { public int N; }
            """,
        // One that reaches a generic interface's own static, which C# keeps for each closed type.
        ["Counted.cs"] = """
            namespace App;
            public interface ICounted<T>
            {
                static int Count;
                int Next() => ++Count;
            }
            public sealed class Counted : ICounted<int> { public int N; }
            """,
        // One that applies an operator of a generic interface, a static no name in the default says.
        ["Vector.cs"] = """
            namespace App;
            public interface IVector<T>
            {
                static int Made;
                static IVector<T> operator +(IVector<T> a, IVector<T> b) { Made++; return b; }
                IVector<T> Twice() => this + this;
            }
            public sealed class Vector : IVector<int> { public int N; }
            """,
        // One whose condition asks a generic interface's own `operator true`, which no syntax says at all.
        ["Verdict.cs"] = """
            namespace App;
            public interface IVerdict<T>
            {
                static int Asked;
                static bool operator true(IVerdict<T> a) { Asked++; return true; }
                static bool operator false(IVerdict<T> a) => false;
                string Say() => this ? "yes" : "no";
            }
            public sealed class Verdict : IVerdict<int> { public int N; }
            """,
        // One that applies an operator of an interface that keeps one set of statics.
        ["Coin.cs"] = """
            namespace App;
            public interface ICoin
            {
                static ICoin operator +(ICoin a, ICoin b) => b;
                ICoin Twice() => this + this;
            }
            public sealed class Coin : ICoin { public int N; }
            """,
        // Two that read, through a type parameter, a static each type has of its own, beside one the interface holds.
        ["Zeroed.cs"] = """
            namespace App;
            public interface IZeroed { static abstract int Zero { get; } static virtual int One => 1; static int Two => 2; }
            public sealed class Zeroed : IZeroed { public static int Zero => 0; public int N; }
            """,
        ["ReadsZero.cs"] = """
            namespace App;
            public interface IReadsZero<T> where T : IZeroed { int Get() => T.Zero; }
            public sealed class ReadsZero : IReadsZero<Zeroed> { public int N; }
            """,
        ["ReadsOne.cs"] = """
            namespace App;
            public interface IReadsOne<T> where T : IZeroed { int Get() => T.One; }
            public sealed class ReadsOne : IReadsOne<Zeroed> { public int N; }
            """,
        // A type named only in a default method's signature.
        ["Canvas.cs"] = """
            namespace App;
            public interface IDraw { string Draw(Spacing gap) => "drawn"; }
            public sealed class Canvas : IDraw { public int N; }
            """,
        // A field on the name of a default: the twin would hold two members named `mark`.
        ["FieldClash.cs"] = """
            namespace App;
            public interface IFielded { string Mark() => "m"; }
            public sealed class FieldClash : IFielded { public int Mark; }
            """,
        // A private helper no default calls, on a name the class uses: neither copied nor a clash.
        ["Quiet.cs"] = """
            namespace App;
            public interface IHidden
            {
                string Show() => "shown";
                private string Hidden() => "helper";
            }
            public sealed class Quiet : IHidden { public int Hidden; }
            """,
        // A type named only inside a generic argument of a default's parameter.
        ["Converter.cs"] = """
            namespace App;
            public interface IConvert { int Convert(System.Func<Spacing, int> measure) => 0; }
            public sealed class Converter : IConvert { public int N; }
            """,
        // Along the chain (found in review, #418): a derived field on the name of a default its base takes.
        ["ChainDerived.cs"] = """
            namespace App;
            public interface IChained { string Mark() => "m"; }
            public class ChainBase : IChained { public int N; }
            public sealed class ChainDerived : ChainBase { public int Mark; }
            """,
        // A derived member that implements the default's interface member, because it lists the interface again.
        ["Relisted.cs"] = """
            namespace App;
            public sealed class Relisted : ChainBase, IChained { public string Mark() => "r"; }
            """,
        // A default on the name of a member a base declares.
        ["Labelled.cs"] = """
            namespace App;
            public class Holder { public int Label; }
            public interface ILabel { string Label() => "l"; }
            public sealed class Labelled : Holder, ILabel { public int Own; }
            """,
        // Two defaults of different interface members, one taken by the base and one by the derived class.
        ["SecondDerived.cs"] = """
            namespace App;
            public interface IFirst { string Tag() => "1"; }
            public interface ISecond { string Tag() => "2"; }
            public class FirstBase : IFirst { public int N; }
            public sealed class SecondDerived : FirstBase, ISecond { public int Own; }
            """,
        // A derived class that lists an interface overriding its base's default takes the more specific one.
        ["LoudSpeaker.cs"] = """
            namespace App;
            public interface ISpeaker { string Speak() => "soft"; }
            public interface ILoudSpeaker : ISpeaker { string ISpeaker.Speak() => "LOUD"; }
            public class SoftSpeaker : ISpeaker { public int N; }
            public sealed class LoudSpeaker : SoftSpeaker, ILoudSpeaker { public int Own; }
            """,
        // A derived field on the name of a helper its base takes with the default that calls it.
        ["HelpedDerived.cs"] = """
            namespace App;
            public interface IHelped
            {
                string Show() => Wrap("x");
                private string Wrap(string text) => "<" + text + ">";
            }
            public class HelpedBase : IHelped { public int N; }
            public sealed class HelpedDerived : HelpedBase { public int Wrap; }
            """,
        // A class over the foreign interface above, declared in the vocabulary's namespace.
        ["Foreigner.cs"] = """
            namespace App;
            public sealed class Foreigner : eQuantic.UI.Code.IForeignLanguage { public int N; }
            """,
        // A default indexer: a twin has no form for one (#427).
        ["Indexed.cs"] = """
            namespace App;
            public interface IIndexed { int this[int i] => i * 2; }
            public sealed class Indexed : IIndexed { public int N; }
            """,
        // An explicit implementation of one interface beside another's default of the same name.
        ["Twice.cs"] = """
            namespace App;
            public interface IOne { string M(); }
            public interface ITwo { string M() => "two"; }
            public sealed class Twice : IOne, ITwo { string IOne.M() => "one"; }
            """,
        // A static of the interface reached through a private helper, not by the default itself.
        ["Deep.cs"] = """
            namespace App;
            public interface IDeep
            {
                string Show() => Wrap("x");
                private string Wrap(string text) => Bracket(text);
                private static string Bracket(string text) => "<" + text + ">";
            }
            public sealed class Deep : IDeep { public int N; }
            """,
        // An event on the name of a default: an event lowers to an instance field.
        ["Eventful.cs"] = """
            namespace App;
            public interface INotify { string Changed() => "changed"; }
            public sealed class Eventful : INotify { public event System.Action Changed; }
            """,
        // A default event (#1511): its accessors are the twin's, under the names every subscription calls.
        ["Rung.cs"] = """
            namespace App;
            public static class RangCounter { public static int N; }
            public interface IBell { event System.Action Rang { add { RangCounter.N++; } remove { RangCounter.N--; } } }
            public sealed class Rung : IBell { }
            """,
        // And a method of the class on the event's name: the twin holds `rang()` beside `$add$rang`, no clash.
        ["Ringing.cs"] = """
            namespace App;
            public interface IChime { event System.Action Rang { add { RangCounter.N++; } remove { RangCounter.N--; } } }
            public sealed class Ringing : IChime { public string Rang() => "r"; }
            """,
        // Two default events on one name, which C# compiles: `addToEvent` would reach one of them for both.
        ["Both.cs"] = """
            namespace App;
            public interface IA { event System.Action E { add { RangCounter.N++; } remove { RangCounter.N--; } } }
            public interface IB { event System.Action E { add { RangCounter.N += 10; } remove { RangCounter.N -= 10; } } }
            public sealed class Both : IA, IB { }
            """,
        // A primary constructor's parameter on the name of a default: the twin holds it as a field.
        ["Captured.cs"] = """
            namespace App;
            public interface IMarkC { string Mark() => "m"; }
            public sealed class Captured(int mark) : IMarkC { public int Twice() => mark * 2; }
            """,
        // And a positional record's parameter, which is a property.
        ["Positional.cs"] = """
            namespace App;
            public interface IMarkP { string Mark() => "m"; }
            public sealed record Positional(int Mark) : IMarkP;
            """,
        // A default that names a helper and a static only in nameof, which runs neither. Properties,
        // since a method's name in nameof binds a method group and no one symbol.
        ["Named.cs"] = """
            namespace App;
            public interface INamed
            {
                string Show() => nameof(Hidden) + nameof(Stat);
                private string Hidden => "helper";
                private static string Stat => "static";
            }
            public sealed class Named : INamed { public int Hidden; }
            """,
        // A component's server-only method on a default's name: it never reaches the twin.
        ["Served.cs"] = """
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;
            namespace App;
            public interface IShown { string Show() => "default"; }
            public sealed class Served : StatelessComponent, IShown
            {
                [ServerOnly] public string Show(int id) => "server " + id;
                public override VisualNode Build(ComponentContext context) => new Text(((IShown)this).Show());
            }
            """,
        // A static of an interface compiled into a referenced assembly, reached from a default and from a class.
        ["Louder.cs"] = """
            namespace App;
            public interface ILouder { string Shout() => Lib.IVoice.Loud("a"); }
            public sealed class Louder : ILouder { public int N; }
            """,
        ["Caller.cs"] = """
            namespace App;
            public sealed class Caller { public string Call() => Lib.IVoice.Loud("a"); }
            """,
        // Compiled into a referenced assembly below, not into this compilation.
        ["Voiced.cs"] = """
            namespace App;
            public sealed class Voiced : Lib.IVoice
            {
                public string Word => "hello";
            }
            """,
    };

    private const string Library = """
        namespace Lib
        {
            public interface IVoice
            {
                string Word { get; }
                string Say() => Word + ".";
                static string Loud(string word) => word + "!";
            }
        }

        // Another assembly's interface in the code engine's namespace: the runtime carries none of
        // its defaults, whatever its namespace says.
        namespace eQuantic.UI.Code
        {
            public interface IForeignLanguage
            {
                string Greet() => "hi";
            }
        }
        """;

    /// <summary>Compiled the way eqc compiles an app, with <see cref="Library"/> as a referenced
    /// assembly: its interface has no syntax in the app's compilation, only metadata.</summary>
    private static CompilationResult Compile(string component, bool succeeds = true)
    {
        var dir = Path.Combine(Path.GetTempPath(), "eq-default-members-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(p => (MetadataReference)TestReferences.Of(p))
                .ToList();
            var library = CSharpCompilation.Create("Lib", [CSharpSyntaxTree.ParseText(Library)], platform,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using var image = new MemoryStream();
            library.Emit(image).Success.Should().BeTrue();

            var trees = Files.Select(file =>
            {
                var path = Path.Combine(dir, file.Key);
                File.WriteAllText(path, file.Value);
                return CSharpSyntaxTree.ParseText(file.Value, path: path);
            }).ToList();
            var references = platform
                .Append(MetadataReference.CreateFromImage(image.ToArray()))
                .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location))
                .Append(TestReferences.Of(typeof(eQuantic.UI.Components.CodeEditor).Assembly.Location))
                .Append(TestReferences.Of(typeof(eQuantic.UI.Code.ICodeLanguage).Assembly.Location));
            var compilation = CSharpCompilation.Create("App", trees, references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            var resolver = new ComponentDependencyResolver();
            resolver.ScanSourceDirectories([dir]);
            var compiler = new ComponentCompiler();
            compiler.SetProjectCompilation(compilation);
            compiler.SetDependencyResolver(resolver);
            var result = compiler.CompileFile(Path.Combine(dir, component + ".cs"))
                .Single(r => r.ComponentName == component);
            if (succeeds) result.Success.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.Message)));
            return result;
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void APlainClassTakesTheDefaultsItDoesNotDeclare()
    {
        var ts = Compile("Plain").TypeScript;

        ts.Should().MatchRegex(@"get gaps\(\)(: Spacing)? \{\s*return new Spacing\(4\);");
        // The default reads the class's own member through `this`, as the interface's `Name` does.
        ts.Should().MatchRegex(@"caption\(\)(: string)? \{\s*return \(this\.name \?\? ''\) \+ '!';");
        // Named only by the default: the scan that decides the imports has to read it too.
        ts.Should().Contain("import { Spacing } from \"./Spacing\"");
    }

    [Fact]
    public void AMemberTheClassDeclaresIsNotWrittenTwice()
    {
        var ts = Compile("Custom").TypeScript;

        ts.Should().Contain("new Spacing(8)");
        ts.Should().NotContain("new Spacing(4)");
        ts.Should().MatchRegex(@"caption\(\)");
    }

    [Fact]
    public void AComponentTakesTheDefaultsItDoesNotDeclare()
    {
        var ts = Compile("Badge").TypeScript;

        ts.Should().MatchRegex(@"caption\(\)(: string)? \{\s*return");
        ts.Should().MatchRegex(@"get gaps\(\)");
    }

    /// <summary>
    /// A vocabulary default reaches an APP's class as a delegation to the runtime's copy: the app
    /// compiles against the vocabulary's assembly, where the interface has no body to convert. An
    /// app's language without its own Rules is the #414 crash moved from the SDK's class to the
    /// app's, and a themed app took three warnings on every build (measured on the site).
    /// </summary>
    [Fact]
    public void AVocabularyDefaultIsDelegatedToTheRuntime()
    {
        var result = Compile("Words");

        result.TypeScript.Should().MatchRegex(@"get rules\(\)(: \w+)? \{\s*return ICodeLanguage\.rules\(this\);");
        result.TypeScript.Should().MatchRegex(@"import \{[^}]*\bICodeLanguage\b[^}]*\} from ""@equantic/runtime""");
        result.Errors.Should().NotContain(error => error.Code == "EQ1008");
    }

    /// <summary>Two defaults that lower to one name (found in review, #418): C# reaches each through
    /// its interface, and the twin would keep one of them.</summary>
    [Fact]
    public void TwoDefaultsOnOneNameAreRefused()
    {
        var result = Compile("Doubled", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'Doubled' takes the default 'IBeta.Mark'")
            .And.Contain("'IAlpha.Mark'");
    }

    /// <summary>A default that reaches a static member of its interface (found in review, #418) calls it on the
    /// interface's module, which holds its statics (#2655). It was refused while nothing held them.</summary>
    [Fact]
    public void ADefaultReachingAnInterfaceStaticCallsItOnTheInterfacesModule()
    {
        var result = Compile("Wrapped");

        result.TypeScript.Should().Contain("return IWrapping.wrap('x');")
            .And.Contain("import { IWrapping } from \"./IWrapping\";");
    }

    /// <summary>A generic interface's own static is its closed type's, and the copy of the default in a class has no
    /// closed type in hand, so the class is refused (#2655).</summary>
    [Fact]
    public void ADefaultReachingAGenericInterfacesOwnStaticIsRefused()
    {
        var result = Compile("Counted", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1008")
            .Which.Message.Should().Contain("ICounted.Count, a static member of a generic interface")
            .And.Contain("Declare Next in Counted");
    }

    /// <summary>An operator is a static no name in the default says, so a default that applies a generic interface's own
    /// is refused as one that names a static is, and one that applies a plain interface's calls it on the module.</summary>
    [Fact]
    public void ADefaultApplyingAnOperatorOfItsInterface_IsReadAsOneThatNamesAStatic()
    {
        Compile("Vector", succeeds: false).Errors.Should().ContainSingle(error => error.Code == "EQ1008")
            .Which.Message.Should().Contain("a static member of a generic interface").And.Contain("Declare Twice in Vector");
        Compile("Coin").TypeScript.Should().Contain("ICoin.opAdd(this, this)");
    }

    /// <summary>A condition asks <c>operator true</c> of a value and no syntax says so, the same static as any other operator:
    /// the copy of the default called it on the interface's module, which a generic interface does not have (#2898).</summary>
    [Fact]
    public void ADefaultWhoseConditionAsksItsInterfacesOperatorTrue_IsRefused() =>
        Compile("Verdict", succeeds: false).Errors.Should().ContainSingle(error => error.Code == "EQ1008")
            .Which.Message.Should().Contain("a static member of a generic interface").And.Contain("Declare Say in Verdict");

    /// <summary>A static each type has of its own is refused in a default, though its interface has a module for another
    /// static of it: the copy in the class wrote <c>T.zero</c>, a name nothing defines, and the build said nothing.</summary>
    [Theory]
    [InlineData("ReadsZero", "IZeroed.Zero")]
    [InlineData("ReadsOne", "IZeroed.One")]
    public void ADefaultReachingAStaticEachTypeHas_IsRefused(string name, string reached) =>
        Compile(name, succeeds: false).Errors.Should().ContainSingle()
            .Which.Should().Match<CompilationError>(error => error.Code == "EQ1008" && error.Message.Contains(reached)
                && error.Message.Contains("each type implements for itself") && error.Message.Contains($"Declare Get in {name}"));

    /// <summary>The build writes no module for an interface compiled into a referenced assembly, so its statics are
    /// refused where they are reached, in a default and in a class's own code (#2655).</summary>
    [Fact]
    public void AStaticOfACompiledInterfaceIsRefused()
    {
        Compile("Louder", succeeds: false).Errors.Should().ContainSingle(error => error.Code == "EQ1008")
            .Which.Message.Should().Contain("IVoice.Loud, a static member of an interface the build writes no module for");
        Compile("Caller", succeeds: false).Errors.Should().ContainSingle(error => error.Code == "EQ2004")
            .Which.Message.Should().Contain("Loud");
    }

    /// <summary>An event on the name of a default (found in review, #418): the event is an instance
    /// field, which shadows the default on the prototype for every call through the interface.</summary>
    [Fact]
    public void AnEventOnADefaultsNameIsRefused()
    {
        var result = Compile("Eventful", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'Eventful' takes the default 'INotify.Changed', which lowers to `changed`, "
                + "and so does 'Eventful.Changed'");
    }

    /// <summary>An interface's default event reaches the twin of a class that takes it (#1511): its add and
    /// remove, under the names a subscription through the interface calls. <c>DefaultInterfaceMembers</c>
    /// skipped events, so neither was written and nothing said so.</summary>
    [Fact]
    public void APlainClassTakesTheDefaultEventsAccessors()
    {
        var result = Compile("Rung");

        result.TypeScript.Should().MatchRegex(@"\$add\$rang\(value");
        result.TypeScript.Should().MatchRegex(@"\$remove\$rang\(value");
        result.Errors.Should().NotContain(error => error.Code == "EQ1008");
    }

    /// <summary>A class's method on a default event's name (#1511): the twin holds the method under
    /// <c>rang</c> and the event's accessors under <c>$add$rang</c> and <c>$remove$rang</c>, so nothing
    /// collides and the build refuses nothing (EQ1007).</summary>
    [Fact]
    public void AClassMethodOnADefaultEventsNameIsNoClash()
    {
        var result = Compile("Ringing");

        result.TypeScript.Should().MatchRegex(@"\$add\$rang\(value");
        result.TypeScript.Should().MatchRegex(@"\brang\(\)");
    }

    /// <summary>Two default events on one name (#1511): each takes `$add$e` and `$remove$e` on the twin, so
    /// one would answer the other's subscriptions.</summary>
    [Fact]
    public void TwoDefaultEventsOnOneNameAreRefused()
    {
        var result = Compile("Both", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'Both' takes the default 'IB.E'")
            .And.Contain("'IA.E'");
    }

    /// <summary>A primary constructor's parameter on the name of a default (found in review, #418): the
    /// twin assigns every such parameter to a field, which shadows the default on the prototype.</summary>
    [Fact]
    public void APrimaryConstructorParameterOnADefaultsNameIsRefused()
    {
        var result = Compile("Captured", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'Captured' takes the default 'IMarkC.Mark', which lowers to `mark`, and so does "
                + "'Captured(mark)', a primary constructor's parameter the twin holds as a field");
    }

    /// <summary>A positional record's parameter is a property, refused as one, and once.</summary>
    [Fact]
    public void APositionalParameterOnADefaultsNameIsRefusedOnce()
    {
        Compile("Positional", succeeds: false).Errors.Should().ContainSingle(error => error.Code == "EQ1007");
    }

    /// <summary>A name inside <c>nameof</c> is text, not a call (found in review, #418): the helper it
    /// names is not copied, a class field on its name is no clash, and a static named there is not
    /// one the default reaches.</summary>
    [Fact]
    public void ANameInsideNameofIsNotACall()
    {
        var result = Compile("Named");

        result.Errors.Should().NotContain(error => error.Code == "EQ1007" || error.Code == "EQ1008");
        result.TypeScript.Should().NotContain("'helper'").And.NotContain("'static'");
    }

    /// <summary>A component's server-only method takes no name in its twin, so a default on that name
    /// is no clash (asked in review, #418).</summary>
    [Fact]
    public void AComponentsServerOnlyMethodIsNoClash()
    {
        var result = Compile("Served");

        result.Errors.Should().NotContain(error => error.Code == "EQ1007");
        result.TypeScript.Should().Contain("'default'").And.NotContain("'server '");
    }

    /// <summary>A static of the interface reached through a private helper (asked in review, #418): the helper
    /// travels with the default that calls it, and calls the static on the interface's module (#2655).</summary>
    [Fact]
    public void AStaticReachedThroughAHelperIsCalledOnTheInterfacesModule()
    {
        var result = Compile("Deep");

        result.TypeScript.Should().Contain("return IDeep.bracket(text);").And.Contain("import { IDeep } from \"./IDeep\";");
    }

    /// <summary>A type named only in a default method's signature is imported, since the signature
    /// annotates it (found in review, #418).</summary>
    [Fact]
    public void ATypeInADefaultsSignatureIsImported()
    {
        var ts = Compile("Canvas").TypeScript;

        ts.Should().MatchRegex(@"draw\(_?gap(: Spacing)?\)");
        ts.Should().Contain("import { Spacing } from \"./Spacing\"");
    }

    /// <summary>A field on the name of a default (found in review, #418): the twin holds one member
    /// per name, fields included.</summary>
    [Fact]
    public void AFieldOnADefaultsNameIsRefused()
    {
        var result = Compile("FieldClash", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'FieldClash' takes the default 'IFielded.Mark'");
    }

    /// <summary>A private helper no default calls travels nowhere (found in review, #418): it is not
    /// written into the twin, and a class member on its name is no clash.</summary>
    [Fact]
    public void AnUncalledHelperIsNotCopied()
    {
        var result = Compile("Quiet");

        result.Errors.Should().NotContain(error => error.Code == "EQ1007");
        result.TypeScript.Should().Contain("'shown'");
        result.TypeScript.Should().NotContain("'helper'");
    }

    /// <summary>A type named only in a generic argument of a default's parameter is imported (found in
    /// review, #418): a scan that kept a generic's last argument read `int` from `Func&lt;Spacing, int&gt;`.</summary>
    [Fact]
    public void ATypeInsideAGenericArgumentIsImported()
    {
        var ts = Compile("Converter").TypeScript;

        ts.Should().Contain("import { Spacing } from \"./Spacing\"");
    }

    /// <summary>A derived member on the name of a default its base takes (found in review, #418): the
    /// base's twin holds the default, and the derived field shadowed it for every call through the
    /// interface.</summary>
    [Fact]
    public void ADerivedMemberOnABasesDefaultIsRefused()
    {
        var result = Compile("ChainDerived", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'ChainDerived.Mark' lowers to `mark`, and so does the default "
                + "'IChained.Mark', which it inherits from 'ChainBase'");
    }

    /// <summary>A derived member that implements the default's interface member, because the class lists
    /// the interface again, is what the interface reaches for it: over the base's default is right.</summary>
    [Fact]
    public void ADerivedMemberThatReimplementsTheInterfaceIsNoClash()
    {
        var result = Compile("Relisted");

        result.Errors.Should().NotContain(error => error.Code == "EQ1007");
        result.TypeScript.Should().MatchRegex(@"mark\(\)(: string)? \{\s*return 'r';");
    }

    /// <summary>A default on the name of a member a base declares (found in review, #418): the base's
    /// field is set on the instance, over the default the derived prototype holds.</summary>
    [Fact]
    public void ADefaultOnABasesMemberIsRefused()
    {
        var result = Compile("Labelled", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'Labelled' takes the default 'ILabel.Label', which lowers to `label`, "
                + "and so does 'Holder.Label', which it inherits");
    }

    /// <summary>Two defaults of different interface members along the chain (found in review, #418): the
    /// derived class's would answer the calls through its base's interface.</summary>
    [Fact]
    public void TwoDefaultsAlongTheChainAreRefused()
    {
        var result = Compile("SecondDerived", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'SecondDerived' takes the default 'ISecond.Tag', which lowers to `tag`, "
                + "and so does the default 'IFirst.Tag', which it inherits from 'FirstBase'");
    }

    /// <summary>A derived class that lists an interface overriding its base's default takes the more
    /// specific default (found in review, #418): skipping every interface the base implements left it
    /// out of the derived twin, which answered with the base's. Executed on both sides by
    /// <c>DefaultInterfaceMemberConformanceTests</c>.</summary>
    [Fact]
    public void AMoreSpecificDefaultReachesTheDerivedTwin()
    {
        var result = Compile("LoudSpeaker");

        result.Errors.Should().NotContain(error => error.Code == "EQ1007");
        result.TypeScript.Should().MatchRegex(@"speak\(\)(: string)? \{\s*return 'LOUD';");
    }

    /// <summary>A derived member on the name of a private helper its base takes with the default that
    /// calls it (found in review, #418): the default's call would reach the member.</summary>
    [Fact]
    public void ADerivedMemberOnABasesHelperIsRefused()
    {
        var result = Compile("HelpedDerived", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'HelpedDerived.Wrap' lowers to `wrap`, and so does 'IHelped.Wrap', "
                + "which it inherits from 'HelpedBase' with the defaults that call it");
    }

    /// <summary>An interface another assembly declares in the vocabulary's namespace is not one the
    /// runtime carries (found in review, #418): delegating to it named an export the runtime does not
    /// have, where the build had to refuse the class.</summary>
    [Fact]
    public void AForeignInterfaceInTheVocabularysNamespaceIsNotDelegated()
    {
        var result = Compile("Foreigner", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1008")
            .Which.Message.Should().Contain("Foreigner relies on the default IForeignLanguage.Greet");
        (result.TypeScript ?? "").Should().NotContain("IForeignLanguage.greet(this)");
    }

    /// <summary>A default indexer is written into the twin of the class that takes it, as the class's
    /// own indexer is (#427): its getter as `item`, which every access through the interface calls. It
    /// was refused while no twin had an indexer (found in review, #418).</summary>
    [Fact]
    public void ADefaultIndexerIsWrittenIntoTheTwin()
    {
        var result = Compile("Indexed");

        result.TypeScript.Should().MatchRegex(@"item\(i(: number)?\)(: number)? \{\s*return Math\.imul\(i, 2\);");
    }

    /// <summary>An explicit implementation lowers under its member's own name (found in review, #418):
    /// `IOne.M` and a default `ITwo.M` gave the twin two members named `m`.</summary>
    [Fact]
    public void AnExplicitImplementationOnADefaultsNameIsRefused()
    {
        var result = Compile("Twice", succeeds: false);

        result.Errors.Should().ContainSingle(error => error.Code == "EQ1007")
            .Which.Message.Should().Contain("'Twice' takes the default 'ITwo.M', which lowers to `m`, and so does 'Twice.IOne.M'");
    }

    /// <summary>A default whose body is compiled into a referenced assembly the runtime does not
    /// carry cannot be written, and the build refuses the class instead of emitting a twin that
    /// answers undefined, naming the two ways out.</summary>
    [Fact]
    public void ADefaultFromAReferencedAssemblyIsRefused()
    {
        var result = Compile("Voiced", succeeds: false);

        result.Success.Should().BeFalse();
        result.Errors.Should().ContainSingle(error => error.Code == "EQ1008")
            .Which.Message.Should().Contain("Voiced relies on the default IVoice.Say")
            .And.Contain("Declare Say in Voiced, or keep Voiced out of client code");
    }
}
