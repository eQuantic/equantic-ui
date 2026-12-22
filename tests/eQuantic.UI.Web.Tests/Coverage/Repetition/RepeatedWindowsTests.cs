namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// The measure holds to what it says. The guard (<see cref="NoRepeatedCodeTests"/>) reads the tree;
/// these cases plant what it must catch, and what it must not, in sources written here, so that a
/// detector that found nothing, or everything, would fail somewhere.
/// </summary>
public class RepeatedWindowsTests
{
    private const string SixLines = """
        const total = items.length;
        let seen = 0;
        for (const item of items) {
          if (item.hidden) continue;
          seen += item.weight;
        }
        """;

    private const string AnotherSix = """
        paint(canvas);
        canvas.save();
        canvas.translate(offset.x, offset.y);
        draw(canvas, scale);
        canvas.restore();
        flush(canvas);
        """;

    private static IReadOnlyList<RepeatedPair> Measure(params (string Path, string Source)[] files) =>
        new RepeatedWindows().Find(files.ToDictionary(
            file => file.Path,
            file => file.Path.EndsWith(".cs", StringComparison.Ordinal)
                ? new CSharpCodeLines().Read(file.Source)
                : new TypeScriptCodeLines(file.Path).Read(file.Source),
            StringComparer.Ordinal));

    [Fact]
    public void ASixLineBlockCopiedIntoAnotherFile_IsFound_NamingBothPlaces()
    {
        var pairs = Measure(
            ("a.ts", $"export function first() {{\n{SixLines}\n}}\n"),
            ("b.ts", $"// somewhere else\n\nimport {{ x }} from './x';\n\nexport function second() {{\n  run();\n{SixLines}\n  stop();\n}}\n"));

        var pair = Assert.Single(pairs);
        Assert.Equal(("a.ts", "b.ts", 1), (pair.FileA, pair.FileB, pair.Windows));
        Assert.Equal("a.ts:2-7 is b.ts:7-12", Assert.Single(pair.Blocks).ToString());
    }

    [Fact]
    public void FiveLines_AreNotAWindow()
    {
        var five = string.Join("\n", SixLines.Split('\n').Take(5));
        Assert.Empty(Measure(("a.ts", five), ("b.ts", five)));
    }

    [Fact]
    public void BlankLinesCommentsAndImports_ArePartOfNoWindow()
    {
        var spaced = string.Join("\n\n  // a comment between every pair of lines\n", SixLines.Split('\n'));
        var pair = Assert.Single(Measure(("a.ts", SixLines), ("b.ts", $"import {{ y }} from './y';\n{spaced}\n/* trailing */")));
        Assert.Equal(1, pair.Windows);
    }

    [Fact]
    public void RenamingTheLocals_DoesNotHideACopy()
    {
        const string renamed = """
            const count = items.length;
            let sum = 0;
            for (const entry of items) {
              if (entry.hidden) continue;
              sum += entry.weight;
            }
            """;
        Assert.Single(Measure(("a.ts", SixLines), ("b.ts", renamed)));
    }

    [Fact]
    public void ANameThatIsALocalInOneFileOnly_DoesNotHideACopy()
    {
        const string members = """
            interface Node {
              value: string;
              label?: string | null;
              hint?: string;
              disabled?: boolean;
              onPressed?: (() => void) | null;
              lines?: number;
            }
            """;
        // `label` is a parameter in the second file, so that file reads it as a local and the first does not.
        var other = "function show(label) {\n  return label;\n}\n" + members;
        Assert.Single(Measure(("a.ts", members), ("b.ts", other)));
    }

    [Fact]
    public void RenamingAProperty_DoesHideIt_BecauseItIsNotALocal()
    {
        var renamed = SixLines.Replace("item.hidden", "item.visible");
        Assert.Empty(Measure(("a.ts", SixLines), ("b.ts", renamed)));
    }

    [Fact]
    public void AParameterAndAnArrowFunctionsParameter_AreLocalsToo()
    {
        var one = "function f(a, b) {\n  a.x = b.y;\n  a.z = b.w;\n  a.u = b.v;\n  a.p = b.q;\n  a.r = b.s;\n}\n";
        var two = "const g = (left, right) => {\n  left.x = right.y;\n  left.z = right.w;\n  left.u = right.v;\n  left.p = right.q;\n  left.r = right.s;\n};\n";
        // the first line differs (a function against an arrow), the five after it are one window with the signature left out
        Assert.Empty(Measure(("a.ts", one), ("b.ts", two)));
        var same = one.Replace("function f(a, b)", "function g(left, right)").Replace("a.", "left.").Replace("b.", "right.");
        Assert.Single(Measure(("a.ts", one), ("b.ts", same)));
    }

