using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A static member reached through a generic type's name imports the type (#2650). <c>Cache&lt;string&gt;.Hold(5)</c>
/// was written <c>Cache.hold(5)</c> in a module that imported no <c>Cache</c>, so the page threw when the call ran and
/// the build said nothing: the import was read from the shape of the receiver, a plain name. Each spelling is alone in
/// a class of its own, which the module graph writes as a module of its own, since a module that names the type any
/// other way imports it and hides the defect.
/// </summary>
public class GenericTypeStaticImportConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using Kept = Shelf.Store.Cache<string>;
        using KeptEntry = Shelf.Store.Cache<string>.Entry;
        using KeptTable = Shelf.Store.Table<string>;

        namespace Shelf.Store
        {
            public class Cache<T>
            {
                public const int Max = 7;
                public static int Hits = 3;
                public static string Name { get; set; } = "cache";
                public static readonly List<string> All = new() { "first" };
                public static int Hold(int n) => n + 1;
                public static T Same(T value) => value;
                public static Cache<T>? Last;
                public int Size = 2;

                public class Entry
                {
                    public const int Width = 4;
                    public static int Seen = 5;
                    public static string Tag(int n) => "e" + n;
                }

                public class Pair<U> { public static string Of(int n) => "p" + n; }
            }

            public static class Table<T>
            {
                public const int Wide = 9;
                public static int Rows = 1;
                public static int Add(int n) { Rows += n; return Rows; }
                public static class Row { public static string Tag(int n) => "r" + n; }
            }

            public record Pack<T>(T Value) { public static string Kind => "pack"; public static int Open(int n) => n * 2; }
            public struct Cell<T> { public static string Kind => "cell"; public T Value; }
            public class Plain { public class Held<T> { public static string Tag(int n) => "h" + n; } }
            public class Item { public string Name = "item"; }
            public class Math<T> { public static int Twice(int n) => n * 2; public static int Base = 6; }
            public class Owner
            {
                public class Kept<T> { public static string Tag(int n) => "k" + n; public static int Count = 8; }
                public string Read(int n) => Kept<int>.Tag(n) + Kept<int>.Count;
            }
        }

        namespace Shelf.Web
        {
            using Shelf.Store;

            public static class ByMethod { public static int Go() => Cache<string>.Hold(5); }
            public static class ByField { public static int Go() => Cache<string>.Hits; }
            public static class ByProperty { public static string Go() => Cache<string>.Name; }
            public static class ByConstant { public static int Go() => Cache<string>.Max; }
            public static class ByWrite { public static string Go() { Cache<int>.Name = "set"; return "done"; } }
            public static class ByIncrement { public static int Go() { Cache<string>.Hits++; Cache<string>.Hits += 2; return 1; } }
            public static class ByElement { public static string Go() => Cache<string>.All[0]; }
            public static class ByConditional { public static bool Go() => Cache<string>.Last?.Size == null; }
            public static class ByMethodGroup { public static int Go() { Func<int, int> hold = Cache<string>.Hold; return hold(1); } }
            public static class ByLambda { public static int Go() { Func<int> late = () => Cache<string>.Hold(2); return late(); } }
            public static class ByInterpolation { public static string Go() => $"<{Cache<string>.Hold(3)}>"; }
            public static class ByArgument { public static string Go() => Cache<Item>.Same(new Item()).Name; }
            public static class InGenericCode { public static T Go<T>(T value) => Cache<T>.Same(value); }

            public static class ByNamespace { public static int Go() => Shelf.Store.Cache<string>.Hold(6); }
            public static class ByPartOfTheNamespace { public static int Go() => Store.Cache<string>.Hold(7); }
            public static class ByGlobal { public static int Go() => global::Shelf.Store.Cache<string>.Hold(8); }
            public static class ByAlias { public static int Go() => Kept.Hold(9); }

            public static class ByNested { public static string Go() => Cache<string>.Entry.Tag(1); }
            public static class ByNestedField { public static int Go() => Cache<string>.Entry.Seen; }
            public static class ByNestedConstant { public static int Go() => Cache<string>.Entry.Width; }
            public static class ByNestedAlias { public static string Go() => KeptEntry.Tag(2); }
            public static class ByNestedNamespace { public static string Go() => Shelf.Store.Cache<string>.Entry.Tag(3); }
            public static class ByNestedGeneric { public static string Go() => Cache<string>.Pair<int>.Of(4); }
            public static class ByGenericInAClass { public static string Go() => Plain.Held<int>.Tag(5); }

            public static class ByStaticMethod { public static int Go() => Table<int>.Add(2); }
            public static class ByStaticField { public static int Go() => Table<long>.Rows; }
            public static class ByStaticConstant { public static int Go() => Table<int>.Wide; }
            public static class ByStaticNamespace { public static int Go() => Shelf.Store.Table<bool>.Add(3); }
            public static class ByStaticAlias { public static int Go() => KeptTable.Add(4); }
            public static class ByStaticNested { public static string Go() => Table<int>.Row.Tag(6); }

            public static class ByRecord { public static string Go() => Pack<int>.Kind; }
            public static class ByRecordMethod { public static int Go() => Pack<int>.Open(4); }
            public static class ByStruct { public static string Go() => Cell<int>.Kind; }
            public static class ByAGlobalsName { public static int Go() => Math<int>.Twice(4) + Math<int>.Base; }
            public static class ByItsOwner { public static string Go() => new Owner().Read(3); }
        }

        namespace Shelf.Bare
        {
            using static Shelf.Store.Cache<string>;
            public static class ByUsingStatic { public static int Go() => Hold(10); }
        }
        namespace Shelf.SameName
        {
            using Cache = Shelf.Store.Cache<int>;
            public static class ByAliasOfItsName { public static int Go() => Cache.Hold(11); }
        }
        namespace Shelf.BareOwner
        {
            using static Shelf.Store.Owner;
            public static class ByUsingStaticOfTheOwner { public static string Go() => Kept<int>.Tag(6) + Kept<string>.Count; }
        }
        """;

    private static (string Name, string Statements) Case(string name, string of) => (name, $"return Shelf.Web.{of}.Go();");

    private static readonly (string Name, string Statements)[] Cases =
    [
        Case("a method", "ByMethod"),
        Case("a field", "ByField"),
        Case("a property", "ByProperty"),
        Case("a constant", "ByConstant"),
        Case("a property written", "ByWrite"),
        Case("a field incremented", "ByIncrement"),
        Case("an element of a field", "ByElement"),
        Case("a member under ?.", "ByConditional"),
        Case("a method group", "ByMethodGroup"),
        Case("a call in a lambda", "ByLambda"),
        Case("a call in an interpolation", "ByInterpolation"),
        Case("a closed type over a type of the app's", "ByArgument"),
        ("a type parameter's closed type, in generic code", "return Shelf.Web.InGenericCode.Go(4);"),
        Case("named through its namespace", "ByNamespace"),
        Case("named through part of its namespace", "ByPartOfTheNamespace"),
        Case("named through global::", "ByGlobal"),
        Case("named through an alias", "ByAlias"),
        ("named through an alias of its own name", "return Shelf.SameName.ByAliasOfItsName.Go();"),
        Case("a type nested in a generic one", "ByNested"),
        Case("a field of a type nested in a generic one", "ByNestedField"),
        Case("a constant of a type nested in a generic one", "ByNestedConstant"),
        Case("a nested type named through an alias", "ByNestedAlias"),
        Case("a nested type named through its namespace", "ByNestedNamespace"),
        Case("a generic type nested in a generic one", "ByNestedGeneric"),
        Case("a generic type nested in a plain one", "ByGenericInAClass"),
        Case("a static generic class's method", "ByStaticMethod"),
        Case("a static generic class's field", "ByStaticField"),
        Case("a static generic class's constant", "ByStaticConstant"),
        Case("a static generic class named through its namespace", "ByStaticNamespace"),
        Case("a static generic class named through an alias", "ByStaticAlias"),
        Case("a static class nested in a static generic one", "ByStaticNested"),
        Case("a generic record's property", "ByRecord"),
        Case("a generic record's method", "ByRecordMethod"),
        Case("a generic struct's property", "ByStruct"),
        Case("a generic type named as a global of JavaScript's", "ByAGlobalsName"),
        Case("a nested generic type named by its owner's own code", "ByItsOwner"),
        ("a nested generic type named under using static of its owner", "return Shelf.BareOwner.ByUsingStaticOfTheOwner.Go();"),
        ("a member reached bare, by using static", "return Shelf.Bare.ByUsingStatic.Go();"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATypeNamedWithItsTypeArguments_IsImported(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
