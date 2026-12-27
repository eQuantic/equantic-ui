using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// What the palette adds takes children at once (#2835): an entry whose factory takes a list of components writes the
/// list, empty, because an edit goes into a list the file writes and is refused where there is none. The containers are
/// read from the factories, the framework's and the app's, and never listed here.
/// </summary>
public sealed class AContainerFromThePaletteTakesChildrenTests
    : IClassFixture<AContainerFromThePaletteTakesChildrenTests.Project>
{
    private readonly Project _project;

    public AContainerFromThePaletteTakesChildrenTests(Project project) => _project = project;

    /// <summary>Every shape an app's factory can take a list of components in, and the call each one is offered as.</summary>
    [Theory]
    [InlineData("Shelf", "Shelf(children: [])")]
    [InlineData("Section", "Section(\"Section\", children: [])")]
    [InlineData("Rows", "Rows(rows: [], \"Rows\")")]
    [InlineData("Sides", "Sides(start: [], end: [])")]
    [InlineData("Badges", "Badges(icons: [])")]
    [InlineData("Listed", "Listed(items: [])")]
    [InlineData("Spread", "Spread(children: [])")]
    [InlineData("Layers", "Layers(@base: [])")]
    public void AnAppsOwnContainer_IsOfferedWithItsListsEmpty(string name, string snippet) =>
        _project.Entry(name).Snippet.Should().Be(snippet);

    [Theory]
    [InlineData("Column", "Column(children: [])")]
    [InlineData("Row", "Row(children: [])")]
    [InlineData("Stack", "Stack(children: [])")]
    [InlineData("AppBar", "AppBar(Text(\"AppBar\"), actions: [])")]
    public void AFrameworksContainer_IsOfferedWithItsListsEmpty(string name, string snippet) =>
        _project.Entry(name).Snippet.Should().Be(snippet);

    /// <summary>A list of data is not one a child goes into, and neither is a callback that answers a component.</summary>
    [Theory]
    [InlineData("Tagged", "Tagged()")]
    [InlineData("Built", "Built()")]
    public void WhatIsNotAListOfComponents_IsLeftOut(string name, string snippet) =>
        _project.Entry(name).Snippet.Should().Be(snippet);

    /// <summary>
    /// Each container the palette offers is added to a screen, then a child to each of its lists, and the engine
    /// answers an edit only when the file still compiles.
    /// </summary>
    [Fact]
    public void EveryContainerThePaletteOffers_TakesAChildInEachOfItsLists()
    {
        var palette = _project.Session.Palette();
        var factories = typeof(eQuantic.UI.Components.UI)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(factory => typeof(VisualNode).IsAssignableFrom(factory.ReturnType))
            .Select(factory => (factory.Name, Lists: factory.GetParameters().Where(IsAListOfComponents).Select(p => p.Name!).ToArray()))
            .Where(factory => palette.Any(entry => entry.Name == factory.Name && entry.Source == "framework"))
            .Concat(Project.AppContainers)
            .Where(factory => factory.Lists.Length > 0)
            .ToArray();
        factories.Select(factory => factory.Name).Should().Contain(["Column", "Row", "Stack", "AppBar", "Shelf", "Spread"]);

        var refused = new List<string>();
        foreach (var (name, lists) in factories)
        {
            var snippet = _project.Entry(name).Snippet;
            var added = _project.Session.InsertChild(
                _project.Probe, Project.Screen, _project.Origin(Project.Screen, "Column(gap: Space.S4"), 0, snippet);
            if (!added.Applied)
            {
                refused.Add($"{snippet}: {added.Reason}");
                continue;
            }

            var source = Project.Apply(Project.Screen, added);
            foreach (var list in lists)
            {
                var child = _project.Session.InsertChild(
                    _project.Probe, source, _project.Origin(source, snippet), 0, "Icon(Icons.Check)", list);
                if (!child.Applied) refused.Add($"{snippet}, a child in {list}: {child.Reason}");
                else if (!Project.Apply(source, child).Contains($"{list}: [Icon(Icons.Check)]", StringComparison.Ordinal))
                    refused.Add($"{snippet}, a child in {list}: written somewhere else");
            }
        }

        refused.Should().BeEmpty("a container is added to be filled:\n" + string.Join("\n", refused));
    }

    [Fact]
    public void AChildOfTheScreen_MovesIntoAContainerThatWasJustAdded()
    {
        var added = _project.Session.InsertChild(
            _project.Probe, Project.Screen, _project.Origin(Project.Screen, "Column(gap: Space.S4"), 1, _project.Entry("Row").Snippet);
        added.Applied.Should().BeTrue(added.Reason);
        var source = Project.Apply(Project.Screen, added);

        var moved = _project.Session.MoveAcross(
            _project.Probe, source, _project.Origin(source, "Text(\"first\")"), _project.Origin(source, "Row(children: [])"), 0);

        moved.Applied.Should().BeTrue(moved.Reason);
        Project.Apply(source, moved).Should().Contain("Row(children: [Text(\"first\")])");
    }

    /// <summary>The refusal is right for a call a person wrote: it says why, and the file is left as it is.</summary>
    [Fact]
    public void AContainerWrittenWithoutAList_StillSaysWhyItTakesNone()
    {
        var origin = _project.Origin(Project.Screen, "Row(gap: Space.S2)");

        _project.Session.Inspect(_project.Probe, Project.Screen, origin)!.InsertReason
            .Should().Contain("without a children list");
        var edit = _project.Session.InsertChild(_project.Probe, Project.Screen, origin, 0, "Divider()");
        edit.Applied.Should().BeFalse();
        edit.Reason.Should().Contain("without a children list");
    }

    private static bool IsAListOfComponents(ParameterInfo parameter)
    {
        var type = parameter.ParameterType;
        var element = type.IsArray ? type.GetElementType()
            : typeof(System.Collections.IEnumerable).IsAssignableFrom(type) && type.GenericTypeArguments is [var single] ? single
            : null;
        return typeof(VisualNode).IsAssignableFrom(element);
    }

    /// <summary>One project for every case: a screen, and the surface the generator writes beside an app's components.</summary>
    public sealed class Project : IDisposable
    {
        internal const string Screen = """
            global using static AppUI;

            using System;
            using System.Collections.Generic;
            using eQuantic.UI.Primitives;
            using eQuantic.UI.Components;
            using static eQuantic.UI.Components.UI;
            using StatelessComponent = eQuantic.UI.Primitives.StatelessComponent;

            [Page("/probe")]
            public sealed class Probe : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    return Column(gap: Space.S4, children: [
                        Text("first"),
                        Row(gap: Space.S2),
                    ]);
                }
            }

            public static class AppUI
            {
                public static VisualNode Shelf(string? title = null, IReadOnlyList<VisualNode>? children = null) => Text("");
                public static VisualNode Section(string title, VisualNode[] children, string? key = null) => Text(title);
                public static VisualNode Rows(IEnumerable<VisualNode> rows, string title) => Text(title);
                public static VisualNode Sides(IList<VisualNode>? start = null, ICollection<VisualNode>? end = null) => Text("");
                public static VisualNode Badges(IReadOnlyCollection<Icon>? icons = null) => Text("");
                public static VisualNode Listed(List<VisualNode>? items = null) => Text("");
                public static VisualNode Spread(params VisualNode[] children) => Text("");
                public static VisualNode Layers(IReadOnlyList<VisualNode>? @base = null) => Text("");
                public static VisualNode Tagged(IReadOnlyList<string>? tags = null) => Text("");
                public static VisualNode Built(Func<VisualNode>? builder = null) => Text("");
            }
            """;

        internal static readonly (string Name, string[] Lists)[] AppContainers =
        [
            ("Shelf", ["children"]), ("Section", ["children"]), ("Rows", ["rows"]), ("Sides", ["start", "end"]),
            ("Badges", ["icons"]), ("Listed", ["items"]), ("Spread", ["children"]),
            ("Layers", ["base"]),
        ];

        private readonly string _directory = Path.Combine(Path.GetTempPath(), "eq-containers-" + Guid.NewGuid().ToString("N"));

        public Project()
        {
            Directory.CreateDirectory(Path.Combine(_directory, "Screens"));
            Probe = Path.Combine(_directory, "Screens", "Probe.cs");
            File.WriteAllText(Probe, Screen);
            File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
            Session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null);
        }

        public string Probe { get; }

        internal DesignSession Session { get; } = Sessions.AnyPath();

        public void Dispose()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }

        public PaletteEntry Entry(string name) =>
            Session.Palette().Should().ContainSingle(entry => entry.Name == name, $"the palette offers {name}").Subject;

        public string Origin(string source, string fragment) => ScreenText.Origin(Probe, source, fragment);

        public static string Apply(string source, EditResult edit) => ScreenText.Apply(source, edit);
    }
}
