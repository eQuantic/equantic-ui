using System.Net;
using System.Net.Sockets;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The form model — no pixels, which is the whole point. A form is mostly arithmetic about state
/// (has this been left yet, does this differ from what we opened with, may this submit), and
/// arithmetic wired into a widget can only be tested by clicking.
/// <para>
/// The behaviours pinned here are the ones users complain about when a framework gets them wrong:
/// a form that shouts before you have typed, a form whose button silently does nothing, and a form
/// that submits twice because the button was pressed twice.
/// </para>
/// </summary>
public class FormModelTests
{
    private static FormController SignUp()
    {
        var form = new FormController();
        form.Add("email", rules: [Rules.Required(), Rules.Email()]);
        var password = form.Add("password", rules: [Rules.Required(), Rules.MinLength(8)]);
        form.Add("confirm", rules: [Rules.Required(), Rules.Matches(password)]);
        return form;
    }

    // ---- what a field says, and when ------------------------------------------------------------

    /// <summary>
    /// The rule every good form follows and few state: an error is COMPUTED immediately and SHOWN
    /// only once the user has left the field. A form that says "required" into an empty box the
    /// moment it opens is shouting at somebody who has not done anything wrong yet.
    /// </summary>
    [Fact]
    public void AFieldDoesNotShoutBeforeItHasBeenLeft()
    {
        var form = SignUp();
        var email = form.Field("email")!;

        email.Error.Should().NotBeNull("an empty required field is invalid from the start");
        email.VisibleError.Should().BeNull("...and says nothing about it yet");

        email.Touch();

        email.VisibleError.Should().Be("This field is required.");
    }

    /// <summary>Once touched, it corrects itself live — the other half of the same rule. Waiting
    /// for a second blur to admit the value is now fine is how a form feels stuck.</summary>
    [Fact]
    public void OnceTouchedItFollowsEveryKeystroke()
    {
        var form = SignUp();
        form.Touch("email");
        form.Set("email", "ana@");

        form.Field("email")!.VisibleError.Should().Be("Enter a valid email address.");

        form.Set("email", "ana@equantic.tech");

        form.Field("email")!.VisibleError.Should().BeNull("the value is valid now, so the error is gone");
    }

    /// <summary>
    /// Touched and dirty are different questions. Tabbing through a field touches it without
    /// changing anything... a form that called that dirty would prompt "discard changes?" at
    /// somebody who changed nothing.
    /// </summary>
    [Fact]
    public void TouchedIsNotDirty()
    {
        var form = new FormController();
        var name = form.Add("name", "Ana");

        name.Touch();

        name.Touched.Should().BeTrue();
        name.Dirty.Should().BeFalse("the value is what it opened with");
        form.Dirty.Should().BeFalse();

        name.Set("Ana Beatriz");
        form.Dirty.Should().BeTrue();

        name.Set("Ana");
        form.Dirty.Should().BeFalse("typing back to the original is not a change");
    }

    // ---- the rules -------------------------------------------------------------------------------

    /// <summary>
    /// Every rule but Required passes on an EMPTY value, because an optional field left blank is
    /// absent, not badly formatted. "Enter a valid email" under an empty optional box is the most
    /// common false alarm in form validation.
    /// </summary>
    [Fact]
    public void AnOptionalFieldIsNotBadlyFormattedWhenItIsEmpty()
    {
        var form = new FormController();
        var website = form.Add("website", rules: [Rules.Email(), Rules.MinLength(5), Rules.Range(1, 10)]);

        website.Touch();

        website.VisibleError.Should().BeNull("blank and optional is a complete answer");
    }

    [Theory]
    [InlineData("ana@equantic.tech", true)]
    [InlineData("ana.b@sub.equantic.tech", true)]
    [InlineData("ana@equantic", false)]      // no dot in the domain
    [InlineData("ana@@equantic.tech", false)] // two @
    [InlineData("@equantic.tech", false)]     // nothing before the @
    [InlineData("ana@equantic.", false)]      // nothing after the dot
    [InlineData("an a@equantic.tech", false)] // a space in the local part
    public void TheEmailRuleAcceptsWhatAProviderWouldIssue(string value, bool valid)
    {
        var form = new FormController();
        var email = form.Add("email", rules: [Rules.Email()]);

        email.Set(value);

        (email.Error is null).Should().Be(valid);
    }

