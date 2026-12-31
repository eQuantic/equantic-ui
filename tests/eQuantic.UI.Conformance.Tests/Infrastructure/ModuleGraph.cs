using System.Text.Json;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Conformance.Tests.Infrastructure;

/// <summary>
/// A source run on both sides AS AN APP'S BUILD RUNS IT: eqc compiles the file with a real compilation
/// behind the model and the dependency resolver scanning its directory, one module per type, and each
/// module imports the others it names. The statement harness (<see cref="ConformanceRunner"/>) emits a
/// prelude's records into one program and never a class, so it cannot see a module that is missing, an
/// import that is, or a class's twin at all.
/// <para>
/// Every case is a block of statements returning a value. They become the static methods of one class,
/// <c>ConformanceCases</c>, compiled with the source, so the code that constructs and reads the types is
/// eqc's own translation, in a module that imports them. .NET compiles the same source into the library
/// an app's build compiles, with the references eqc's compilation has, and calls each method: a script
/// nested every type in its submission, where an extension method cannot be declared (CS1109), so a case
/// that adds or calls through one compared a compiler error with a value. A case that throws answers
/// <c>"threw"</c> on either side, so one failure names its case instead of ending the run.
/// </para>
/// </summary>
public static class ModuleGraph
{
    private const string Cases = "ConformanceCases";

