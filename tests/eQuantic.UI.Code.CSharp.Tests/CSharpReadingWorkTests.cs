using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What reading code costs, counted in work and never in time: what a file declares and folds is asked of its text.</summary>
public class CSharpReadingWorkTests
{
    /// <summary>The symbols and the folds come from the syntax: neither asks what a name is.</summary>
    [Fact]
    public async Task WhatAFileDeclaresAndFolds_IsItsSyntaxAlone()
    {
        var project = new CSharpProject();
        project.Add("Circle.cs", "public class Circle { }");
        var file = project.File("Program.cs");
        var document = CodeDocument.FromText("class P\n{\n    void M()\n    {\n    }\n}");
        var read = await file.ReadAsync(document, default);

        (await file.SymbolsAsync(document, default)).Should().ContainSingle();
        (await file.FoldsAsync(document, default)).Should().HaveCount(2);

        read.TryGetSemanticModel(out _).Should().BeFalse();
    }
}