    /// <summary>
    /// The range rule reads the value as <c>double.TryParse</c> reads it under
    /// <c>NumberStyles.Any</c>, and so does its twin (#376): a number with a unit after it is not a
    /// number. The web read it through <c>parseFloat</c>, which took "42kg" as 42 and passed it.
    /// Cross-pinned with forms.spec.ts, which runs the same literals through the emitted rule.
    /// </summary>
    [Theory]
    [InlineData("42", true)]
    [InlineData("7", false)]
    [InlineData("not a number", false)]
    [InlineData("42kg", false)]
    [InlineData("4.2e1", true)]
    [InlineData("(42)", false)]  // Any reads parentheses as a sign: -42
    [InlineData("", true)]
    public void TheRangeRuleReadsANumberAsDotNetDoes(string value, bool valid)
    {
        var form = new FormController();
        var age = form.Add("age", rules: [Rules.Range(18, 120)]);

        age.Set(value);

        (age.Error is null).Should().Be(valid);
    }

    /// <summary>A cross-field rule reads the OTHER field at validation time, so it is always
    /// judged against what is on screen — not against what was there when the form was built.</summary>
    [Fact]
    public void MatchesReadsTheOtherFieldWhenItRuns()
    {
        var form = SignUp();
        form.Set("password", "correcthorse");
        form.Set("confirm", "correcthorse");
        form.Field("confirm")!.Error.Should().BeNull();

        form.Set("password", "correcthorsebattery");

        form.Field("confirm")!.Error.Should().Be("The two values do not match.",
            "the confirmation is judged against the password as it is NOW");
    }

    // ---- submitting ------------------------------------------------------------------------------

    /// <summary>
    /// The complaint every validated form earns: you press the button and nothing happens, because
    /// the thing that is wrong is a field you never visited. Submitting reveals every error.
    /// </summary>
    [Fact]
    public async Task AnInvalidSubmitRevealsWhatIsWrongInsteadOfDoingNothing()
    {
        var form = SignUp();
        form.Set("email", "ana@equantic.tech");
        var ran = false;

        var ok = await form.SubmitAsync(() => { ran = true; return Task.CompletedTask; });

        ok.Should().BeFalse();
        ran.Should().BeFalse("the handler never sees an invalid form");
        form.Field("password")!.VisibleError.Should().Be("This field is required.",
            "a field the user never visited now says what is wrong with it");
    }

    /// <summary>The double click that charges a card twice. The second call is refused while the
    /// first is in flight, by the controller, so no caller has to remember.</summary>
    [Fact]
    public async Task ASecondSubmitIsRefusedWhileTheFirstIsInFlight()
    {
        var form = Filled();
        var gate = new TaskCompletionSource();
        var runs = 0;

        var first = form.SubmitAsync(async () => { runs++; await gate.Task; });
        var second = await form.SubmitAsync(() => { runs++; return Task.CompletedTask; });

        second.Should().BeFalse("one submit at a time");
        form.Submitting.Should().BeTrue();

        gate.SetResult();
        (await first).Should().BeTrue();
        runs.Should().Be(1);
        form.Submitting.Should().BeFalse("the flag clears even though the first submit is what cleared it");
    }

    /// <summary>A network that fails is a thing forms do, not a crash. The throw becomes state the
    /// form can draw.</summary>
    [Fact]
    public async Task AThrowingSubmitBecomesFormState()
    {
        var form = Filled();

        var ok = await form.SubmitAsync(() => throw new InvalidOperationException("Service unavailable"));

        ok.Should().BeFalse();
        form.SubmitError.Should().Be("Service unavailable");
        form.Submitting.Should().BeFalse("the finally runs on the failing path too");
    }

    /// <summary>
    /// A cancelled submit is no failure of the form: it showed .NET's own sentence under the fields, "The operation was
    /// canceled.", in a page the person had just left or stopped (#3025). Each way a wait says it was cancelled, the bare
    /// exception of a hand included.
    /// </summary>
    [Theory]
    [InlineData("a token that throws")]
    [InlineData("a wait its token ends")]
    [InlineData("a request its token ends")]
    [InlineData("an exception with no token")]
    public async Task ACancelledSubmitSaysNothing(string way)
    {
        var form = Filled();
        using var stop = new CancellationTokenSource();
        using var server = new SilentServer();
        using var http = new HttpClient();
        var changes = 0;
        form.Changed += () => changes++;

        var submit = form.SubmitAsync(way switch
        {
            "a token that throws" => async () => { await stop.CancelAsync(); stop.Token.ThrowIfCancellationRequested(); },
            "a wait its token ends" => () => Task.Delay(Timeout.Infinite, stop.Token),
            "a request its token ends" => () => http.GetAsync(server.Address, stop.Token),
            _ => () => throw new OperationCanceledException(),
        });
        await stop.CancelAsync();

        (await submit).Should().BeFalse();
        form.SubmitError.Should().BeNull();
        form.Submitting.Should().BeFalse();
        changes.Should().Be(3, "the errors revealed, the submit begun and the submit ended");
    }

