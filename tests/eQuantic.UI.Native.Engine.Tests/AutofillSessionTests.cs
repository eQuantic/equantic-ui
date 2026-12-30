using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a platform's autofill is told of a screen, and what it fills (#1762), driven as the Android shell drives it: the
/// fields when it asks for them, a poll after each frame, and the values the person chose.
/// </summary>
public class AutofillSessionTests
{
    private sealed class SignIn : Primitives.StatefulComponent
    {
        public string User = "";
        public string Password = "";
        public string Notes = "";
        public bool Sent;
        public Autofill Asked = Autofill.CurrentPassword;

        public bool Waiting;
        public bool Prompted;
        public float Top;

        public void Send() => SetState(() => Sent = true);

        public void Wait(bool waiting) => SetState(() => Waiting = waiting);

        public void Prompt(bool prompted) => SetState(() => Prompted = prompted);

        public void Push(float top) => SetState(() => Top = top);

        public void Rewrite(string user) => SetState(() => User = user);

        public void Ask(Autofill autofill) => SetState(() => Asked = autofill);

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2, padding: new EdgeInsets(0, Top, 0, 0)) { Width = SizeValue.Fill };
            if (Sent)
            {
                column.Add(new Text("Welcome", TypeRole.BodyL, context.Theme.TextPrimary));
                return column;
            }