    [Fact]
    public void AFileThatRepeatsItself_IsAPairWithItself_ButAWindowDoesNotOverlapItself()
    {
        var twice = $"{SixLines}\nsplit();\n{SixLines}\n";
        var pair = Assert.Single(Measure(("a.ts", twice)));
        Assert.Equal(("a.ts", "a.ts"), (pair.FileA, pair.FileB));

        var eight = string.Join("\n", Enumerable.Repeat("tick();", 8));
        Assert.Empty(Measure(("a.ts", eight)));
        var twelve = string.Join("\n", Enumerable.Repeat("tick();", 12));
        var repeating = Assert.Single(Measure(("a.ts", twelve)));
        Assert.Equal(("a.ts", "a.ts"), (repeating.FileA, repeating.FileB));
    }

    [Fact]
    public void AStringARegexAndATemplate_ReadAsOneTokenEach()
    {
        const string tricky = "const a = '// not a comment';\nconst b = /['\"]\\//g;\nconst c = `x ${a + `${b}`} /* not a comment */`;\nrun(a, b, c);\nlet d = 1 / 2 / 3;\nexport { a };\n";
        var lines = new TypeScriptCodeLines("tricky.ts").Read(tricky);
        Assert.Equal(6, lines.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, lines.Select(line => line.Number));
    }

    [Fact]
    public void AnUnterminatedString_StopsTheLexer_InsteadOfReadingOn()
    {
        var failure = Assert.Throws<InvalidOperationException>(() => new TypeScriptCodeLines("bad.ts").Read("const a = 'oops;\nconst b = 1;\n"));
        Assert.Contains("bad.ts:1", failure.Message);
    }

    [Fact]
    public void CSharp_UsingsNamespaceAndCommentsAreNotCode_AndLocalsAreRenamed()
    {
        const string one = """
            using System;
            namespace Demo;

            // a comment
            public class A
            {
                public int Sum(int[] values)
                {
                    var total = 0;
                    foreach (var value in values) total += value;
                    return total;
                }
            }
            """;
        var other = one.Replace("class A", "class B").Replace("values", "numbers").Replace("total", "acc").Replace("value", "n")
            .Replace("using System;", "using System.Linq;");
        // The class line differs (A, B), so the one window that holds it does; the three after it are the same code.
        Assert.Equal(3, Assert.Single(Measure(("A.cs", one), ("B.cs", other))).Windows);

        var same = one.Replace("values", "numbers").Replace("total", "acc").Replace("value", "n");
        Assert.Equal(4, Assert.Single(Measure(("A.cs", one), ("C.cs", same))).Windows);
    }

    [Fact]
    public void ThePairsOfTheBaseline_PassAsWritten_AndANewCopyFailsNamingBothPlaces()
    {
        var measured = Measure(("a.ts", SixLines), ("b.ts", $"run();\n{SixLines}"));
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "# header\na.ts  b.ts  1  one concept, to be merged\n");
            var written = new RepetitionBaseline(path).Judge(measured);
            Assert.True(written.IsClean, "the baseline as written must pass");

            File.WriteAllText(path, "# header\n");
            var empty = new RepetitionBaseline(path).Judge(measured);
            var unlisted = Assert.Single(empty.Unlisted);
            Assert.Contains("a.ts:1-6 is b.ts:2-7", unlisted);

            File.WriteAllText(path, "# header\na.ts  b.ts  1  r\n");
            var grown = new RepetitionBaseline(path).Judge(Measure(("a.ts", $"{SixLines}\n{AnotherSix}"), ("b.ts", $"{SixLines}\n{AnotherSix}")));
            Assert.Contains("1 -> 7", Assert.Single(grown.Grown));

            File.WriteAllText(path, "# header\na.ts  b.ts  3  r\n");
            var shrunk = new RepetitionBaseline(path).Judge(measured);
            Assert.Single(shrunk.Shrunk);
            Assert.True(shrunk.HoldsNothingNew);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TheRegenerator_WritesARemoval_AndRefusesACopy()
    {
        var measured = Measure(("a.ts", SixLines), ("b.ts", SixLines));
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "# header\na.ts  b.ts  4  because\nc.ts  d.ts  2  gone\n");
            new RepetitionBaseline(path).Regenerate(measured);
            Assert.Equal("# header\na.ts  b.ts  1  because\n", File.ReadAllText(path));

            File.WriteAllText(path, "# header\n");
            Assert.Throws<InvalidOperationException>(() => new RepetitionBaseline(path).Regenerate(measured));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
