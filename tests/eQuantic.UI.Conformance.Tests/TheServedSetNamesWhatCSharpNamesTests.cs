using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The served set renames every class (#3065), and the runtime's own specs run on the sources, where each class has the name it
/// was written with, so what a message says of an SDK component is asked of the set itself.
/// </summary>
public class TheServedSetNamesWhatCSharpNamesTests
{
    [Fact]
    public void AComponentThatFails_IsNamedAsCSharpNamesIt()
    {
        JsExecutor.RequireBun();
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var accordion = new Uri(new Uri(runtime), "Accordion.js");

        var said = JsExecutor.Run($$"""
            import { StatelessComponent } from '{{runtime}}';
            import { Accordion } from '{{accordion}}';
            const said = [];
            console.error = (first) => said.push(String(first));
            const fails = () => { throw new Error('no'); };
            class Page extends StatelessComponent {
              static $typeId = 'App.Pages.Board';
              build() { return Object.assign(new Accordion([]), { build: fails }); }
            }
            class Row extends StatelessComponent {
              static $typeId = 'App.Pages.Board+Row`1';
              build() { return fails(); }
            }
            new Page().render();
            new Row().render();
            console.log(said.join('\n'));
            """);

        said.Trim().Split('\n').Should().Equal(
            "[eQuantic.UI] Accordion failed to render and was contained",
            "[eQuantic.UI] Row failed to render and was contained");
    }
}
