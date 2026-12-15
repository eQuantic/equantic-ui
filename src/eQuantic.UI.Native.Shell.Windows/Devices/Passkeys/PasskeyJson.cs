using System.Buffers.Text;
using System.Text;
using System.Text.Json;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The relying party's Web Authentication JSON, read into what the platform's API asks and written back from what it
/// answers (#1020). An app hands <see cref="Primitives.IPasskeys"/> the options as its server wrote them and hands the
/// answer back as text, as it does on the web; this is the one place on Windows that reads a field of either.
/// <para>
/// Pure C#, so the tests read every rule on any system. The defaults are the specification's: the two algorithms every
/// authenticator offers when none are listed, user verification preferred, no attestation.
/// </para>
/// </summary>
internal static class PasskeyJson
{
    /// <summary>ES256 and RS256, which the specification lists when the relying party lists none.</summary>
    private static readonly int[] DefaultAlgorithms = [-7, -257];

    /// <summary>A credential the relying party names, with the transports it says reach it.</summary>
    internal sealed record Known(byte[] Id, uint Transports);

    /// <summary>What a creation asks, read from <c>PublicKeyCredentialCreationOptionsJSON</c>.</summary>
    internal sealed record Creation(
        string RpId,
        string RpName,
        byte[] UserId,
        string UserName,
        string UserDisplayName,
        byte[] Challenge,
        int[] Algorithms,
        Known[] Exclude,
        uint Attachment,
        bool RequireResidentKey,
        uint UserVerification,
        uint Attestation,
        uint TimeoutMilliseconds);

    /// <summary>What a request asks, read from <c>PublicKeyCredentialRequestOptionsJSON</c>.</summary>
    internal sealed record Request(
        string RpId,
        byte[] Challenge,
        Known[] Allow,
        uint UserVerification,
        uint TimeoutMilliseconds);

    /// <summary>
    /// The creation options, alone or under a <c>publicKey</c> member, or null when they are not the relying party's
    /// JSON: no challenge, no user, no relying party with an id (a desktop app has no page whose domain stands in for
    /// one), a value that is not base64url.
    /// </summary>
    public static Creation? ReadCreation(string json) => Read(json, options =>
    {
        if (!options.TryGetProperty("rp", out var rp) || Text(rp, "id") is not { Length: > 0 } rpId) return null;
        if (!options.TryGetProperty("user", out var user) || Text(user, "id") is not { } userId) return null;
        if (Text(options, "challenge") is not { } challenge) return null;
        var selection = options.TryGetProperty("authenticatorSelection", out var chosen)
            && chosen.ValueKind == JsonValueKind.Object ? chosen : default;
        var algorithms = new List<int>();
        if (options.TryGetProperty("pubKeyCredParams", out var parameters) && parameters.ValueKind == JsonValueKind.Array)
            foreach (var parameter in parameters.EnumerateArray())
                if (Text(parameter, "type") == "public-key" && parameter.TryGetProperty("alg", out var alg))
                {
                    // An algorithm is a COSE number: one written otherwise is not the relying party's JSON.
                    if (alg.ValueKind != JsonValueKind.Number || !alg.TryGetInt32(out var algorithm)) return null;
                    algorithms.Add(algorithm);
                }
        return new Creation(
            rpId,
            Text(rp, "name") ?? rpId,
            Base64Url.DecodeFromChars(userId),
            Text(user, "name") ?? "",
            Text(user, "displayName") ?? "",
            Base64Url.DecodeFromChars(challenge),
            algorithms.Count > 0 ? [.. algorithms] : DefaultAlgorithms,
            Credentials(options, "excludeCredentials"),
            Text(selection, "authenticatorAttachment") switch
            {
                "platform" => WebAuthn.AttachmentPlatform,
                "cross-platform" => WebAuthn.AttachmentCrossPlatform,
                _ => WebAuthn.AttachmentAny,
            },
            Text(selection, "residentKey") is { } residentKey
                ? residentKey == "required"
                : selection.ValueKind == JsonValueKind.Object && selection.TryGetProperty("requireResidentKey", out var required)
                  && required.ValueKind == JsonValueKind.True,
            Verification(selection),
            Text(options, "attestation") switch
            {
                "indirect" => WebAuthn.AttestationIndirect,
                "direct" or "enterprise" => WebAuthn.AttestationDirect,
                _ => WebAuthn.AttestationNone,
            },
            Timeout(options));
    });

    /// <summary>The request options, alone or under a <c>publicKey</c> member, or null when they are not the relying
    /// party's JSON: no challenge, no relying party id, a value that is not base64url.</summary>
    public static Request? ReadRequest(string json) => Read(json, options =>
        Text(options, "rpId") is not { Length: > 0 } rpId || Text(options, "challenge") is not { } challenge
            ? null
            : new Request(rpId, Base64Url.DecodeFromChars(challenge), Credentials(options, "allowCredentials"),
                Verification(options), Timeout(options)));