            column.Add(new TextEntry(User, v => SetState(() => User = v), "User", disabled: Waiting,
                autofill: Autofill.Username));
            column.Add(new TextEntry(Password, v => SetState(() => Password = v), placeholder: "Password", disabled: Waiting,
                obscure: true,
                autofill: Asked));
            column.Add(new TextEntry(Notes, v => SetState(() => Notes = v), "Notes"));
            column.Add(new TextEntry("", _ => { }, "Somebody else's", kind: TextEntryKind.Email, autofill: Autofill.None));
            column.Add(new TextEntry("k@l", _ => { }, "Locked", disabled: true, autofill: Autofill.Email));
            column.Add(new TextEntry("fixed", null, "Read only", disabled: Waiting, autofill: Autofill.Name));
            if (Prompted)
                column.Add(new Overlay(new TextEntry("", _ => { }, "In the dialog", autofill: Autofill.Email), modal: true, open: true));
            return column;
        }
    }

    private float _time;

    private (PhotonHost Host, SignIn Form, AutofillSession Session) Open()
    {
        var form = new SignIn();
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 600);
        host.RenderFrame(new DisplayListBuilder());
        return (host, form, new AutofillSession(host));
    }

    private RealizeResult Frame(PhotonHost host) => host.RenderFrame(new DisplayListBuilder(), _time += 16);

    private void Tap(PhotonHost host, int field)
    {
        var at = host.LastFrame!.TextRegions[field].Bounds.Center;
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y, PointerKind.Touch);
        Frame(host);
    }

    /// <summary>Every field that asks, the one being edited or not: a service that sees the name and the password fills
    /// both at one touch. One that asks for nothing, and one that takes no input, are nobody's to fill.</summary>
    [Fact]
    public void ThePlatformIsToldOfEveryFieldThatAsks()
    {
        var (host, _, session) = Open();
        Tap(host, 1);

        var fields = session.Fields();

        fields.Select(f => (f.Autofill, f.Name, f.Text, f.Obscure, f.Editing)).Should().Equal(
            (Autofill.Username, "User", "", false, false),
            (Autofill.CurrentPassword, "Password", "", true, true),
            (Autofill.Name, "Read only", "fixed", false, false));
        fields.Select(f => f.Id).Should().OnlyHaveUniqueItems();
        fields.Should().OnlyContain(f => f.Bounds.Width > 100 && f.Bounds.Height > 10);
        fields[1].Bounds.Top.Should().BeGreaterThan(fields[0].Bounds.Top);
    }

    /// <summary>The field an app writes is named by the title over it, which its entry does not hold: the platform is told the
    /// name a screen reader says, a form's field and one the app names itself included.</summary>
    [Fact]
    public void AFieldIsNamedAsAScreenReaderNamesIt()
    {
        var address = new FormController();
        address.Add("city");
        var form = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        form.Add(new TextInput("", _ => { }, "User", autofill: Autofill.Username));
        form.Add(new TextInput("", _ => { }, "Password", obscure: true, semanticLabel: "Your password", autofill: Autofill.CurrentPassword));
        form.Add(new FormInput(address, "city", "City", autofill: Autofill.City));
        form.Add(new TextInput("", _ => { }, placeholder: "Postal code", autofill: Autofill.PostalCode));
        form.Add(new TextInput("", _ => { }, autofill: Autofill.Country));
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 600);
        host.RenderFrame(new DisplayListBuilder());

        new AutofillSession(host).Fields().Select(f => (f.Autofill, f.Name)).Should().Equal(
            (Autofill.Username, "User"), (Autofill.CurrentPassword, "Your password"), (Autofill.City, "City"),
            (Autofill.PostalCode, "Postal code"), (Autofill.Country, null));
    }

    [Fact]
    public void TheCaret_EntersAField_AndLeavesIt_EachSaidOnce()
    {
        var (host, _, session) = Open();
        session.Poll().IsNone.Should().BeTrue("nothing is being edited");
        default(AutofillChange).IsNone.Should().BeTrue("a change nobody wrote tells nothing");

        Tap(host, 0);
        var first = session.Poll();
        first.Left.Should().BeNull();
        first.Entered!.Value.Autofill.Should().Be(Autofill.Username);
        session.Poll().IsNone.Should().BeTrue("the platform has heard");

        Tap(host, 1);
        var second = session.Poll();
        second.Left.Should().Be(first.Entered.Value.Id);
        second.Entered!.Value.Autofill.Should().Be(Autofill.CurrentPassword);

        // A field that asks for nothing takes the caret: the one before it is left, and none is entered.
        Tap(host, 2);
        var third = session.Poll();
        third.Left.Should().Be(second.Entered.Value.Id);
        third.Entered.Should().BeNull();
    }

    [Fact]
    public void AFieldThatAsksForSomethingElse_IsLeftAndEnteredAgain()
    {
        var (host, form, session) = Open();
        Tap(host, 1);
        var id = session.Poll().Entered!.Value.Id;

        form.Ask(Autofill.NewPassword);
        Frame(host);

        var change = session.Poll();
        change.Left.Should().Be(id);
        change.Entered!.Value.Should().Match<AutofillField>(f => f.Id == id && f.Autofill == Autofill.NewPassword);
    }

    /// <summary>The name and the password at once, with the caret in one of them: each handler runs once, and the field
    /// being edited takes it as an edit, with its caret after the text.</summary>
    [Fact]
    public void WhatThePersonChose_FillsEveryField()
    {
        var (host, form, session) = Open();
        Tap(host, 0);
        session.Poll();
        var fields = session.Fields();

        session.Fill(fields[0].Id, "ada").Should().BeTrue();
        session.Fill(fields[1].Id, "two\nlines").Should().BeTrue();
        Frame(host);

        form.User.Should().Be("ada");
        form.Password.Should().Be("two lines", "a line break is a space in a single line, as a paste makes it");
        host.EditingValue.Should().Be(TextEditingValue.Collapsed("ada", 3));
        session.Fields().Take(2).Select(f => f.Text).Should().Equal("ada", "two lines");
    }

    [Fact]
    public void AFieldThatCannotBeFilled_IsLeftAlone()
    {
        var (host, form, session) = Open();
        var fields = session.Fields();
        // A field with no handler is read only: the platform reads it, and what it would write is refused.
        session.Fill(fields[2].Id, "other").Should().BeFalse();

        var notes = host.LastFrame!.FocusStops.Single(s => s.Entry?.Label == "Notes").Id;
        session.Fill(notes, "other").Should().BeFalse("it asked for nothing");
        session.Fill(-7, "other").Should().BeFalse("no field has that id");
        form.Notes.Should().BeEmpty();
    }

    /// <summary>A read-only field is reached by the keyboard and holds what it holds: it is offered nothing, by the service
    /// and by the keyboard, and a form that has one is still on the screen.</summary>
    [Fact]
    public void AReadOnlyField_IsOfferedNothing()
    {
        var changes = 0;
        var form = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        form.Add(new TextEntry("ada", _ => changes++, readOnly: true, autofill: Autofill.Username));
        form.Add(new TextEntry("", _ => { }, obscure: true, autofill: Autofill.CurrentPassword));
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 600);
        Frame(host);
        var session = new AutofillSession(host);
        var (username, password) = (host.LastFrame!.FocusStops[0].Id, host.LastFrame.FocusStops[1].Id);

        session.Fields().Select(f => f.Id).Should().Equal(password);
        session.Fill(username, "other").Should().BeFalse();
        host.KeyDown("Tab");
        host.FocusedId.Should().Be(username);
        Frame(host);
        session.Fill(username, "other").Should().BeFalse("with the caret in it too");
        session.Poll().Entered.Should().BeNull();
        var keyboard = new TextInputSession(host);
        keyboard.Poll();
        keyboard.Autofill.Should().Be(Autofill.None);
        changes.Should().Be(0);
    }

    /// <summary>What a service saved with the line ends of another system is put in as a paste of it is: a line feed each, in
    /// a field of several lines, whether or not the caret is in it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnAddressOfSeveralLines_KeepsThem(bool edited)
    {
        var street = "";
        var form = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        form.Add(new TextEntry("", text => street = text, lines: 3, autofill: Autofill.StreetAddress));
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 600);
        Frame(host);
        var id = host.LastFrame!.FocusStops.Single().Id;
        if (edited) host.KeyDown("Tab");
        Frame(host);

        new AutofillSession(host).Fill(id, "1 Main St\r\nApt 2").Should().BeTrue();

        street.Should().Be("1 Main St\nApt 2");
    }

    /// <summary>The service keeps a copy of every field it was told of, which is what it saves: it hears each change, once,
    /// and nothing before it asked for the fields.</summary>
    [Fact]
    public void AFieldThatChanged_IsTold_OnlyAfterThePlatformAsked()
    {
        var (host, form, session) = Open();
        form.Rewrite("before");
        Frame(host);
        session.Poll().Changed.Should().BeEmpty("the platform was told of no field yet");

        session.Fields();
        form.Rewrite("after");
        Frame(host);

        session.Poll().Changed.Select(f => f.Text).Should().Equal("after");
        session.Poll().IsNone.Should().BeTrue();
    }

    [Fact]
    public void AFormThatLeavesTheScreen_IsFinished_Once()
    {
        var (host, form, session) = Open();
        Tap(host, 1);
        var id = session.Poll().Entered!.Value.Id;
        session.Fields();

        form.Send();
        Frame(host);

        var change = session.Poll();
        change.Finished.Should().BeTrue();
        change.Left.Should().Be(id);
        session.Poll().IsNone.Should().BeTrue("the form is over");
    }

    /// <summary>The keyboard described what it opened for, so a field that asks for something else now starts it over.</summary>
    [Fact]
    public void AFieldThatAsksForSomethingElse_StartsTheKeyboardOver()
    {
        var (host, form, _) = Open();
        var keyboard = new TextInputSession(host);
        Tap(host, 1);
        keyboard.Poll().Should().Be(TextInputChange.Began);

        form.Ask(Autofill.NewPassword);
        Frame(host);

        keyboard.Poll().Should().Be(TextInputChange.Retargeted);
        keyboard.Autofill.Should().Be(Autofill.NewPassword);
    }

    /// <summary>A form is disabled while it is sent, and comes back when the password is refused: committed there, the
    /// service would offer to save a password nobody accepted.</summary>
    [Fact]
    public void AFormDisabledWhileItIsSent_IsNotFinished()
    {
        var (host, form, session) = Open();
        Tap(host, 1);
        var id = session.Poll().Entered!.Value.Id;
        session.Fields();

        form.Wait(true);
        Frame(host);
        var waiting = session.Poll();
        waiting.Left.Should().Be(id, "nobody types in it now");
        waiting.Finished.Should().BeFalse("its fields are on the screen");

        form.Wait(false);
        form.Rewrite("again");
        Frame(host);
        session.Poll().Changed.Select(f => f.Text).Should().Equal(["again"], "the platform still knows the form");

        form.Send();
        Frame(host);
        session.Poll().Finished.Should().BeTrue();
    }

    /// <summary>What a dialog covers cannot be reached, so it is not told of nor filled, and the form it is in is not over.</summary>
    [Fact]
    public void AFieldUnderAnOpenDialog_IsNotFilled_AndItsFormIsNotFinished()
    {
        var (host, form, session) = Open();
        var covered = session.Fields()[0].Id;

        form.Prompt(true);
        Frame(host);

        session.Poll().Finished.Should().BeFalse("the form is behind the dialog");
        session.Fields().Select(f => f.Name).Should().Equal("In the dialog");
        session.Fill(covered, "ada").Should().BeFalse();
        form.User.Should().BeEmpty();

        form.Prompt(false);
        Frame(host);
        session.Poll().Finished.Should().BeTrue("the dialog's own form is over");
        session.Fields().Should().Contain(f => f.Id == covered, "the page's can be reached again");
        session.Fill(covered, "ada").Should().BeTrue();
    }

    /// <summary>The offer is drawn beside the bounds the platform was told: a field that moved is entered again where it came
    /// to rest, once, and not at each step of the way.</summary>
    [Fact]
    public void AFieldThatMoved_IsEnteredAgain_WhereItCameToRest()
    {
        var (host, form, session) = Open();
        Tap(host, 0);
        var first = session.Poll().Entered!.Value;

        foreach (var top in new[] { 20f, 40f })
        {
            form.Push(top);
            Frame(host);
            session.Poll().IsNone.Should().BeTrue("it is still moving");
        }

        session.Moving.Should().BeTrue("a shell with nothing more to draw asks again");
        var rested = session.Poll();
        rested.Left.Should().Be(first.Id);
        rested.Entered!.Value.Id.Should().Be(first.Id);
        rested.Entered.Value.Bounds.Top.Should().Be(first.Bounds.Top + 40);
        session.Moving.Should().BeFalse();
        session.Poll().IsNone.Should().BeTrue();
    }

    /// <summary>A keyboard may correct a word and send the form in one turn, and the next frame has no field to read: a
    /// shell asks before it submits.</summary>
    [Fact]
    public void AnEdit_IsOwedBeforeTheFrameThatDrawsIt()
    {
        var (host, _, session) = Open();
        Tap(host, 0);
        session.Poll();
        session.Fields();

        host.TextInput("ada");

        session.Poll().Changed.Select(f => f.Text).Should().Equal("ada");
    }

    [Fact]
    public void AFormThePlatformNeverHeardOf_IsNotFinished()
    {
        var (host, form, session) = Open();

        form.Send();
        Frame(host);

        session.Poll().Finished.Should().BeFalse();
    }

    // ---- the names Android knows them by -----------------------------------------------------------

    /// <summary>Derived from the enum, never listed: every autofill but none has a hint, and no two are asked for in the
    /// same words.</summary>
    [Fact]
    public void EveryAutofill_HasAHintOfItsOwn_OnAndroid()
    {
        NativeAutofill.AndroidHints(Autofill.None).Should().BeEmpty();
        var asked = Enum.GetValues<Autofill>().Where(a => a != Autofill.None).ToList();
        foreach (var autofill in asked) NativeAutofill.AndroidHints(autofill).Should().NotBeEmpty("{0} asks for something", autofill);
        asked.Select(a => string.Join('|', NativeAutofill.AndroidHints(a))).Should().OnlyHaveUniqueItems();
    }
}
