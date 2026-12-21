using System.Buffers.Text;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

// Pure C# over the relying party's JSON, read on every OS; the API itself is WindowsPasskeysTests', on Windows.
#pragma warning disable CA1416

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The relying party's Web Authentication JSON on Windows (#1020): what a creation and a request ask, read with the
/// specification's defaults, and the answers written back as a relying party's library reads them.
/// </summary>
public class PasskeyJsonTests
{
    private static string B64(string text) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(text));

    private static readonly string Creation = $$"""
        {
          "challenge": "{{B64("challenge-1")}}",
          "rp": { "id": "example.com", "name": "Example" },
          "user": { "id": "{{B64("user-7")}}", "name": "ada@example.com", "displayName": "Ada" },
          "pubKeyCredParams": [ { "type": "public-key", "alg": -8 }, { "type": "public-key", "alg": -7 } ],
          "timeout": 60000,
          "excludeCredentials": [ { "type": "public-key", "id": "{{B64("old")}}", "transports": ["internal", "usb"] } ],
          "authenticatorSelection": { "authenticatorAttachment": "platform", "residentKey": "required", "userVerification": "required" },
          "attestation": "direct"
        }
        """;

    [Fact]
    public void ACreation_IsReadWhole()
    {
        var read = PasskeyJson.ReadCreation(Creation)!;

        read.RpId.Should().Be("example.com");
        read.RpName.Should().Be("Example");
        Encoding.UTF8.GetString(read.UserId).Should().Be("user-7");
        read.UserName.Should().Be("ada@example.com");
        read.UserDisplayName.Should().Be("Ada");
        Encoding.UTF8.GetString(read.Challenge).Should().Be("challenge-1");
        read.Algorithms.Should().Equal(-8, -7);
        read.TimeoutMilliseconds.Should().Be(60000);
        read.Exclude.Should().ContainSingle();
        Encoding.UTF8.GetString(read.Exclude[0].Id).Should().Be("old");
        read.Exclude[0].Transports.Should().Be(WebAuthn.TransportInternal | WebAuthn.TransportUsb);
        read.Attachment.Should().Be(WebAuthn.AttachmentPlatform);
        read.RequireResidentKey.Should().BeTrue();
        read.UserVerification.Should().Be(WebAuthn.UserVerificationRequired);
        read.Attestation.Should().Be(WebAuthn.AttestationDirect);
    }

    [Fact]
    public void ACreationUnderPublicKey_IsTheSame() =>
        PasskeyJson.ReadCreation($$"""{ "publicKey": {{Creation}} }""").Should().BeEquivalentTo(PasskeyJson.ReadCreation(Creation));

    [Fact]
    public void ACreationThatSaysLittle_TakesTheSpecificationsDefaults()
    {
        var read = PasskeyJson.ReadCreation($$"""
            { "challenge": "{{B64("c")}}", "rp": { "id": "example.com" }, "user": { "id": "{{B64("u")}}" } }
            """)!;

        read.RpName.Should().Be("example.com", "a relying party with no name is named by its id");
        read.Algorithms.Should().Equal([-7, -257], "ES256 and RS256 when the relying party lists none");
        read.Attachment.Should().Be(WebAuthn.AttachmentAny);
        read.RequireResidentKey.Should().BeFalse();
        read.UserVerification.Should().Be(WebAuthn.UserVerificationPreferred);
        read.Attestation.Should().Be(WebAuthn.AttestationNone);
        read.TimeoutMilliseconds.Should().Be(0, "the system's own timeout");
        read.Exclude.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""{ "residentKey": "preferred" }""", false)]
    [InlineData("""{ "residentKey": "discouraged", "requireResidentKey": true }""", false)]
    [InlineData("""{ "requireResidentKey": true }""", true)]
    public void AResidentKey_IsRequiredOnlyWhenTheRelyingPartyRequiresIt(string selection, bool required) =>
        PasskeyJson.ReadCreation($$"""
            { "challenge": "{{B64("c")}}", "rp": { "id": "example.com" }, "user": { "id": "{{B64("u")}}" },
              "authenticatorSelection": {{selection}} }
            """)!.RequireResidentKey.Should().Be(required);

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{ "rp": { "id": "example.com" }, "user": { "id": "dQ" } }""")]                         // no challenge
    [InlineData("""{ "challenge": "Yw", "rp": { "name": "Example" }, "user": { "id": "dQ" } }""")]          // no relying party id
    [InlineData("""{ "challenge": "Yw", "rp": { "id": "example.com" } }""")]                               // no user
    [InlineData("""{ "challenge": "not base64url!", "rp": { "id": "example.com" }, "user": { "id": "dQ" } }""")]
    [InlineData("""{ "challenge": "Yw", "rp": { "id": "example.com" }, "user": { "id": "dQ" }, "pubKeyCredParams": [ { "type": "public-key", "alg": "ES256" } ] }""")]
    public void CreationOptionsThatAreNotTheRelyingPartysJson_AreRefused(string json) =>
        PasskeyJson.ReadCreation(json).Should().BeNull();

    [Fact]
    public void ValuesOfAnotherKind_AreReadAsTheSpecificationConvertsThem_NeverThrown()
    {
        // A server's serializer can write an absent timeout as null, and a transport list can carry what is not a name.
        var creation = PasskeyJson.ReadCreation("""
            { "challenge": "Yw", "rp": { "id": "example.com" }, "user": { "id": "dQ" }, "timeout": null,
              "excludeCredentials": [ { "type": "public-key", "id": "Yw", "transports": [1, null, "usb"] } ] }
            """)!;
        var request = PasskeyJson.ReadRequest("""{ "challenge": "Yw", "rpId": "example.com", "timeout": "soon" }""")!;

        creation.TimeoutMilliseconds.Should().Be(0);
        creation.Exclude[0].Transports.Should().Be(WebAuthn.TransportUsb);
        request.TimeoutMilliseconds.Should().Be(0);
    }

    [Fact]
    public void ARequest_IsReadWhole()
    {
        var read = PasskeyJson.ReadRequest($$"""
            { "publicKey": { "challenge": "{{B64("challenge-2")}}", "rpId": "example.com", "timeout": 30000,
              "userVerification": "discouraged",
              "allowCredentials": [ { "type": "public-key", "id": "{{B64("mine")}}", "transports": ["hybrid", "nfc"] } ] } }
            """)!;

        read.RpId.Should().Be("example.com");
        Encoding.UTF8.GetString(read.Challenge).Should().Be("challenge-2");
        read.TimeoutMilliseconds.Should().Be(30000);
        read.UserVerification.Should().Be(WebAuthn.UserVerificationDiscouraged);
        read.Allow.Should().ContainSingle();
        read.Allow[0].Transports.Should().Be(WebAuthn.TransportNfc, "a transport the API does not name is left out");
    }

    [Fact]
    public void ARequestWithNoRelyingPartyId_IsRefused() =>
        PasskeyJson.ReadRequest($$"""{ "challenge": "{{B64("c")}}" }""").Should().BeNull(
            "a desktop app has no page whose domain stands in for one");

    [Fact]
    public void TheClientData_IsWhatABrowserWrites_WithTheRelyingPartysOrigin()
    {
        var clientData = PasskeyJson.ClientData("webauthn.create", Encoding.UTF8.GetBytes("challenge-1"), "example.com");

        Encoding.UTF8.GetString(clientData).Should().Be(
            $$"""{"type":"webauthn.create","challenge":"{{B64("challenge-1")}}","origin":"https://example.com","crossOrigin":false}""");
    }

    [Fact]
    public void ANewCredential_IsWrittenAsARegistrationResponse()
    {
        using var json = JsonDocument.Parse(PasskeyJson.Registration(
            [1, 2, 3], Encoding.UTF8.GetBytes("{}"), [4, 5], [6], WebAuthn.TransportInternal));
        var root = json.RootElement;

        root.GetProperty("id").GetString().Should().Be("AQID");
        root.GetProperty("rawId").GetString().Should().Be("AQID");
        root.GetProperty("type").GetString().Should().Be("public-key");
        root.GetProperty("authenticatorAttachment").GetString().Should().Be("platform");
        root.GetProperty("clientExtensionResults").EnumerateObject().Should().BeEmpty();
        var response = root.GetProperty("response");
        response.GetProperty("clientDataJSON").GetString().Should().Be(B64("{}"));
        response.GetProperty("attestationObject").GetString().Should().Be("BAU");
        response.GetProperty("authenticatorData").GetString().Should().Be("Bg");
        response.GetProperty("transports").EnumerateArray().Select(transport => transport.GetString())
            .Should().Equal("internal");
    }

    [Fact]
    public void ASignature_IsWrittenAsAnAuthenticationResponse_WithNoUserHandleAsNull()
    {
        using var json = JsonDocument.Parse(PasskeyJson.Authentication([9], Encoding.UTF8.GetBytes("{}"), [1], [2], []));
        var response = json.RootElement.GetProperty("response");

        json.RootElement.GetProperty("id").GetString().Should().Be("CQ");
        json.RootElement.TryGetProperty("authenticatorAttachment", out _).Should().BeFalse(
            "the API does not say which authenticator signed");
        response.GetProperty("authenticatorData").GetString().Should().Be("AQ");
        response.GetProperty("signature").GetString().Should().Be("Ag");
        response.GetProperty("userHandle").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("NotAllowedError", true, PasskeyOutcome.Cancelled)]
    [InlineData("NotAllowedError", false, PasskeyOutcome.Cancelled)]
    [InlineData("InvalidStateError", true, PasskeyOutcome.AlreadyRegistered)]
    [InlineData("InvalidStateError", false, PasskeyOutcome.Failed)]
    [InlineData("NotSupportedError", true, PasskeyOutcome.Failed)]
    [InlineData("UnknownError", false, PasskeyOutcome.Failed)]
    [InlineData(null, true, PasskeyOutcome.Failed)]
    public void ARefusal_EndsAsTheWebSaysIt(string? name, bool creating, PasskeyOutcome outcome) =>
        WindowsPasskeys.OutcomeOf(name, creating).Should().Be(outcome);
}
