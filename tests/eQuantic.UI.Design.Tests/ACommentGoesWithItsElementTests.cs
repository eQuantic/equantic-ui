using FluentAssertions;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A comment goes with the element it describes, whatever the edit does to the element (#2831).
/// <para>
/// Each case writes a list before and after the edit, whole, because what goes wrong here is what the edit does to its
/// neighbours: C# hangs the comment that ends a line on the comma, and the one above an element on that element, so
/// taking an element out took the next one's comment and left its own. Every case runs with both line endings.
/// </para>
/// </summary>
public sealed class ACommentGoesWithItsElementTests : IClassFixture<ACommentGoesWithItsElementTests.Project>
{
    private readonly Project _project;

    public ACommentGoesWithItsElementTests(Project project) => _project = project;

    public static TheoryData<string, string, string, string> Removals => new()
    {
        {
            "the first of several", "a",
            """
            [
                // About a,
                // on two lines.
                Text("a"), // a's own end
                // About b.
                Text("b"), // b's own end
            ]
            """,
            """
            [
                // About b.
                Text("b"), // b's own end
            ]
            """
        },
        {
            "one in the middle", "b",
            """
            [
                Text("a"), // a's own end
                /* About b. */
                Text("b"), // b's own end
                // About c.
                Text("c"),
            ]
            """,
            """
            [
                Text("a"), // a's own end
                // About c.
                Text("c"),
            ]
            """
        },
        {
            "the last, with a comma after it", "b",
            """
            [
                // About a.
                Text("a"), // a's own end
                // About b.
                Text("b"), // b's own end
            ]
            """,
            """
            [
                // About a.
                Text("a"), // a's own end
            ]
            """
        },
        {
            "the last, with no comma after it", "b",
            """
            [
                Text("a"), // a's own end
                // About b.
                Text("b") // b's own end
            ]
            """,
            """
            [
                Text("a") // a's own end
            ]
            """
        },
        {
            "the only one", "a",
            """
            [
                // About a.
                Text("a"), // a's own end
            ]
            """,
            """
            [
            ]
            """
        },
        {
            "the first of a line", "a",
            """[/* about a */ Text("a"), /* about b */ Text("b"), Text("c") /* about c */]""",
            """[/* about a */ /* about b */ Text("b"), Text("c") /* about c */]"""
        },
        {
            "the middle of a line", "b",
            """[Text("a"), /* about b */ Text("b"), Text("c") /* about c */]""",
            """[Text("a"), Text("c") /* about c */]"""
        },
        {
            "the last of a line", "c",
            """[Text("a"), /* about b */ Text("b"), Text("c") /* about c */]""",
            """[Text("a"), /* about b */ Text("b")]"""
        },
        {
            "the only one of a line", "a",
            """[Text("a")]""",
            """[]"""
        },
        {
            "one under a comment a blank line sets apart", "a",
            """
            [ // What the list holds.
                // The greeting.

                // About a.
                Text("a"),
                Text("b"),
            ]
            """,
            """
            [ // What the list holds.
                // The greeting.

                Text("b"),
            ]
            """
        },
        {
            "one before a comment a blank line sets apart", "a",
            """
            [
                Text("a"),

                // The rest.

                Text("b"),
            ]
            """,
            """
            [
                // The rest.

                Text("b"),
            ]
            """
        },
        {
            "one between two groups", "b",
            """
            [
                Text("a"),
                Text("b"), // b's own end

                Text("c"),
            ]
            """,
            """
            [
                Text("a"),

                Text("c"),
            ]
            """
        },
        {
            "one that shares its line", "a",
            """
            [
                // About the pair.
                Text("a"), Text("b"), // the pair's end
                Text("c"),
            ]
            """,
            """
            [
                // About the pair.
                Text("b"), // the pair's end
                Text("c"),
            ]
            """
        },
        {
            "one that ends a shared line", "b",
            """
            [
                Text("a"), Text("b"), // the pair's end
                Text("c"),
            ]
            """,
            """
            [
                Text("a"), // the pair's end
                Text("c"),
            ]
            """
        },
        {
            "one under a directive", "a",
            """
            [
            #pragma warning disable CS0618
                // About a.
                Text("a"),
            #pragma warning restore CS0618
                Text("b"),
            ]
            """,
            """
            [
            #pragma warning disable CS0618
            #pragma warning restore CS0618
                Text("b"),
            ]
            """
        },
    };

    [Theory, MemberData(nameof(Removals))]
    public void ARemoval_TakesTheElementsCommentsAndNoOtherOnes(string which, string text, string before, string after) =>
        Project.InBothLineEndings(before, after, (source, expected) =>
        {
            var edit = _project.Session.RemoveChild(_project.Probe, source, _project.Text(source, text));

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected, $"the element removed is {which}");
        });

    public static TheoryData<string, string, int, string, string> Reorders => new()
    {
        {
            "down, past one with comments", "a", 2,
            """
            [
                // About a.
                Text("a"), // a's own end
                // About b.
                Text("b"), // b's own end
                Text("c"),
            ]
            """,
            """
            [
                // About b.
                Text("b"), // b's own end
                // About a.
                Text("a"), // a's own end
                Text("c"),
            ]
            """
        },
        {
            "up, to the first place", "c", 0,
            """
            [
                Text("a"), // a's own end
                Text("b"),
                // About c.
                Text("c"), // c's own end
            ]
            """,
            """
            [
                // About c.
                Text("c"), // c's own end
                Text("a"), // a's own end
                Text("b"),
            ]
            """
        },
        {
            "to the end of a list with no comma there", "a", 2,
            """
            [
                Text("a"), // a's own end
                // About b.
                Text("b") // b's own end
            ]
            """,
            """
            [
                // About b.
                Text("b"), // b's own end
                Text("a") // a's own end
            ]
            """
        },
        {
            "past a comment a blank line sets apart", "a", 2,
            """
            [
                Text("a"), // a's own end

                // The rest.

                Text("b"),
            ]
            """,
            """
            [
                Text("b"),

                // The rest.

                Text("a"), // a's own end
            ]
            """
        },
        {
            "to a bracket's own line", "b", 0,
            """
            [Text("a"),
                // About b.
                Text("b")]
            """,
            """
            [
                // About b.
                Text("b"),
                Text("a")]
            """
        },
        {
            "to beside the closing bracket", "a", 2,
            """
            [
                Text("a"), // a's own end
                Text("b")]
            """,
            """
            [
                Text("b"),
                Text("a") // a's own end
            ]
            """
        },
        {
            "where the next one's comment begins on the line", "b", 0,
            """
            [
                Text("a"), /* About b,
                on two lines. */ Text("b"), // b's own end
            ]
            """,
            """
            [
                /* About b,
                on two lines. */ Text("b"), // b's own end
                Text("a"),
            ]
            """
        },
        {
            "past a place nobody has written yet", "a", 3,
            """
            [
                Text("a"),,
                Text("b"),
            ]
            """,
            """
            [
                ,Text("b"),
                Text("a"),
            ]
            """
        },
        {
            "within a line", "a", 3,
            """[Text("a"), /* second */ Text("b"), Text("c")]""",
            """[Text("b"), /* second */ Text("c"), Text("a")]"""
        },
    };

    [Theory, MemberData(nameof(Reorders))]
    public void AReorder_KeepsEachElementWithItsComments(string which, string text, int gap, string before, string after) =>
        Project.InBothLineEndings(before, after, (source, expected) =>
        {
            var edit = _project.Session.ReorderChild(_project.Probe, source, _project.Text(source, text), gap);

            edit.Applied.Should().BeTrue(edit.Reason);
            var written = Project.Apply(source, edit);
            written.Should().Be(expected, $"the element goes {which}");
            Project.At(written, edit.Origin).Should().Be($"Text(\"{text}\")");
        });

    [Fact]
    public void AMoveByOnePlace_KeepsEachElementWithItsComments() => Project.InBothLineEndings(
        """
        [
            Text("a"), // a's own end
            // About b.
            Text("b"),
        ]
        """,
        """
        [
            // About b.
            Text("b"),
            Text("a"), // a's own end
        ]
        """,
        (source, expected) =>
        {
            var edit = _project.Session.MoveChild(_project.Probe, source, _project.Text(source, "b"), -1);

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected);
        });

    public static TheoryData<string, int, string, string> Moves => new()
    {
        {
            "among elements with comments", 1,
            """
            [
                Text("before"), // before's own end
                // About x,
                // on two lines.
                Text("x"), // x's own end
                // About the column.
                Column(gap: Space.S1, children: [
                    // About a.
                    Text("a"), // a's own end
                    // About b.
                    Text("b"),
                ]),
            ]
            """,
            """
            [
                Text("before"), // before's own end
                // About the column.
                Column(gap: Space.S1, children: [
                    // About a.
                    Text("a"), // a's own end
                    // About x,
                    // on two lines.
                    Text("x"), // x's own end
                    // About b.
                    Text("b"),
                ]),
            ]
            """
        },
        {
            "to the end of a list whose last has a comma", 1,
            """
            [
                // About x.
                Text("x"), // x's own end
                Column(gap: Space.S1, children: [
                    Text("a"), // a's own end
                ]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [
                    Text("a"), // a's own end
                    // About x.
                    Text("x"), // x's own end
                ]),
            ]
            """
        },
        {
            "to the end of a list whose last has none", 1,
            """
            [
                // About x.
                Text("x"), // x's own end
                Column(gap: Space.S1, children: [
                    Text("a") // a's own end
                ]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [
                    Text("a"), // a's own end
                    // About x.
                    Text("x") // x's own end
                ]),
            ]
            """
        },
        {
            "to the start of a list written on one line", 0,
            """
            [
                // About x.
                Text("x"), // x's own end
                Column(gap: Space.S1, children: [Text("a"), Text("b")]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [
                    // About x.
                    Text("x"), // x's own end
                    Text("a"), Text("b")]),
            ]
            """
        },
        {
            "to the end of a list written on one line", 2,
            """
            [
                Text("x"), // x's own end
                Column(gap: Space.S1, children: [Text("a"), Text("b")]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [Text("a"), Text("b"),
                    Text("x") // x's own end
                ]),
            ]
            """
        },
        {
            "with no comment, to a list written on one line", 1,
            """
            [
                Text("x"),
                Column(gap: Space.S1, children: [Text("a"), /* about b */ Text("b")]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [Text("a"), Text("x"), /* about b */ Text("b")]),
            ]
            """
        },
        {
            "to an empty list", 0,
            """
            [
                // About x.
                Text("x"), // x's own end
                Column(gap: Space.S1, children: []),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [
                    // About x.
                    Text("x") // x's own end
                ]),
            ]
            """
        },
        {
            "to a list that holds a comment alone", 0,
            """
            [
                Text("x"), // x's own end
                Column(gap: Space.S1, children: [/* none yet */]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [
                    Text("x") // x's own end
                /* none yet */]),
            ]
            """
        },
        {
            "before a comment that closes the list's line", 1,
            """
            [
                Text("x"), // x's own end
                Column(gap: Space.S1, children: [Text("a"), /* room for more */]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [Text("a"),
                    Text("x"), // x's own end
                /* room for more */]),
            ]
            """
        },
        {
            "out of the list it is alone in", 0,
            """
            [
                Column(gap: Space.S1, children: [
                    // About a.
                    Text("a"),
                ]),
                Column(gap: Space.S2, children: [
                    // About x.
                    Text("x") /* beside x */, // x's own end
                ]),
            ]
            """,
            """
            [
                Column(gap: Space.S1, children: [
                    // About x.
                    Text("x") /* beside x */, // x's own end
                    // About a.
                    Text("a"),
                ]),
                Column(gap: Space.S2, children: [
                ]),
            ]
            """
        },
    };

    [Theory, MemberData(nameof(Moves))]
    public void AMoveToAnotherList_CarriesTheElementsComments(string which, int gap, string before, string after) =>
        Project.InBothLineEndings(before, after, (source, expected) =>
        {
            var edit = _project.Session.MoveAcross(
                _project.Probe, source, _project.Text(source, "x"), _project.Origin(source, "Column(gap: Space.S1"), gap);

            edit.Applied.Should().BeTrue(edit.Reason);
            var written = Project.Apply(source, edit);
            written.Should().Be(expected, $"the element goes {which}");
            Project.At(written, edit.Origin).Should().Be("Text(\"x\")");
        });

    [Fact]
    public void AnInsertion_LeavesTheNextElementItsComments() => Project.InBothLineEndings(
        """
        [
            Text("a"), // a's own end
            // About b.
            Text("b"),
        ]
        """,
        """
        [
            Text("a"), // a's own end
            Divider(),
            // About b.
            Text("b"),
        ]
        """,
        (source, expected) =>
        {
            var edit = _project.Session.InsertChild(
                _project.Probe, source, _project.Origin(source, "Column(gap: Space.S4"), 1, "Divider()");

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected);
        });

    [Fact]
    public void ACopyBeforeAPlaceNobodyHasWrittenYet_StaysInTheList() => Project.InBothLineEndings(
        """
        [
            Text("a"),,
            Text("b"),
        ]
        """,
        """
        [
            Text("a"),Text("a"),
            ,
            Text("b"),
        ]
        """,
        (source, expected) =>
        {
            var edit = _project.Session.DuplicateChild(_project.Probe, source, _project.Text(source, "a"));

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected);
        });

    [Fact]
    public void AnInsertionAtTheEnd_LeavesTheLastElementItsComment() => Project.InBothLineEndings(
        """
        [
            Text("a"), // a's own end
        ]
        """,
        """
        [
            Text("a"), // a's own end
            Divider(),
        ]
        """,
        (source, expected) =>
        {
            var edit = _project.Session.InsertChild(
                _project.Probe, source, _project.Origin(source, "Column(gap: Space.S4"), 1, "Divider()");

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected);
        });

    [Fact]
    public void ACopy_StandsAfterTheElementsCommentAndBeforeTheNextOnes() => Project.InBothLineEndings(
        """
        [
            // About a.
            Text("a"), // a's own end
            // About b.
            Text("b"),
        ]
        """,
        """
        [
            // About a.
            Text("a"), // a's own end
            Text("a"),
            // About b.
            Text("b"),
        ]
        """,
        (source, expected) =>
        {
            var edit = _project.Session.DuplicateChild(_project.Probe, source, _project.Text(source, "a"));

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected);
        });

    [Fact]
    public void AValueOfANamedList_GoesWithItsComments() => Project.InBothLineEndings(
        """
        [
            Grid(columns: [
                // The names.
                GridTrack.Flex(), // as wide as it can
                // The amounts.
                GridTrack.Fixed(120),
            ], gap: 12, children: []),
        ]
        """,
        """
        [
            Grid(columns: [
                // The amounts.
                GridTrack.Fixed(120),
            ], gap: 12, children: []),
        ]
        """,
        (source, expected) =>
        {
            var edit = _project.Session.RemoveAt(
                _project.Probe, source, _project.Origin(source, "Grid(columns"), "columns", 0);

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected);
        });

    [Fact]
    public void AMemberOfAnInitializer_GoesWithItsComments() => Project.InBothLineEndings(
        """
        [
            Box(new BoxStyle
            {
                // Room to breathe.
                Padding = EdgeInsets.All(Space.S4), // the card's own step
                // One line around it.
                BorderWidth = 1,
            }, Text("a")),
        ]
        """,
        """
        [
            Box(new BoxStyle
            {
                // One line around it.
                BorderWidth = 1,
            }, Text("a")),
        ]
        """,
        (source, expected) =>
        {
            var edit = _project.Session.UnsetProperty(
                _project.Probe, source, _project.Origin(source, "Box(new BoxStyle"), "style.Padding");

            edit.Applied.Should().BeTrue(edit.Reason);
            Project.Apply(source, edit).Should().Be(expected);
        });

    /// <summary>One project for every case: the buffer is what changes, and the session reads it on each request.</summary>
    public sealed class Project : IDisposable
    {
        private const string Screen = """
            using eQuantic.UI.Primitives;
            using eQuantic.UI.Components;
            using static eQuantic.UI.Components.UI;
            using StatelessComponent = eQuantic.UI.Primitives.StatelessComponent;

            [Page("/probe")]
            public sealed class Probe : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    return Column(gap: Space.S4, children: $list$);
                }
            }
            """;

        private readonly string _directory = Path.Combine(Path.GetTempPath(), "eq-comments-" + Guid.NewGuid().ToString("N"));

        public Project()
        {
            Directory.CreateDirectory(Path.Combine(_directory, "Screens"));
            Probe = Path.Combine(_directory, "Screens", "Probe.cs");
            File.WriteAllText(Probe, In("[]"));
            File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
            Session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null);
        }

        public string Probe { get; }

        internal DesignSession Session { get; } = Sessions.AnyPath();

        public void Dispose()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }

        /// <summary>The screen with a list as its children, written at the depth a screen writes it.</summary>
        private static string In(string list) => Screen.ReplaceLineEndings("\n").Replace(
            "$list$",
            string.Join('\n', list.ReplaceLineEndings("\n").Split('\n')
                .Select((line, index) => index == 0 || line.Length == 0 || line[0] == '#' ? line : "        " + line)),
            StringComparison.Ordinal);

        public static void InBothLineEndings(string before, string after, Action<string, string> check)
        {
            foreach (var ending in new[] { "\n", "\r\n" })
                check(In(before).ReplaceLineEndings(ending), In(after).ReplaceLineEndings(ending));
        }

        public string Text(string source, string value) => Origin(source, $"Text(\"{value}\")");

        public string Origin(string source, string fragment)
        {
            var at = source.IndexOf(fragment, StringComparison.Ordinal);
            at.Should().BeGreaterThanOrEqualTo(0, $"the screen should contain '{fragment}'");
            var lines = SourceText.From(source).Lines;
            var (start, end) = (lines.GetLinePosition(at), lines.GetLinePosition(at + fragment.Length));
            return $"{Probe}|{start.Line}:{start.Character}|{end.Line}:{end.Character}";
        }

        public static string Apply(string source, EditResult edit)
        {
            var text = SourceText.From(source);
            return text.Replace(
                TextSpan.FromBounds(
                    text.Lines[edit.StartLine].Start + edit.StartColumn,
                    text.Lines[edit.EndLine].Start + edit.EndColumn),
                edit.NewText).ToString();
        }

        /// <summary>What an origin names in a text, exactly.</summary>
        public static string At(string source, string? origin)
        {
            origin.Should().NotBeNull();
            var lines = SourceText.From(source).Lines;
            int Position(string place) => place.Split(':') is [var line, var character]
                ? lines[int.Parse(line)].Start + int.Parse(character)
                : throw new FormatException(place);
            var parts = origin!.Split('|');
            return source[Position(parts[^2])..Position(parts[^1])];
        }
    }
}
