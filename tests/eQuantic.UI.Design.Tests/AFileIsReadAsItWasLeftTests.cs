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
        app.WasWrittenYesterday();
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

    /// <summary>What a build writes, what a library left out when it was built, one more file of a folder it left out whole, and what is in neither's folder
    /// are of neither the app nor its libraries, whenever they are written.</summary>
    [Theory]
    [InlineData("app/bin/Release/Label.cs")]
    [InlineData("app/obj/Release/Label.cs")]
    [InlineData("lib/obj/Release/Label.cs")]
    [InlineData("lib/Left.cs")]
    [InlineData("lib/samples/More.cs")]
    [InlineData("lib/samples/deep/More.cs")]
    [InlineData("elsewhere/Label.cs")]
    public void AFileOfNeither_DeclaresNothing(string at)
    {
        using var app = new BuiltApp();
        app.Write("lib/Left.cs", "");
        app.Write("lib/samples/Sample.cs", "");
        var session = Opened(app);

        var file = app.Write(at, Label);
        session.SyncBuffers([]);
        session.Compile(app.File, Page).Success.Should().BeFalse();
        session.SyncBuffers([new OpenBuffer(file, Label)]);
        session.Compile(app.File, Page).Success.Should().BeFalse();
    }

    /// <summary>The app's files are the ones eqc finds in its folder, when it is opened as later on: one in the folder of a project it does not reference is one of them,
    /// goes with the others where it is moved, and is written there as they are.</summary>
    [Fact]
    public void TheAppsFiles_AreTheOnesEqcFinds()
    {
        using var app = new BuiltApp();
        app.Write("app/tools/Tools.csproj", "<Project />");
        var label = app.Write("app/tools/Label.cs", Label);
        var session = Opened(app);
        Holds(session, app, Page, "a label");

        File.Move(label, Path.Combine(app.Folder, "Label.cs"));
        Holds(session, app, Page, "a label");

        app.Write("app/tools/Fresh.cs", "public sealed class Fresh { public string Says() => \"made\"; }");
        Holds(session, app, BuiltApp.PageOf("new Text(new Fresh().Says())"), "made");
    }

    /// <summary>A file of a library made since it was last built is in no list of that build, and is the library's when the app is opened as it was
    /// while it was open.</summary>
    [Theory]
    [InlineData("lib/Fresh.cs")]
    [InlineData("lib/deep/Fresh.cs")]
    public void AFileMadeSinceTheBuild_IsOfItsLibrary(string at)
    {
        using var app = new BuiltApp();
        app.WasWrittenYesterday();
        File.SetLastWriteTimeUtc(app.LibraryAssembly, DateTime.UtcNow.AddDays(-1));
        app.Write(at, "namespace Common; public sealed class Fresh { public string Says() => \"made\"; }");
        var session = Sessions.AnyPath();
        session.Initialize(app.Folder, app.RefsFile, generatedDir: null);

        session.Compile(app.File, BuiltApp.PageOf("new Text(new Common.Fresh().Says())")).Js.Should().Contain("made");
    }

    /// <summary>Two files made at once in a new folder of a library are both its own.</summary>
    [Fact]
    public void TwoFilesMadeInANewFolder_AreOfTheLibrary()
    {
        using var app = new BuiltApp();
        var session = Opened(app);
        app.Write("lib/deep/One.cs", "namespace Common; public sealed class One { public string Says() => Two.Says(); }");
        app.Write("lib/deep/Two.cs", "namespace Common; internal static class Two { public static string Says() => \"two\"; }");

        Holds(session, app, BuiltApp.PageOf("new Text(new Common.One().Says())"), "Two");
        session.Compile(app.File, BuiltApp.PageOf("new Text(new Common.One().Says())")).Js.Should().Contain("\"two\"".Replace('"', '\''));
    }

    /// <summary>A buffer closed while its file cannot be read holds what is on the disk once it can, though nobody wrote it since.</summary>
    [Fact]
    public void ABufferClosedWhileItsFileCannotBeRead_IsAsTheDiskHasIt()
    {
        using var app = new BuiltApp();
        var label = app.Write("app/Label.cs", Label);
        var session = Opened(app);
        Holds(session, app, Page, "a label");
        session.SyncBuffers([new OpenBuffer(label, Label.Replace("a label", "thrown away", StringComparison.Ordinal))]);
        session.Compile(app.File, Page).Js.Should().Contain("thrown away");

        using (Held(label)) session.SyncBuffers([]);

        Holds(session, app, Page, "a label");
    }

    /// <summary>A file another of the same time takes the name of is that other one.</summary>
    [Fact]
    public void AFileOfTheSameTimeInItsPlace_IsRead()
    {
        using var app = new BuiltApp();
        var label = app.Write("app/Label.cs", Label);
        var other = app.Write("app/Label.txt", Label.Replace("a label", "another label", StringComparison.Ordinal));
        var session = Opened(app);
        Holds(session, app, Page, "a label");

        File.Move(other, label, overwrite: true);

        Holds(session, app, Page, "another label");
    }

    /// <summary>A file whose name changes in its case alone is the same file, on a disk that tells the two apart as on one that does not.</summary>
    [Fact]
    public void AFileRenamedInItsCase_DeclaresItsTypes()
    {
        using var app = new BuiltApp();
        var label = app.Write("app/label.cs", Label);
        var session = Opened(app);
        Holds(session, app, Page, "a label");

        File.Move(label, Path.Combine(app.Folder, "Label.cs"));
        Holds(session, app, Page, "a label");
        app.Write("app/Label.cs", Label.Replace("a label", "as saved", StringComparison.Ordinal));
        Holds(session, app, Page, "as saved");
    }

    /// <summary>A file open beside the app and of no project of its is followed no further: what is above the folders the app is made of is not looked in, and one
    /// that may not be read stops no question.</summary>
    [Fact]
    public void AFileOfNoProject_AsksNothingOfTheFoldersAbove()
    {
        if (OperatingSystem.IsWindows()) return; // A folder that may be entered and not listed is said by its mode.
        using var app = new BuiltApp();
        var note = app.Write("notes/Note.cs", "public sealed class Note { }");
        var label = app.Write("app/Label.cs", Label);
        var session = Opened(app);
        var above = Path.GetDirectoryName(app.Folder)!;
        var mode = File.GetUnixFileMode(above);
        File.SetUnixFileMode(above, UnixFileMode.UserExecute);
        try
        {
            session.SyncBuffers([new OpenBuffer(note, "public sealed class Note { int n; }"), new OpenBuffer(label, Label.Replace("a label", "as typed", StringComparison.Ordinal))]);
            session.Compile(app.File, Page).Js.Should().Contain("as typed");
        }
        finally
        {
            File.SetUnixFileMode(above, mode);
        }
    }

    /// <summary>Another program has the file, and nobody else may read it.</summary>
    private static IDisposable Held(string file)
    {
        if (OperatingSystem.IsWindows()) return new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var mode = File.GetUnixFileMode(file);
        File.SetUnixFileMode(file, UnixFileMode.None);
        return new Released(() => File.SetUnixFileMode(file, mode));
    }

    private sealed class Released(Action release) : IDisposable
    {
        public void Dispose() => release();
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
