using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.Services;
using System.Reflection;

namespace eQuantic.UI.Compiler.Tests;

public static class TestHelper
{
    /// <summary>A project as the templates write one, with nullable annotations on. What one that leaves them off writes is
    /// <c>WhatCSharpCompiledTests</c>' to say (#3321).</summary>
    private static readonly CSharpCompilationOptions AnAppsOptions =
        new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);

    public static string ConvertExpression(string code, string? expectedType = null)
        => ConvertExpressionCore(code, expectedType).Js;

    /// <summary>
    /// Transpiles a plain (non-component) CLASS built from the given members, through the same
    /// emitter an app build uses. What a method's signature and body become — as opposed to one
    /// expression in isolation — is only visible here.
    /// </summary>
    public static string ConvertClass(string members, string className = "Sample", string? baseList = null,
        IEnumerable<MetadataReference>? references = null)
    {
        var source = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + "public class " + className + (baseList is null ? "" : " : " + baseList) + "\n{\n" + members + "\n}\n";
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create("ClassUnderTest", [tree],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(path => (MetadataReference)TestReferences.Of(path))
                .Concat(references ?? []),
            AnAppsOptions);

        var declaration = tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().First();
        return new TypeScriptEmitter { SymbolsAreAuthoritative = true }
            .EmitPlainClassModule(declaration, compilation.GetSemanticModel(tree));
    }

    /// <summary>Convert and return the transpilation diagnostics raised (for fail-on-unsupported tests).</summary>
    public static IReadOnlyList<ConversionDiagnostic> DiagnosticsFor(string code)
        => ConvertExpressionCore(code, null).Diagnostics;

    private static (string Js, IReadOnlyList<ConversionDiagnostic> Diagnostics) ConvertExpressionCore(string code, string? expectedType)
    {
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };

        // Setup minimal semantic model environment
        var tree = CSharpSyntaxTree.ParseText($@"
            using System;
            using System.Linq;
            using System.Collections.Generic;
            
            public class Order {{
                public int Id {{ get; set; }}
                public decimal Total {{ get; set; }}
            }}

            public record DistinctPoint(int X);

            public enum Size {{ Small, Medium, Large }}

            // Optional parameters a caller SKIPS by naming a later one — the shape every component
            // constructor has.
            public record Col(string Header, int Track, string Align = ""start"", bool Sortable = false);

            // The CLASS twin of that shape, with an initializer-set property: its named arguments land
            // in their parameters, and its initializer is applied once the constructor returns (#582).
            public class Anchor {{
                public Anchor(string child, int? top = null, int? end = null, int? bottom = null, int? start = null) {{ }}
                public int Layer {{ get; set; }}
            }}

            public class TestClass {{
                public double Amount {{ get; set; }}
                public int Value {{ get; set; }}
                public List<TestClass> Items {{ get; set; }}
                public List<TestClass> list {{ get; set; }}
                public List<TestClass> otherList {{ get; set; }}
                public List<Order> Orders {{ get; set; }}
                public List<DistinctPoint> points {{ get; set; }}
                public List<string> items {{ get; set; }}
                public Dictionary<string, string> dict {{ get; set; }}
                public int Id {{ get; set; }}
                public string Name {{ get; set; }}
                public string str {{ get; set; }}
                public bool Active {{ get; set; }}
                public string a {{ get; set; }}
                public string b {{ get; set; }}
                public string c {{ get; set; }}
                public TestClass item {{ get; set; }}
                public string input {{ get; set; }}
                public TestClass user {{ get; set; }}
                public TestClass theme {{ get; set; }}
                public string GetSize(Size size) => """";
                public List<int> numbers {{ get; set; }}
                public List<string> list1 {{ get; set; }}
                public List<string> list2 {{ get; set; }}
                public List<string> excludeList {{ get; set; }}

                // Receivers whose SHAPE the static type leaves open: each of these is satisfied by a
                // HashSet, which lowers to a JS Set — no `includes`, no `length`.
                public IReadOnlyCollection<string> selection {{ get; set; }}
                public HashSet<string> tags {{ get; set; }}
                public IEnumerable<string> sequence {{ get; set; }}
                public IReadOnlyCollection<string> Tags {{ get; set; }}

                public void Method() {{
                    {code};
                }}
            }}

            // Comparable types of the app's own: by a CompareTo it wrote, and by one written as an explicit
            // member of the interface. The twin carries either under that name.
            public record Grade(int Value) : IComparable<Grade> {{
                public int CompareTo(Grade other) => Value - other.Value;
            }}

            public class Rank : IComparable<Rank> {{
                int IComparable<Rank>.CompareTo(Rank other) => 0;
            }}

            // One whose CompareTo stays on the server, which its twin has not.
            public class Vaulted : IComparable<Vaulted> {{
                [eQuantic.UI.Primitives.ServerOnly] int IComparable<Vaulted>.CompareTo(Vaulted other) => 0;
            }}");
            
        var compilation = CSharpCompilation.Create("TestAssembly", new[] { tree }, 
            new[] { 
                TestReferences.Of(typeof(object).Assembly.Location),
                TestReferences.Of(typeof(Enumerable).Assembly.Location),
                TestReferences.Of(typeof(Console).Assembly.Location),
                TestReferences.Of(typeof(eQuantic.UI.Primitives.ServerOnlyAttribute).Assembly.Location),
                TestReferences.Of(typeof(List<>).Assembly.Location), // Collections
                TestReferences.Of(Assembly.Load("System.Runtime").Location), // Core Runtime
                // Where System.Linq's metadata says Dictionary<,> lives: without it, no ToDictionary
                // binds here, and a test of one met EQ2006 before any strategy saw the call.
                TestReferences.Of(Assembly.Load("System.Collections").Location),
                // The same for a regular expression, whose refusals are asked of the strategy (#1131).
                TestReferences.Of(typeof(System.Text.RegularExpressions.Regex).Assembly.Location)
            },
            AnAppsOptions);
            
        var semanticModel = compilation.GetSemanticModel(tree);
        converter.SetSemanticModel(semanticModel);

        var methodBody = tree.GetRoot()
            .DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .First(m => m.Identifier.Text == "Method")
            .Body;

        var stmt = methodBody!.Statements.First();

        var js = stmt is ExpressionStatementSyntax exprStmt
            ? converter.ConvertExpression(exprStmt.Expression, expectedType)
            : converter.Convert(stmt);

        return (js, converter.Diagnostics.ToList());
    }
    
    public static string ConvertStatement(string code, string? expectedType = null)
    {
        return ConvertExpression(code, expectedType);
    }

    /// <summary>
    /// Converts a multi-line code block with proper context
    /// SIMPLIFIED VERSION - for basic testing
    /// <para>
    /// <paramref name="typeAnnotations"/> asks for the SDK's TypeScript rather than plain JavaScript,
    /// for a test about an annotation: plain JavaScript carries none (PlainJavaScriptSyntaxTests).
    /// </para>
    /// </summary>
    public static string ConvertCodeBlock(string code, bool typeAnnotations = false)
        => ConvertCodeBlockCore(code, typeAnnotations).Js;

    /// <summary>What the build reports for a code block, the statements <see cref="ConvertCodeBlock"/> converts.</summary>
    public static IReadOnlyList<ConversionDiagnostic> DiagnosticsForBlock(string code)
        => ConvertCodeBlockCore(code, false).Diagnostics;

    private static (string Js, IReadOnlyList<ConversionDiagnostic> Diagnostics) ConvertCodeBlockCore(string code, bool typeAnnotations)
    {
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.EmitTypeAnnotations(typeAnnotations);

        // Minimal working code with just what's needed
        var fullCode = $@"
            using System;
            using System.Linq;
            using System.Collections.Generic;

            public enum Status {{ Active, Pending, Inactive }}
            public enum OrderStatus {{ New, Processing, Shipped, Delivered }}

            public class Address {{
                public string City {{ get; set; }}
            }}

            public class User {{
                public string Name {{ get; set; }}
                public string FirstName {{ get; set; }}
                public string FullName {{ get; set; }}
                public string Email {{ get; set; }}
                public bool IsActive {{ get; set; }}
                public Address Address {{ get; set; }}
            }}

            public class Item {{
                public int Id {{ get; set; }}
                public string Name {{ get; set; }}
                public decimal Price {{ get; set; }}
                public bool IsActive {{ get; set; }}
                public int Priority {{ get; set; }}
            }}

            public class Order {{
                public int Id {{ get; set; }}
                public DateTime Date {{ get; set; }}
                public OrderStatus Status {{ get; set; }}
            }}

            public class Loose : IEqualityComparer<string>, IComparer<string> {{
                public bool Equals(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
                public int GetHashCode(string text) => 1;
                public int Compare(string a, string b) => string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            }}

            public class TestClass {{
                public int x {{ get; set; }}
                public int y {{ get; set; }}
                public string name {{ get; set; }}
                public string input {{ get; set; }}
                public string filterText {{ get; set; }}
                public string key {{ get; set; }}
                public int? cachedCount {{ get; set; }}
                public User user {{ get; set; }}
                public Item newItem {{ get; set; }}
                public Item selectedItem {{ get; set; }}
                public List<Item> items {{ get; set; }}
                public List<Order> orders {{ get; set; }}
                public List<string> list1 {{ get; set; }}
                public List<string> list2 {{ get; set; }}
                public List<string> excludeList {{ get; set; }}
                public List<string> errors {{ get; set; }}
                public Dictionary<string, string> cache {{ get; set; }}
                public Status status {{ get; set; }}

                public string FetchData() {{ return """"; }}
                public string FetchValue(string k) {{ return """"; }}

                public void Method() {{
                    {code}
                }}
            }}";

        var tree = CSharpSyntaxTree.ParseText(fullCode);

        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            new[] { tree },
            new[] {
                TestReferences.Of(typeof(object).Assembly.Location),
                TestReferences.Of(typeof(Enumerable).Assembly.Location),
                TestReferences.Of(typeof(Console).Assembly.Location),
                TestReferences.Of(typeof(List<>).Assembly.Location),
                TestReferences.Of(Assembly.Load("System.Runtime").Location),
                TestReferences.Of(Assembly.Load("System.Collections").Location)
            },
            AnAppsOptions);

        var semanticModel = compilation.GetSemanticModel(tree);

        // Check for compilation errors
        var diagnostics = compilation.GetDiagnostics();
        var errors = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        if (errors.Any())
        {
            throw new InvalidOperationException(
                "Code compilation failed:\n" +
                string.Join("\n", errors.Select(e => e.GetMessage())));
        }

        converter.SetSemanticModel(semanticModel);

        // Find the Method() in TestClass (should be the last method in the tree)
        var method = tree.GetRoot()
            .DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .LastOrDefault(m => m.Identifier.Text == "Method");

        if (method == null)
            throw new InvalidOperationException("No method found in code");

        var methodBody = method.Body;
        if (methodBody == null || methodBody.Statements.Count == 0)
            return (string.Empty, converter.Diagnostics);

        // Convert all statements in the block
        var results = new List<string>();
        foreach (var stmt in methodBody.Statements)
        {
            try
            {
                var converted = converter.Convert(stmt);
                if (!string.IsNullOrWhiteSpace(converted))
                {
                    results.Add(converted);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to convert statement: {stmt}\nError: {ex.Message}", ex);
            }
        }

        return (string.Join("\n", results), converter.Diagnostics);
    }
}
