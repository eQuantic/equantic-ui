using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// A browser spec that presses, types, focuses or moves the pointer waits for the page to hydrate first, each time it opens one (#2968).
/// Before that the server's markup is on screen with no handler behind it, so what the spec does reaches nothing and the case
/// fails on a busy machine with nothing wrong in the SDK, or passes one that says nothing happened. The network going quiet is
/// not that moment, only usually after it. A pull request's own run runs none of the browser specs, so this reads them.
/// </summary>
public partial class ABrowserSpecActsOnAHydratedPageTests
{
    private static string Specs([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "e2e", "tests"));

    [Fact]
    public void EverySpecThatActs_WaitsForThePageItOpened()
    {
        var specs = Directory.GetFiles(Specs(), "*.spec.ts");
        specs.Should().HaveCountGreaterThan(20, "the browser specs are read from {0}", Specs());

        var unwaited = specs.Order(StringComparer.Ordinal)
            .SelectMany(path => Unwaited(File.ReadAllText(path)).Select(line => $"{Path.GetFileName(path)}:{line}"));

        string.Join(", ", unwaited).Should().BeEmpty(
            "`await settled(page)`, or `hydration(page)`, from support/pages.ts, comes right after the page is opened, before anything is done to it");
    }

    [Theory]
    [InlineData("await page.goto('/form');\nawait page.getByRole('button').click();", 1)]
    [InlineData("await page.goto('/form');\nawait page.waitForLoadState('networkidle');\nawait page.mouse.move(1, 1);", 1)]
    [InlineData("async function start(page) {\n  await page.goto('/form');\n}\ntest('a', async ({ page }) => {\n  await page.keyboard.press('a');\n});", 2)]
    [InlineData("import { open } from '../support/pages';\nawait open(page, '/form');\nawait page.keyboard.press('a');", 2)]
    [InlineData("await page.goto('/a');\nawait hydration(page);\nawait page.reload();\nawait page.keyboard.press('a');", 3)]
    [InlineData("import { open } from '../support/pages';\nawait open(fresh, '/form');\nawait fresh.keyboard.press('a');", 2)]
    [InlineData("await page.locator('xpath=./*').click();\nawait page.goto('/form');\nawait page.keyboard.press('a'); /* a */", 2)]
    [InlineData("await page.goto('/form');\nawait page.getByRole('link').focus();\nawait hydration(page);", 1)]
    [InlineData("test('a', async () => {\n  await browser.newContext({ javaScriptEnabled: false });\n});\ntest('b', async ({ page }) => {\n  await page.goto('/form');\n  await page.keyboard.press('a');\n});", 5)]
    [InlineData("test.describe('a', () => {\n  test.use({ javaScriptEnabled: false });\n  test('b', async ({ page }) => {\n    await page.goto('/form');\n  });\n});\ntest('c', async ({ page }) => {\n  await page.goto('/form');\n  await page.keyboard.press('a');\n});", 8)]
    [InlineData("import { open } from '../support/pages';\nawait open(await context.newPage(), '/form');\nawait page.keyboard.press('a');", 2)]
    [InlineData("await page.goto('/form');\nawait page.getByRole('textbox').clear();", 1)]
    [InlineData("test.use({ viewport: { width: 9, height: 9 } });\n\ntest('a', async ({ page }) => {\n  await page.goto('/form');\n  await page.keyboard.press('a');\n});", 4)]
    public void ASpecThatDoesNot_IsNamedByTheLineThatOpensThePage(string spec, int line) => Unwaited(spec).Should().Equal(line);