    /// <summary>
    /// The client data the authenticator signs over, as a browser writes it (<c>CollectedClientData</c>, its members in
    /// the specification's order): the ceremony, the challenge and the origin. A desktop app has no page, so its origin
    /// is the relying party's own, <c>https://</c> and its id, as an app's associated domain is on Apple's systems.
    /// </summary>
    public static byte[] ClientData(string type, byte[] challenge, string rpId)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("type", type);
            writer.WriteString("challenge", Base64Url.EncodeToString(challenge));
            writer.WriteString("origin", "https://" + rpId);
            writer.WriteBoolean("crossOrigin", false);
            writer.WriteEndObject();
        }
        return stream.ToArray();
    }

    /// <summary>The new credential as <c>RegistrationResponseJSON</c>, for the relying party to verify.</summary>
    public static string Registration(byte[] credentialId, byte[] clientData, byte[] attestationObject,
        byte[] authenticatorData, uint usedTransport) => Write(writer =>
    {
        Identity(writer, credentialId, usedTransport);
        writer.WriteStartObject("response");
        writer.WriteString("clientDataJSON", Base64Url.EncodeToString(clientData));
        writer.WriteString("attestationObject", Base64Url.EncodeToString(attestationObject));
        writer.WriteString("authenticatorData", Base64Url.EncodeToString(authenticatorData));
        writer.WriteStartArray("transports");
        foreach (var transport in Transports(usedTransport)) writer.WriteStringValue(transport);
        writer.WriteEndArray();
        writer.WriteEndObject();
    });

    /// <summary>The signature as <c>AuthenticationResponseJSON</c>, for the relying party to verify.</summary>
    public static string Authentication(byte[] credentialId, byte[] clientData, byte[] authenticatorData,
        byte[] signature, byte[] userHandle) => Write(writer =>
    {
        Identity(writer, credentialId, usedTransport: 0);
        writer.WriteStartObject("response");
        writer.WriteString("clientDataJSON", Base64Url.EncodeToString(clientData));
        writer.WriteString("authenticatorData", Base64Url.EncodeToString(authenticatorData));
        writer.WriteString("signature", Base64Url.EncodeToString(signature));
        if (userHandle.Length > 0) writer.WriteString("userHandle", Base64Url.EncodeToString(userHandle));
        else writer.WriteNull("userHandle");
        writer.WriteEndObject();
    });

    /// <summary>The transports a used-transport flag names, in the specification's words.</summary>
    public static IEnumerable<string> Transports(uint flags)
    {
        if ((flags & WebAuthn.TransportBle) != 0) yield return "ble";
        if ((flags & WebAuthn.TransportInternal) != 0) yield return "internal";
        if ((flags & WebAuthn.TransportNfc) != 0) yield return "nfc";
        if ((flags & WebAuthn.TransportUsb) != 0) yield return "usb";
    }

    private static T? Read<T>(string json, Func<JsonElement, T?> read) where T : class
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("publicKey", out var wrapped)) root = wrapped;
            return root.ValueKind == JsonValueKind.Object ? read(root) : null;
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static uint Verification(JsonElement element) => Text(element, "userVerification") switch
    {
        "required" => WebAuthn.UserVerificationRequired,
        "discouraged" => WebAuthn.UserVerificationDiscouraged,
        _ => WebAuthn.UserVerificationPreferred,
    };

    /// <summary>The timeout in milliseconds, 0 (the API's own) when there is none or it is not a count, null included,
    /// which a server's serializer can write for an absent one.</summary>
    private static uint Timeout(JsonElement options) =>
        options.TryGetProperty("timeout", out var timeout) && timeout.ValueKind == JsonValueKind.Number
            && timeout.TryGetUInt32(out var milliseconds)
            ? milliseconds
            : 0;

    private static Known[] Credentials(JsonElement options, string name)
    {
        if (!options.TryGetProperty(name, out var list) || list.ValueKind != JsonValueKind.Array) return [];
        var known = new List<Known>();
        foreach (var credential in list.EnumerateArray())
        {
            if (Text(credential, "id") is not { } id) continue;
            var transports = 0u;
            if (credential.TryGetProperty("transports", out var named) && named.ValueKind == JsonValueKind.Array)
                foreach (var transport in named.EnumerateArray())
                    transports |= (transport.ValueKind == JsonValueKind.String ? transport.GetString() : null) switch
                    {
                        "usb" => WebAuthn.TransportUsb,
                        "nfc" => WebAuthn.TransportNfc,
                        "ble" => WebAuthn.TransportBle,
                        "internal" => WebAuthn.TransportInternal,
                        _ => 0u,
                    };
            known.Add(new Known(Base64Url.DecodeFromChars(id), transports));
        }
        return [.. known];
    }

    private static void Identity(Utf8JsonWriter writer, byte[] credentialId, uint usedTransport)
    {
        var id = Base64Url.EncodeToString(credentialId);
        writer.WriteString("id", id);
        writer.WriteString("rawId", id);
        writer.WriteString("type", "public-key");
        if (usedTransport != 0)
            writer.WriteString("authenticatorAttachment",
                (usedTransport & WebAuthn.TransportInternal) != 0 ? "platform" : "cross-platform");
        writer.WriteStartObject("clientExtensionResults");
        writer.WriteEndObject();
    }

    private static string Write(Action<Utf8JsonWriter> body)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            body(writer);
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