    /// <summary>The framework, the vocabulary, the spreadsheet's engine and the mask's, whose types a case builds
    /// as an app does (TranspiledVocabularyConformanceTests), read once for every compilation (#481).</summary>
    private static readonly Lazy<MetadataReference[]> References = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(file => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(file => TestReferences.Of(file))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Sheet.SheetController).Assembly.Location))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Masking.MaskFormatter).Assembly.Location))
            .ToArray());

    /// <summary>
    /// Runs <paramref name="cases"/> over <paramref name="source"/> on both sides and asserts every one
    /// answers alike, in the SDK's TypeScript bundled as a build bundles it, or in plain JavaScript run as
    /// written (the playground's mode).
    /// </summary>
    public static void AssertSameAsDotNet(string source, bool typeAnnotations,
        params (string Name, string Statements)[] cases) => AssertSameAs(null, source, typeAnnotations, cases);

    /// <summary>As <see cref="AssertSameAsDotNet"/>, each answer compared as it crosses the wire: a value's JSON in
    /// the emitted JavaScript against what <c>EqJson.Options</c> writes for it in .NET.</summary>
    public static void AssertJsonSameAsDotNet(string source, bool typeAnnotations,
        params (string Name, string Statements)[] cases) =>
        AssertSameAs(eQuantic.UI.Server.Json.EqJson.Options, source, typeAnnotations, cases);

    private static void AssertSameAs(JsonSerializerOptions? wire, string source, bool typeAnnotations,
        (string Name, string Statements)[] cases)
    {
        var bun = JsExecutor.RequireBun();
        var withCases = source + "\n" + CasesClass(cases);

        var (expectedJson, awaited) = DotNetAnswers(withCases, cases.Length, wire);
        var expected = JsonSerializer.Deserialize<JsonElement[]>(expectedJson)!;

        var (actualJson, modules) = Run(bun, withCases, awaited, typeAnnotations);
        var actual = JsonSerializer.Deserialize<JsonElement[]>(actualJson)!;
        actual.Should().HaveCount(cases.Length);

        var diverging = cases.Select((c, i) => (c.Name, Expected: expected[i].GetRawText(), Actual: actual[i].GetRawText()))
            .Where(result => result.Expected != result.Actual)
            .Select(result => $"{result.Name}: .NET {result.Expected}, JavaScript {result.Actual}")
            .ToList();
        // One line for each case that diverges: a collection's BeEmpty names only the first item it finds,
        // and a fix is proved case by case against every case its old side failed.
        string.Join("\n", diverging).Should().BeEmpty(
            $"every case answers as .NET does in the emitted {(typeAnnotations ? "TypeScript" : "JavaScript")}. The modules:\n"
            + string.Join("\n", modules.Select(module => $"// {module.ComponentName}\n{module.TypeScript}")));
    }

    /// <summary>The cases as the static class both sides compile.</summary>
    private static string CasesClass(IReadOnlyList<(string Name, string Statements)> cases) =>
        $"public static class {Cases}\n{{\n"
        + string.Concat(cases.Select((c, i) => $"    public static object Case{i}()\n    {{\n        {c.Statements}\n    }}\n"))
        + "}\n";

    /// <summary>
    /// The .NET side: the source compiled as a library, with the references eqc's own compilation of it
    /// has, loaded in a context of its own, which is unloaded after, and each case called on it, in the
    /// invariant culture the JavaScript side formats in. With the answers, which of the cases handed back a task.
    /// </summary>
    private static (string Json, IReadOnlyList<bool> Awaited) DotNetAnswers(string source, int count, JsonSerializerOptions? wire)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options);
        var compilation = CSharpCompilation.Create("ModuleGraphDotNet", [tree], References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString())
            .Should().BeEmpty("the case is C# that compiles");
        image.Position = 0;
        var loaded = new System.Runtime.Loader.AssemblyLoadContext("ModuleGraph", isCollectible: true);
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var type = loaded.LoadFromStream(image).GetType(Cases)!;
            var answers = Enumerable.Range(0, count).Select(i =>
            {
                try { return Finished(type.GetMethod($"Case{i}")!.Invoke(null, null)); }
                catch (System.Reflection.TargetInvocationException) { return (Value: (object?)"threw", IsATask: false); }
            }).ToArray();
            var values = answers.Select(answer => answer.Value).ToArray();
            return (wire is null ? DotNetEvaluator.ToJson(values) : JsonSerializer.Serialize(values, wire), [.. answers.Select(answer => answer.IsATask)]);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
            loaded.Unload();
        }
    }

    /// <summary>What a case answers: what its task answers where it hands one back, as the driver awaits it on the
    /// other side, so a case can await what it asks (#3294).</summary>
    private static (object? Value, bool IsATask) Finished(object? answer)
    {
        if (answer is not System.Threading.Tasks.Task task) return (answer, false);
        try { task.GetAwaiter().GetResult(); }
        catch (Exception) { return ("threw", true); }
        // A task of nothing is .NET's `Task<VoidTaskResult>`, whose result is a value nobody asks for.
        return (answer.GetType().GetProperty("Result") is { PropertyType.Name: not "VoidTaskResult" } result ? result.GetValue(answer) : null, true);
    }

    /// <summary>
    /// The JavaScript that asks each case and prints what they answer. Only one whose C# hands back a task is awaited: a promise
    /// where C# answers a value is the translation's mistake, which a page shows as <c>[object Promise]</c>, and awaited here it
    /// would compare as the value inside it.
    /// </summary>
    internal static string Driver(IReadOnlyList<(string Read, bool Awaited)> cases) =>
        "const held = (value) => value === undefined ? null : typeof value?.then !== 'function' ? value : (value.then(() => {}, () => {}), 'a promise');\n"
        + "const answer = async (read, awaited) => { try { return held(awaited ? await read() : read()); } catch (e) { return 'threw'; } };\n"
        + "const answers = [];\n"
        + string.Concat(cases.Select(asked => $"answers.push(await answer(() => {asked.Read}, {(asked.Awaited ? "true" : "false")}));\n"))
        + "console.log(JSON.stringify(answers));\n";

    private static (string Json, List<CompilationResult> Modules) Run(string bun, string source, IReadOnlyList<bool> awaited, bool typeAnnotations)
    {
        var dir = Directory.CreateTempSubdirectory("eq-module-graph-").FullName;
        try
        {
            var modules = Compile(source, Path.Combine(dir, "src"), typeAnnotations);
            var written = Path.Combine(dir, "emitted");
            Directory.CreateDirectory(written);
            string importDir;
            if (typeAnnotations)
            {
                // TypeScript goes through the build's own files and bundling, flags included.
                string? bundled;
                using (var bundler = new ModuleBundler(bun, dir))
                {
                    foreach (var file in ModuleFiles.Of(modules, bundler)) File.WriteAllText(Path.Combine(written, $"{file.Name}.ts"), file.Text);
                    // The cases are the entry points, as an app's pages are, and a class stands in the chunk they share. One that is an
                    // entry point too is renamed there (`Cat2`), and the words of a refused cast name it.
                    var entries = modules.Where(module => module.ComponentName.StartsWith($"{Cases}$", StringComparison.Ordinal))
                        .Select(module => Path.Combine(written, $"{module.ComponentName}.ts")).ToList();
                    bundled = bundler.Bundle(entries, Path.Combine(dir, "out"), written, SourceMapMode.None);
                }
                bundled.Should().BeNull($"the emitted modules bundle:\n{bundled}");
                importDir = "./out";
            }
            else
            {
                // Plain JavaScript runs as written: nothing strips a type annotation on the way.
                foreach (var file in ModuleFiles.Of(modules)) File.WriteAllText(Path.Combine(written, $"{file.Name}.js"), file.Text);
                importDir = "./emitted";
            }

            // The runtime a module imports by its bare name, resolved the way a page's import map does.
            var shim = Path.Combine(dir, "node_modules", "@equantic", "runtime");
            Directory.CreateDirectory(shim);
            File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
            File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

            var driver = Path.Combine(dir, "run.mjs");
            // Each case is a function of its own module, as every method of a static class that holds no state is (#2196).
            var imports = string.Concat(awaited.Select((_, i) =>
                $"import {{ {Cases}$case{i} }} from '{importDir}/{Cases}$case{i}.js';\n"));
            File.WriteAllText(driver, imports + Driver([.. awaited.Select((isATask, i) => ($"{Cases}$case{i}()", isATask))]));
            var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
            code.Should().Be(0, $"the emitted modules load and run:\n{stderr}\n{stdout}\n"
                + string.Join("\n", modules.Select(module => $"// {module.ComponentName}\n{module.TypeScript}")));
            return (stdout.Trim(), modules);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { /* best effort */ }
        }
    }

    /// <summary>The source compiled as eqc compiles an app's file: from disk, with a real compilation
    /// behind the model and the resolver scanning the directory, so a module imports what it names.</summary>
    private static List<CompilationResult> Compile(string source, string dir, bool typeAnnotations)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "Probe.cs");
        File.WriteAllText(path, source);
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options, path: path);
        var compilation = CSharpCompilation.Create("ModuleGraph", [tree], References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString())
            .Should().BeEmpty("the case is C# that compiles");

        // The compilation reaches the resolver as eqc hands it over, so the suite runs eqc's own path.
        var resolver = new ComponentDependencyResolver(compilation);
        resolver.ScanSourceDirectories([dir]);
        var compiler = new ComponentCompiler { TypeAnnotations = typeAnnotations };
        compiler.SetProjectCompilation(compilation);
        compiler.SetDependencyResolver(resolver);
        // Every module is asked before any is dropped for having no text: a module the build stops at
        // before its emitter runs writes none, and its refusal went with it.
        var results = compiler.CompileFile(path).ToList();
        Refusal.Of(results).Select(refusal => refusal.ToString())
            .Should().BeEmpty("the build accepts every module of the source");
        return results.Where(result => result.TypeScript.Length > 0).ToList();
    }
}
