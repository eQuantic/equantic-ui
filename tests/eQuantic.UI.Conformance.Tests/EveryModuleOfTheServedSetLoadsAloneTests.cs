using System.Collections.Concurrent;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A page may name any module of the served runtime first, so each one loads with nothing loaded before it (#2915). The library's
/// classes extend and make each other as an app's do, and their order is written into their twins, which are committed: a twin that
/// took a class derived from its own straight from that class's module would load on the pages that met the base's heir first, and
/// stop every other one.
/// </summary>
public class EveryModuleOfTheServedSetLoadsAloneTests
{
    [SkippableFact]
    public void EveryModule_LoadsAsTheFirstOneAPageNames()
    {
        var bun = JsExecutor.RequireBun();
        var set = Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Server", "wwwroot", "runtime");
        var modules = Directory.GetFiles(set, "*.js");
        modules.Should().HaveCountGreaterThan(100, $"the set the Server serves is in {set}");

        var stopped = new ConcurrentBag<string>();
        Parallel.ForEach(modules, new ParallelOptions { MaxDegreeOfParallelism = 4 }, module =>
        {
            var (code, _, stderr) = JsExecutor.RunProcess(bun, ["-e", $"await import('{new Uri(module).AbsoluteUri}')"], 60000);
            if (code != 0) stopped.Add($"{Path.GetFileName(module)}: {stderr.Trim()}");
        });

        stopped.Should().BeEmpty("a module that needs another met before it stops the page that names it first");
    }
}
