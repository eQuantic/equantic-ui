using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A static class of the SDK crosses as one shape in the runtime, and an app compiled against the SDK's assemblies
/// writes its calls for the shape it reads there (#2196). The runtime's modules are written from the SDK's source, where
/// every member of a class is in sight; an app reads the same class from its assembly, which shows only what is
/// public. A class that keeps a private static field is whole where it is written and would look stateless from the
/// assembly, and a call written as the function of a class the runtime exports whole names a function nothing defines.
/// </summary>
public class AStaticClassCrossesTheSameWhereItIsWrittenAndWhereAnAppReadsItTests
{
    [Fact]
    public void EveryPublicStaticClassOfTheSdk_IsTheShapeTheRuntimeHoldsIt()
    {
        var written = SharedComponentTranspilationTests.TranspiledSharedComponents().Select(each => each.Result).ToList();
        var assemblies = new[]
        {
            typeof(eQuantic.UI.Primitives.VisualNode).Assembly, typeof(eQuantic.UI.Components.UI).Assembly,
            typeof(eQuantic.UI.Charts.ChartsUI).Assembly, typeof(eQuantic.UI.Code.CodeEditorController).Assembly,
            typeof(eQuantic.UI.Sheet.SheetController).Assembly, typeof(eQuantic.UI.Masking.MaskFormatter).Assembly,
            typeof(eQuantic.UI.Spreadsheets.SpreadsheetsUI).Assembly,
        };
        var compilation = CSharpCompilation.Create("App", [],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(path => (MetadataReference)TestReferences.Of(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var disagreements = new List<string>();
        var checkedClasses = 0;
        foreach (var type in assemblies.SelectMany(assembly => assembly.GetExportedTypes())
                     .Where(type => type is { IsAbstract: true, IsSealed: true, IsNested: false }))
        {
            var asFunctions = written.Any(module => module.IsStaticFunction
                && module.ComponentName.StartsWith(type.Name + "$", StringComparison.Ordinal));
            var asClass = written.Any(module => module.ComponentName == type.Name);
            // A class the runtime holds by hand, or keeps on the server, is written as neither.
            if (!asFunctions && !asClass) continue;
            checkedClasses++;
            var read = compilation.GetTypeByMetadataName(type.FullName!).CrossesAsFunctions();
            if (read != asFunctions)
                disagreements.Add($"{type.FullName}: written {(asFunctions ? "as functions" : "whole")}, read from the assembly {(read ? "as functions" : "whole")}");
        }

        checkedClasses.Should().BeGreaterThan(10, "the SDK holds a good many static classes the runtime carries");
        disagreements.Should().BeEmpty("a class is one shape in the runtime and in every app that reads it");
    }
}