    [Theory]
    [InlineData("await page.goto('/form');\n// The server's markup has no handler yet.\nawait hydration(page);\nawait page.getByRole('button').click();")]
    [InlineData("await page.goto('/form');\nawait settled(page);\nawait page.getByRole('button').click();")]
    [InlineData("await page.goto('/');\nexpect(await page.evaluate(() => document.title)).toBe('a');")]
    [InlineData("// await page.goto('/form');\nawait page.keyboard.press('a');")]
    [InlineData("const context = await browser.newContext({ javaScriptEnabled: false });\nawait page.goto('/form');\nawait page.keyboard.press('a');")]
    [InlineData("test.describe('a', () => {\n  test.use({ javaScriptEnabled: false });\n\n  test('b', async ({ page }) => {\n    await page.goto('/form');\n    await page.keyboard.press('a');\n  });\n});")]
    [InlineData("test.describe('a', () => {\n  // The server's markup.\n\n  test.use({ javaScriptEnabled: false });\n\n  test('b', async ({ page }) => {\n    await page.goto('/form');\n    await page.keyboard.press('a');\n  });\n});")]
    [InlineData("import { test } from '@playwright/test';\n\ntest.use({ javaScriptEnabled: false });\n\ntest('b', async ({ page }) => {\n  await page.goto('/form');\n  await page.keyboard.press('a');\n});")]
    [InlineData("test.use({ viewport: { width: 9, height: 9 }, javaScriptEnabled: false });\ntest('b', async ({ page }) => {\n  await page.goto('/form');\n  await page.keyboard.press('a');\n});")]
    [InlineData("test.use({\n  javaScriptEnabled: false,\n  viewport: { width: 9, height: 9 },\n});\ntest('b', async ({ page }) => {\n  await page.goto('/form');\n  await page.keyboard.press('a');\n});")]
    public void ASpecThatWaits_OrDoesNothingToThePage_IsNot(string spec) => Unwaited(spec).Should().BeEmpty();

    /// <summary>The lines of a spec that open a page and are followed by another step before the wait, when the spec acts at all.</summary>
    private static List<int> Unwaited(string spec)
    {
        spec = Comment().Replace(spec, comment => new string('\n', comment.Value.Count(c => c == '\n')));
        var found = new List<int>();
        if (!Act().IsMatch(spec)) return found;

        var opensBySupport = SupportsOpen().IsMatch(spec);
        var runsNoScript = false;
        var quietUntil = 0;
        int? opened = null;
        foreach (Match step in Step().Matches(spec))
        {
            if (step.Groups["open"].Success && !opensBySupport) continue;
            if (step.Groups["wait"].Success)
            {
                opened = null;
                continue;
            }

            // A page that runs no script never hydrates, and what the case does there is asked of the server's markup. A group
            // that says so says it for its cases, and one context for the case that makes it.
            if (step.Groups["quiet"].Success)
            {
                quietUntil = EndOfItsGroup(spec, step);
                continue;
            }

            if (step.Groups["still"].Success)
            {
                runsNoScript = true;
                continue;
            }

            if (opened is { } line) found.Add(line);
            if (step.Groups["edge"].Success) runsNoScript = false;
            var opens = !runsNoScript && step.Index >= quietUntil && (step.Groups["goto"].Success || step.Groups["open"].Success);
            opened = opens ? spec.AsSpan(0, step.Index).Count('\n') + 1 : null;
        }

        if (opened is { } last) found.Add(last);
        return found;
    }

    /// <summary>Where the group a line stands in ends: at the first line after it written less deep.</summary>
    private static int EndOfItsGroup(string spec, Match line)
    {
        var depth = line.Groups["depth"].Length;
        var end = Regex.Match(spec[line.Index..], $@"^ {{0,{depth - 1}}}\S", RegexOptions.Multiline);
        return depth > 0 && end.Success ? line.Index + end.Index : spec.Length;
    }

    [GeneratedRegex(@"(?<=^|\s)(/\*.*?\*/|//[^\n]*)", RegexOptions.Singleline)]
    private static partial Regex Comment();

    private const string Acts =
        @"\.(click|dblclick|fill|press|pressSequentially|type|tap|hover|check|uncheck|selectOption|setInputFiles|dragTo|focus|dispatchEvent|clear|setChecked|dragAndDrop)\(|\.(keyboard|mouse|touchscreen)\.";

    [GeneratedRegex(Acts)]
    private static partial Regex Act();

    [GeneratedRegex(@"import \{[^}]*\bopen\b[^}]*\} from '\.\./support/pages'")]
    private static partial Regex SupportsOpen();

    [GeneratedRegex(@"(?<goto>\.(goto|reload)\()|(?<open>\bopen\(\s*(await [\w.]+\(\)|\w+)\s*,)|(?<wait>\b(hydration|hydrated|settled)\(|__EQ_HYDRATION__)|(?<quiet>^(?<depth> *)test\.use\(\{[^;]*?\bjavaScriptEnabled: false\b[^;]*?\}\))|(?<still>\bjavaScriptEnabled: false\b)|(?<act>" + Acts
        + @")|(?<edge>^[ \t]*(test(\.\w+)*\(|(async )?function\b|(export )?const \w+ = (async )?\())", RegexOptions.Multiline)]
    private static partial Regex Step();
}
