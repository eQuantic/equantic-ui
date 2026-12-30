using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A file is what its author left, whoever wrote it: git, a formatter or an agent makes, renames and deletes the files of an app and of its
/// libraries while the window is open, and the next question is answered over what the disk holds then (#3308).
/// </summary>
public sealed class AFileIsReadAsItWasLeftTests
{
    private const string Label = "public sealed class Label { public string Says() => \"a label\"; }";
    private static readonly string Page = BuiltApp.PageOf("new Text(new Label().Says())");

    private static DesignSession Opened(BuiltApp app)
    {
        var session = Sessions.AnyPath();
        session.Initialize(app.Folder, app.RefsFile, generatedDir: null);
        return session;
    }

    private static void Holds(DesignSession session, BuiltApp app, string page, string said)
    {
        session.SyncBuffers([]);
        var compiled = session.Compile(app.File, page);
        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain(said);
    }

    /// <summary>A file two projects compile is one file, and one of them kept what it was.</summary>
    [Theory]
    [InlineData("app/Stamp.cs")]
    [InlineData("shared/Stamp.cs")]
    [InlineData("lib/Stamp.cs")]
    public void AFileTwoProjectsCompile_IsAsItWasWrittenInBoth(string at)
    {
        const string Stamp = "namespace Shared; internal static class Stamp { public static string Of() => \"as built\"; }";
        const string Two = "namespace Two; public sealed class Second { public string Says() => Shared.Stamp.Of(); }";
        using var app = new BuiltApp(beside: new Dictionary<string, string> { [$"../{at}"] = Stamp, ["Seal.cs"] = "namespace Common; public sealed class Seal { public string Says() => Shared.Stamp.Of(); }" });
        var second = app.Write("two/Two.cs", Two);
        app.References("Two", "two", "two/Two.cs", at);
        var session = Opened(app);
        var first = BuiltApp.PageOf("new Text(new Common.Seal().Says())");
        var other = BuiltApp.PageOf("new Text(new Two.Second().Says())");
        Holds(session, app, first, "as built");
        Holds(session, app, other, "as built");

        app.Write(at, Stamp.Replace("as built", "as saved", StringComparison.Ordinal));
        Holds(session, app, first, "as saved");
        Holds(session, app, other, "as saved");

        app.Write(at, Stamp.Replace("Of()", "Now()", StringComparison.Ordinal));
        File.WriteAllText(second, Two.Replace("Of()", "Now()", StringComparison.Ordinal));
        Holds(session, app, other, "as built");
    }

    /// <summary>A file renamed declares its types once, under its new name, and is typed in there. A class moved into another file is that
    /// file's.</summary>
    [Fact]
    public void AFileRenamed_DeclaresItsTypesOnce()
    {
        using var app = new BuiltApp();
        var label = app.Write("app/Label.cs", Label);
        var session = Opened(app);
        Holds(session, app, Page, "a label");

        var caption = Path.Combine(app.Folder, "Caption.cs");
        File.Move(label, caption);
        Holds(session, app, Page, "a label");

        session.SyncBuffers([new OpenBuffer(caption, Label.Replace("a label", "as typed", StringComparison.Ordinal))]);
        session.Compile(app.File, Page).Js.Should().Contain("as typed");

        app.Write("app/Other.cs", Label.Replace("a label", "moved", StringComparison.Ordinal));
        File.Delete(caption);
        Holds(session, app, Page, "moved");
    }

