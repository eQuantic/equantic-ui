using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>A window with an editor in it, given a file of a project, and typed into: the way an app has it.</summary>
public sealed class CSharpEditorWindowTests : IDisposable
{
    private readonly TestUiThread _ui = new();

    public void Dispose() => _ui.Dispose();

    [Fact]
    public void AWordTypedInAWindow_CompletesFromTheProject()
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", """
            public class Circle
            {
                /// <summary>How far it reaches from its centre.</summary>
                public double Radius { get; set; }
                public string Name { get; set; } = "";
            }
            """);
        var text = "var circle = new Circle();\n";
        var editor = new CodeEditor(text, "csharp")
        {
            Autofocus = true, OnChanged = value => text = value, Completions = [project.File("Program.cs")],
        };
        var host = new PhotonHost(editor, PhotonTheme.Instance, new SystemSettings
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.None,
        }, 700, 400);
        // What a screen reader hears of the list: the entry selected, with its signature once the service gave it.
        string? Selected()
        {
            host.RenderFrame(new DisplayListBuilder());
            return host.Semantics().Where(node => node.Role == SemanticRole.Option && node.Selected == true).Select(node => node.Label).SingleOrDefault();
        }
        void Type(string typed)
        {
            foreach (var character in typed) host.TextInput(character.ToString());
        }
        // A question that fails is an empty list to the person, and its reason to the test.
        var list = editor.Editor.Completion;
        list.Failed += error => throw new InvalidOperationException("The service failed.", error);
        string Stood() => $"Open: {list.IsOpen}, waiting: {list.IsLoading}, entries: {list.Items.Count}, selected: {Selected()}.";
        host.RenderFrame(new DisplayListBuilder());
        host.KeyDown("ArrowDown");

        Type("circle.");
        _ui.Until(() => Selected() is not null, "a list", Stood);

        Type("Ra");
        _ui.Until(() => Selected() == "Radius, double Circle.Radius { get; set; }", "Radius, selected and said", Stood);
        host.KeyDown("Enter");
        Type(" = 2;");

        text.Should().Be("var circle = new Circle();\ncircle.Radius = 2;");
        Selected().Should().BeNull();
    }
}
