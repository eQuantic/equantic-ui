using System.Buffers.Text;
using System.Diagnostics;
using System.Text;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

#pragma warning disable CA1416

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The platform's Web Authentication API, called for real (#1020): the system has it, options that are not the
/// relying party's JSON and a token already cancelled ask nothing of the person, and a cancelled token answers the
/// caller even when the system never ends its call. With a person at the screen, a ceremony the system opened its
/// prompt for ends as a cancellation when the token is cancelled, which also proves the API took every structure as
/// written (a structure it could not read is refused before any prompt opens), and the system then ends its call.
/// </summary>
public class WindowsPasskeysTests(ITestOutputHelper output)
{
    private static string B64(string text) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(text));

    private static readonly string Creation = $$"""
        {
          "challenge": "{{B64("a challenge of the test")}}",
          "rp": { "id": "example.com", "name": "Example" },
          "user": { "id": "{{B64("user-7")}}", "name": "ada@example.com", "displayName": "Ada" },
          "pubKeyCredParams": [ { "type": "public-key", "alg": -7 }, { "type": "public-key", "alg": -257 } ],
          "timeout": 60000,
          "excludeCredentials": [ { "type": "public-key", "id": "{{B64("an old credential")}}", "transports": ["internal"] } ],
          "authenticatorSelection": { "residentKey": "required", "userVerification": "required" },
          "attestation": "none"
        }
        """;

    private static readonly string Request = $$"""
        {
          "challenge": "{{B64("a challenge of the test")}}",
          "rpId": "example.com",
          "timeout": 60000,
          "allowCredentials": [ { "type": "public-key", "id": "{{B64("a credential")}}", "transports": ["internal", "usb"] } ],
          "userVerification": "preferred"
        }
        """;

    [WindowsFact]
    public void TheSystemHasTheApi()
    {
        WindowsPasskeys.ApiVersion.Should().BeGreaterThan(0u);
        new WindowsPasskeys().IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void ThePromptsOwner_IsTheAppsWindow_ElseTheWindowInFront_NeverTheDesktop()
    {
        IntPtr front = 0x10, ours = 0x20, shell = 0x30, desktop = 0x40;

        WindowsPasskeys.OwnerOf(front, frontIsOurs: true, ours, shell, desktop).Should().Be(front);
        WindowsPasskeys.OwnerOf(front, frontIsOurs: false, ours, shell, desktop).Should().Be(ours);
        // A process with no window of its own, as this test's: the API refuses a ceremony with no owner as Failed.
        WindowsPasskeys.OwnerOf(front, frontIsOurs: false, IntPtr.Zero, shell, desktop).Should().Be(front);
        // Over the desktop or the shell's window the API ignores the cancellation and its prompt stays on the screen.
        WindowsPasskeys.OwnerOf(shell, frontIsOurs: false, IntPtr.Zero, shell, desktop).Should().Be(IntPtr.Zero);
        WindowsPasskeys.OwnerOf(desktop, frontIsOurs: false, IntPtr.Zero, shell, desktop).Should().Be(IntPtr.Zero);
        WindowsPasskeys.OwnerOf(IntPtr.Zero, frontIsOurs: false, IntPtr.Zero, shell, desktop).Should().Be(IntPtr.Zero);
    }

    [WindowsFact]
    public async Task OptionsThatAreNotTheRelyingPartysJson_FailWithoutAPrompt()
    {
        var passkeys = new WindowsPasskeys(() => IntPtr.Zero);

        (await passkeys.CreateAsync("{}")).Should().Be(new PasskeyResult(PasskeyOutcome.Failed, null));
        (await passkeys.AuthenticateAsync("""{ "challenge": "Yw" }""")).Outcome.Should().Be(PasskeyOutcome.Failed);
    }

    /// <summary>
    /// A relying party that lists more algorithms than a thread's stack holds: the list is the server's JSON, so its
    /// length is not this app's to trust. The ceremony reaches the API, which refuses a ceremony with no owner before
    /// it prompts, and the app is still running to hear it.
    /// </summary>
    [WindowsFact]
    public async Task ALongListOfAlgorithms_ReachesTheApi_WithoutOverflowingTheStack()
    {
        var parameters = string.Join(",", Enumerable.Repeat("""{ "type": "public-key", "alg": -7 }""", 200_000));
        var options = $$"""
            { "challenge": "{{B64("c")}}", "rp": { "id": "example.com" }, "user": { "id": "{{B64("u")}}" },
              "pubKeyCredParams": [ {{parameters}} ] }
            """;

        (await new WindowsPasskeys(() => IntPtr.Zero).CreateAsync(options)).Outcome.Should().Be(PasskeyOutcome.Failed);
    }

    [WindowsFact]
    public async Task ATokenAlreadyCancelled_EndsTheCeremonyBeforeItStarts()
    {
        var passkeys = new WindowsPasskeys(() => IntPtr.Zero);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        (await passkeys.CreateAsync(Creation, cancelled.Token)).Outcome.Should().Be(PasskeyOutcome.Cancelled);
        (await passkeys.AuthenticateAsync(Request, cancelled.Token)).Outcome.Should().Be(PasskeyOutcome.Cancelled);
    }

    [PersonAtWindowsFact]
    public async Task ACreationTheSystemPrompted_IsCancelledThroughTheToken() =>
        await CancelledAfterThePrompt(passkeys => token => passkeys.CreateAsync(Creation, token));

    [PersonAtWindowsFact]
    public async Task ARequestTheSystemPrompted_IsCancelledThroughTheToken() =>
        await CancelledAfterThePrompt(passkeys => token => passkeys.AuthenticateAsync(Request, token));

    /// <summary>
    /// The whole round trip, answered by a person: a passkey created for a relying party under the reserved
    /// <c>.test</c> domain, then a sign-in with it, and the signature checked with the public key the creation
    /// returned, as a relying party checks it. It leaves the passkey in Windows Hello, where Settings, Accounts,
    /// Passkeys removes it.
    /// </summary>
    [PersonAtWindowsFact]
    public async Task APasskey_IsCreatedAndSignsTheRelyingPartysChallenge()
    {
        var passkeys = new WindowsPasskeys();
        var user = RandomBytes(16);
        var created = await passkeys.CreateAsync($$"""
            {
              "challenge": "{{Base64Url.EncodeToString(RandomBytes(32))}}",
              "rp": { "id": "equantic.test", "name": "eQuantic test" },
              "user": { "id": "{{Base64Url.EncodeToString(user)}}", "name": "person@equantic.test", "displayName": "A person" },
              "pubKeyCredParams": [ { "type": "public-key", "alg": -7 }, { "type": "public-key", "alg": -257 } ],
              "authenticatorSelection": { "residentKey": "required", "userVerification": "required" }
            }
            """);
        output.WriteLine(created.Credential ?? created.Outcome.ToString());
        created.Outcome.Should().Be(PasskeyOutcome.Succeeded);
        using var registration = System.Text.Json.JsonDocument.Parse(created.Credential!);
        var id = registration.RootElement.GetProperty("id").GetString()!;
        var key = CoseKey.FromAuthenticatorData(
            Base64Url.DecodeFromChars(registration.RootElement.GetProperty("response").GetProperty("authenticatorData").GetString()!));

        var challenge = RandomBytes(32);
        var signed = await passkeys.AuthenticateAsync($$"""
            {
              "challenge": "{{Base64Url.EncodeToString(challenge)}}",
              "rpId": "equantic.test",
              "allowCredentials": [ { "type": "public-key", "id": "{{id}}" } ],
              "userVerification": "required"
            }
            """);
        output.WriteLine(signed.Credential ?? signed.Outcome.ToString());
        signed.Outcome.Should().Be(PasskeyOutcome.Succeeded);
        using var assertion = System.Text.Json.JsonDocument.Parse(signed.Credential!);
        var response = assertion.RootElement.GetProperty("response");
        assertion.RootElement.GetProperty("id").GetString().Should().Be(id);
        Base64Url.DecodeFromChars(response.GetProperty("userHandle").GetString()!).Should().Equal(user);
        var clientData = Base64Url.DecodeFromChars(response.GetProperty("clientDataJSON").GetString()!);
        using (var collected = System.Text.Json.JsonDocument.Parse(clientData))
        {
            collected.RootElement.GetProperty("type").GetString().Should().Be("webauthn.get");
            collected.RootElement.GetProperty("challenge").GetString().Should().Be(Base64Url.EncodeToString(challenge));
            collected.RootElement.GetProperty("origin").GetString().Should().Be("https://equantic.test");
        }
        var authenticatorData = Base64Url.DecodeFromChars(response.GetProperty("authenticatorData").GetString()!);
        var signature = Base64Url.DecodeFromChars(response.GetProperty("signature").GetString()!);
        key.Verifies([.. authenticatorData, .. System.Security.Cryptography.SHA256.HashData(clientData)], signature)
            .Should().BeTrue("the relying party verifies the signature over the authenticator data and the client data's hash");
    }

    private static byte[] RandomBytes(int count) => System.Security.Cryptography.RandomNumberGenerator.GetBytes(count);

    /// <summary>
    /// A system that never ends the ceremony it was asked to cancel, as Windows once did in this suite (its log has the
    /// cancellation and no end): the caller still has its answer when the token is cancelled, and only the ceremony's
    /// own thread waits for the system.
    /// </summary>
    [WindowsFact]
    public async Task ASystemThatNeverEndsTheCeremony_StillAnswersTheCancelledToken()
    {
        var passkeys = new WindowsPasskeys(() => IntPtr.Zero);
        using var calling = new ManualResetEventSlim();
        using var released = new ManualResetEventSlim();
        using var cancel = new CancellationTokenSource();
        var pending = passkeys.Ceremony(cancel.Token, PasskeyJson.ReadRequest(Request), (_, _, _) =>
        {
            calling.Set();
            released.Wait();
            return new PasskeyResult(PasskeyOutcome.Succeeded, "{}");
        }).AsTask();
        calling.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue("the ceremony's thread called the system");

        await cancel.CancelAsync();

        (await pending.WaitAsync(TimeSpan.FromSeconds(10))).Should().Be(new PasskeyResult(PasskeyOutcome.Cancelled, null));
        passkeys.SystemCall.IsCompleted.Should().BeFalse("the system has not returned");
        released.Set();
        await passkeys.SystemCall.WaitAsync(TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// The system's prompt on the screen for three seconds, its owner chosen by the app's own rule. It needs nobody to
    /// answer it, and still waits for <c>EQ_PERSON_PRESENT=1</c>: it draws on the screen of whoever runs the suite.
    /// </summary>
    private async Task CancelledAfterThePrompt(Func<WindowsPasskeys, Func<CancellationToken, ValueTask<PasskeyResult>>> ceremony)
    {
        var passkeys = new WindowsPasskeys();
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var clock = Stopwatch.StartNew();

        var result = await ceremony(passkeys)(cancel.Token);

        output.WriteLine($"{result.Outcome} after {clock.Elapsed.TotalSeconds:0.0}s");
        result.Should().Be(new PasskeyResult(PasskeyOutcome.Cancelled, null));
        clock.Elapsed.Should().BeGreaterThan(TimeSpan.FromSeconds(2.5),
            "the system held the ceremony open, its prompt up, until the token cancelled it");
        var ended = await Task.WhenAny(passkeys.SystemCall, Task.Delay(TimeSpan.FromSeconds(30))) == passkeys.SystemCall;
        output.WriteLine($"the system ended its call {clock.Elapsed.TotalSeconds:0.0}s in");
        ended.Should().BeTrue("the system ends the ceremony it was asked to cancel, and its prompt closes");
    }
}