    /// <summary>A file deleted declares nothing, and what names a type of it is told so where it is named. One that is back is read again, wherever it is: in
    /// the app, in a library, or in both.</summary>
    [Theory]
    [InlineData("app/Label.cs", "new Text(new Label().Says())", "CS0246")]
    [InlineData("lib/Greeting.cs", "new Text(new Common.Greeting().Says())", "CS0234")]
    [InlineData("app/Stamp.cs", "new Text(new Common.Seal().Says())", "EQ2006")]
    public void AFileDeleted_DeclaresNothingUntilItIsBack(string at, string node, string code)
    {
        using var app = new BuiltApp(beside: new Dictionary<string, string>
        {
            ["../app/Stamp.cs"] = "namespace Shared; internal static class Stamp { public static string Of() => \"a stamp\"; }",
            ["Seal.cs"] = "namespace Common; public sealed class Seal { public string Says() => Shared.Stamp.Of(); }",
        });
        app.Write("app/Label.cs", Label);
        var file = Path.Combine([Path.GetDirectoryName(app.Folder)!, .. at.Split('/')]);
        var text = File.ReadAllText(file);
        var session = Opened(app);
        var page = BuiltApp.PageOf(node);
        var before = session.Compile(app.File, page);
        before.Marks.Should().BeEmpty();

        File.Delete(file);
        session.SyncBuffers([]);
        session.Compile(app.File, page).Marks.Select(mark => mark.Code).Distinct().Should().Equal(code);

        File.WriteAllText(file, text);
        session.SyncBuffers([]);
        session.Compile(app.File, page).Js.Should().Be(before.Js);
    }

    /// <summary>A file made since the app was opened is of the project whose folder it is in, read as that one's are: as it is typed ahead of being
    /// saved, and then as the disk has it.</summary>
    [Theory]
    [InlineData("app/Fresh.cs", "Fresh")]
    [InlineData("app/deep/er/Fresh.cs", "Fresh")]
    [InlineData("lib/Fresh.cs", "Common.Fresh")]
    [InlineData("lib/deep/Fresh.cs", "Common.Fresh")]
    public void AFileMade_IsOfTheProjectItIsIn(string at, string type)
    {
        using var app = new BuiltApp();
        var session = Opened(app);
        var page = BuiltApp.PageOf($"new Text(new {type}().Says())");
        var text = (type.StartsWith("Common", StringComparison.Ordinal) ? "namespace Common; " : "") + "public sealed class Fresh { public string Says() => \"typed\"; }";
        session.Compile(app.File, page).Success.Should().BeFalse();

        session.SyncBuffers([new OpenBuffer(Path.Combine([Path.GetDirectoryName(app.Folder)!, .. at.Split('/')]), text)]);
        session.Compile(app.File, page).Js.Should().Contain("typed");
        session.SyncBuffers([]);
        session.Compile(app.File, page).Success.Should().BeFalse("it was closed and never saved");

        app.Write(at, text.Replace("typed", "made", StringComparison.Ordinal));
        Holds(session, app, page, "made");
        app.Write(at, text.Replace("typed", "again", StringComparison.Ordinal));
        Holds(session, app, page, "again");
    }

    /// <summary>What a build writes, what a project left out when it was built and what another project holds are of neither the app nor its
    /// libraries, whenever they are written.</summary>
    [Theory]
    [InlineData("app/bin/Release/Label.cs")]
    [InlineData("app/obj/Release/Label.cs")]
    [InlineData("app/tools/Label.cs")]
    [InlineData("lib/Left.cs")]
    [InlineData("elsewhere/Label.cs")]
    public void AFileOfNeither_DeclaresNothing(string at)
    {
        using var app = new BuiltApp();
        app.Write("app/tools/Tools.csproj", "<Project />");
        app.Write("lib/Left.cs", "");
        var session = Opened(app);

        var file = app.Write(at, Label);
        session.SyncBuffers([]);
        session.Compile(app.File, Page).Success.Should().BeFalse();
        session.SyncBuffers([new OpenBuffer(file, Label)]);
        session.Compile(app.File, Page).Success.Should().BeFalse();
    }

    /// <summary>A question that hands no buffers, as one of an app nobody types in does, is of what the disk holds and of what was typed before.</summary>
    [Fact]
    public void AQuestionWithNoBuffers_KeepsTheOnesHeld()
    {
        using var app = new BuiltApp();
        var label = app.Write("app/Label.cs", Label);
        var session = Opened(app);
        session.SyncBuffers([new OpenBuffer(label, Label.Replace("a label", "as typed", StringComparison.Ordinal))]);

        app.Write("app/Fresh.cs", "public sealed class Fresh { public string Says() => \"made\"; }");
        session.SyncBuffers(null);

        session.Compile(app.File, BuiltApp.PageOf("new Text(new Label().Says() + new Fresh().Says())")).Js.Should().Contain("as typed").And.Contain("made");
    }
}