    /// <summary>
    /// A request that gave up on its own left the person waiting, so the form says so. .NET throws a cancellation for it as
    /// well, and of a token that WAS cancelled, the client's own: the <see cref="TimeoutException"/> inside is what tells it.
    /// </summary>
    [Fact]
    public async Task ASubmitThatGaveUpWaitingSaysSo()
    {
        var form = Filled();
        using var server = new SilentServer();
        using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(100) };
        Exception? thrown = null;

        var ok = await form.SubmitAsync(async () =>
        {
            try { await http.GetAsync(server.Address); }
            catch (Exception error) { thrown = error; throw; }
        });

        ok.Should().BeFalse();
        thrown.Should().BeOfType<TaskCanceledException>().Which.CancellationToken.IsCancellationRequested.Should().BeTrue(
            "so whether the exception's token was cancelled tells nothing");
        form.SubmitError.Should().Be(thrown!.Message).And.Contain("Timeout");
    }

    /// <summary>A server that takes the connection and never answers.</summary>
    private sealed class SilentServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        public SilentServer() => _listener.Start();

        public Uri Address => new($"http://{_listener.LocalEndpoint}/");

        public void Dispose() => _listener.Stop();
    }

    /// <summary>
    /// The server is the only validator that counts, and this is how its verdict lands back on the
    /// form the user is looking at: on the FIELD it belongs to, visible immediately, because by
    /// then the user has already submitted.
    /// </summary>
    [Fact]
    public void TheServersVerdictLandsOnTheFieldItBelongsTo()
    {
        var form = Filled();

        form.ApplyServerErrors([new FieldError("email", "That address is already registered.")]);

        form.Field("email")!.VisibleError.Should().Be("That address is already registered.");
        form.Valid.Should().BeFalse();
    }

    /// <summary>
    /// A Server Action refused by its arguments' DataAnnotations throws its verdict (#1984), and the
    /// submit puts it on the fields with no code of the page's: the message on the field its path
    /// names, a path no field is named by in <see cref="FormController.SubmitError"/>, and false.
    /// </summary>
    [Fact]
    public async Task AServerRefusal_LandsOnTheFieldsItNames_AndWhatNamesNoFieldOnTheForm()
    {
        var form = Filled();

        var ok = await form.SubmitAsync(() => throw new ServerValidationException("One or more validation errors occurred.",
            [new FieldError("email", "That address is already registered."), new FieldError("", "The plan is full.")]));

        ok.Should().BeFalse();
        form.Field("email")!.VisibleError.Should().Be("That address is already registered.");
        form.SubmitError.Should().Be("The plan is full.", "a verdict about no field of the form is still the server's answer");
        form.Submitting.Should().BeFalse();
    }

    /// <summary>A refusal that carries no error, which an app's own code or a server other than the SDK's can throw,
    /// still says why the form did not submit: its message is the form's error.</summary>
    [Fact]
    public async Task ARefusalWithNoError_PutsItsMessageOnTheForm()
    {
        var form = Filled();

        var ok = await form.SubmitAsync(() => throw new ServerValidationException("The registrations are closed.", []));

        ok.Should().BeFalse();
        form.SubmitError.Should().Be("The registrations are closed.", "a refusal that names nothing is still a reason");
    }

    /// <summary>A server error whose path names no field reaches <see cref="FormController.SubmitError"/>
    /// when the page applies the verdict by hand too: it was dropped, and the form refused to submit
    /// without saying why (#1984).</summary>
    [Fact]
    public void AServerVerdictForNoField_ReachesTheFormsError_AfterTheFormsOwn()
    {
        var form = Filled();

        form.ApplyServerErrors([new FieldError("Address.PostalCode", "Too short.")]);
        form.SubmitError.Should().Be("Too short.", "an error no field owns is still the server's answer");

        form.ApplyServerErrors([new FieldError("Address.PostalCode", "Too short.")], "Check the address.");
        form.SubmitError.Should().Be("Check the address. Too short.");
    }

    /// <summary>A field the form is not asking is not drawn: the server's error about it is the form's,
    /// where it can be read.</summary>
    [Fact]
    public void AServerVerdictForAFieldNotAsked_ReachesTheFormsError()
    {
        var form = Filled();
        form.Add("phone", relevantWhen: () => false);

        form.ApplyServerErrors([new FieldError("phone", "We cannot call that number.")]);

        form.SubmitError.Should().Be("We cannot call that number.");
        form.Field("phone")!.Error.Should().BeNull();
    }

    /// <summary>What a successful save does to a form the user stays on: the values become the new
    /// baseline, so nothing is dirty and nothing is shouting.</summary>
    [Fact]
    public void AcceptingMakesTheCurrentValuesTheBaseline()
    {
        var form = Filled();
        form.Dirty.Should().BeTrue();

        form.Accept();

        form.Dirty.Should().BeFalse();
        form.Fields.Should().OnlyContain(field => !field.Touched);
    }

    /// <summary>One subscription, every change — what a component wires to its own SetState.</summary>
    [Fact]
    public void EveryMutationAnnouncesItself()
    {
        var form = SignUp();
        var beats = 0;
        form.Changed += () => beats++;

        form.Set("email", "a");
        form.Touch("email");
        form.Validate();
        form.Reset();

        beats.Should().Be(4);
    }

    /// <summary>
    /// A rule that only applies under a condition — the ordinary shape of a real form. The invoice
    /// needs a tax number ONLY for a company, and while "personal" is selected the same empty box
    /// is not a problem to be fixed.
    /// </summary>
    [Fact]
    public void AConditionalRuleIsNotAskingWhileItsConditionIsFalse()
    {
        var form = new FormController();
        var kind = form.Add("kind", "personal");
        form.Add("taxNumber", rules: [Rules.When(() => kind.Value == "company", Rules.Required())]);

        form.Valid.Should().BeTrue("a personal invoice is not missing a tax number");

        form.Set("kind", "company");

        form.Valid.Should().BeFalse("the same empty box is now the one thing missing");
        form.Field("taxNumber")!.Error.Should().Be("This field is required.");
    }

    /// <summary>
    /// The other half: a field that is not being ASKED at all. Its rules do not run, it cannot hold
    /// the form invalid, and what it already said stops being said — a red box under a question
    /// that is no longer on screen is the worst of both.
    /// </summary>
    [Fact]
    public void AnIrrelevantFieldHoldsNoErrorAndBlocksNothing()
    {
        var form = new FormController();
        var contact = form.Add("contact", "phone");
        form.Add("phone", relevantWhen: () => contact.Value == "phone",
            rules: [Rules.Required(), Rules.MinLength(9)]);

        form.Set("phone", "123");
        form.Touch("phone");
        form.Field("phone")!.VisibleError.Should().Be("Use at least 9 characters.");
        form.Valid.Should().BeFalse();

        form.Set("contact", "email");   // the question goes away

        form.Field("phone")!.Relevant.Should().BeFalse();
        form.Field("phone")!.Error.Should().BeNull();
        form.Field("phone")!.VisibleError.Should().BeNull();
        form.Valid.Should().BeTrue();
    }

    /// <summary>What was typed survives the question going away and coming back. Losing it is the
    /// kind of small betrayal that makes people distrust a form.</summary>
    [Fact]
    public void AFieldThatComesBackStillHasWhatWasTypedInIt()
    {
        var form = new FormController();
        var contact = form.Add("contact", "phone");
        form.Add("phone", relevantWhen: () => contact.Value == "phone", rules: [Rules.Required()]);
        form.Set("phone", "+351 912 345 678");

        form.Set("contact", "email");
        form.Set("contact", "phone");

        form.Field("phone")!.Value.Should().Be("+351 912 345 678");
        form.Field("phone")!.Relevant.Should().BeTrue();
    }

    /// <summary>
    /// A condition that reads state the form does not own — a checkbox held by the page. Nothing
    /// inside the form changed, so nothing revalidated on its own... which is exactly what
    /// <see cref="FormController.Revalidate"/> is for.
    /// </summary>
    [Fact]
    public void AConditionOutsideTheFormIsAnnouncedByTheOwner()
    {
        var shipElsewhere = false;
        var form = new FormController();
        form.Add("address", rules: [Rules.When(() => shipElsewhere, Rules.Required())]);
        var beats = 0;
        form.Changed += () => beats++;

        form.Valid.Should().BeTrue();

        shipElsewhere = true;
        form.Revalidate();

        form.Valid.Should().BeFalse();
        beats.Should().Be(1, "the page told the form, and the form told the screen");
    }

    private static FormController Filled()
    {
        var form = SignUp();
        form.Set("email", "ana@equantic.tech");
        form.Set("password", "correcthorse");
        form.Set("confirm", "correcthorse");
        return form;
    }
}
