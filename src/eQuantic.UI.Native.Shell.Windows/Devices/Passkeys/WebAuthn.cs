using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The platform's Web Authentication API (<c>webauthn.dll</c>, <c>webauthn.h</c>), which reaches Windows Hello, a
/// security key and a phone through one prompt the system draws (#1020). Transcribed in one place, the structures
/// nested here in the header's order and field order, at the versions the Windows 10 SDK 10.0.19041 header declares
/// (API version 2): the creation options at version 3, which carries the credentials to exclude, and the request
/// options at version 4, which carries the credentials to allow. Every later system reads a structure by its
/// <c>dwVersion</c>, so these stay valid where the API has grown.
/// <para>
/// The fields keep the header's names, so a reader checks one against the other line by line; a wrong layout is no
/// error the compiler sees, and the tests call the real API with each structure.
/// </para>
/// </summary>
internal static unsafe partial class WebAuthn
{
    private const string Library = "webauthn.dll";

    public const uint RpEntityInformationVersion = 1;
    public const uint UserEntityInformationVersion = 1;
    public const uint ClientDataVersion = 1;
    public const uint CoseCredentialParameterVersion = 1;
    public const uint CredentialVersion = 1;
    public const uint CredentialExVersion = 1;
    public const uint MakeCredentialOptionsVersion3 = 3;
    public const uint GetAssertionOptionsVersion4 = 4;

    public const uint AttachmentAny = 0;
    public const uint AttachmentPlatform = 1;
    public const uint AttachmentCrossPlatform = 2;

    public const uint UserVerificationAny = 0;
    public const uint UserVerificationRequired = 1;
    public const uint UserVerificationPreferred = 2;
    public const uint UserVerificationDiscouraged = 3;

    public const uint AttestationAny = 0;
    public const uint AttestationNone = 1;
    public const uint AttestationIndirect = 2;
    public const uint AttestationDirect = 3;

    public const uint TransportUsb = 0x01;
    public const uint TransportNfc = 0x02;
    public const uint TransportBle = 0x04;
    public const uint TransportInternal = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    public struct RpEntityInformation
    {
        public uint dwVersion;
        public char* pwszId;
        public char* pwszName;
        public char* pwszIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct UserEntityInformation
    {
        public uint dwVersion;
        public uint cbId;
        public byte* pbId;
        public char* pwszName;
        public char* pwszIcon;
        public char* pwszDisplayName;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ClientData
    {
        public uint dwVersion;
        public uint cbClientDataJSON;
        public byte* pbClientDataJSON;
        public char* pwszHashAlgId;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CoseCredentialParameter
    {
        public uint dwVersion;
        public char* pwszCredentialType;
        public int lAlg;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CoseCredentialParameters
    {
        public uint cCredentialParameters;
        public CoseCredentialParameter* pCredentialParameters;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Credential
    {
        public uint dwVersion;
        public uint cbId;
        public byte* pbId;
        public char* pwszCredentialType;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Credentials
    {
        public uint cCredentials;
        public Credential* pCredentials;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CredentialEx
    {
        public uint dwVersion;
        public uint cbId;
        public byte* pbId;
        public char* pwszCredentialType;
        public uint dwTransports;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CredentialList
    {
        public uint cCredentials;
        public CredentialEx** ppCredentials;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Extensions
    {
        public uint cExtensions;
        public IntPtr pExtensions;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MakeCredentialOptions
    {
        public uint dwVersion;
        public uint dwTimeoutMilliseconds;
        public Credentials CredentialList;
        public Extensions Extensions;
        public uint dwAuthenticatorAttachment;
        public int bRequireResidentKey;
        public uint dwUserVerificationRequirement;
        public uint dwAttestationConveyancePreference;
        public uint dwFlags;
        // Version 2.
        public Guid* pCancellationId;
        // Version 3.
        public CredentialList* pExcludeCredentialList;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GetAssertionOptions
    {
        public uint dwVersion;
        public uint dwTimeoutMilliseconds;
        public Credentials CredentialList;
        public Extensions Extensions;
        public uint dwAuthenticatorAttachment;
        public uint dwUserVerificationRequirement;
        public uint dwFlags;
        // Version 2.
        public char* pwszU2fAppId;
        public int* pbU2fAppId;
        // Version 3.
        public Guid* pCancellationId;
        // Version 4.
        public CredentialList* pAllowCredentialList;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CredentialAttestation
    {
        public uint dwVersion;
        public char* pwszFormatType;
        public uint cbAuthenticatorData;
        public byte* pbAuthenticatorData;
        public uint cbAttestation;
        public byte* pbAttestation;
        public uint dwAttestationDecodeType;
        public IntPtr pvAttestationDecode;
        public uint cbAttestationObject;
        public byte* pbAttestationObject;
        public uint cbCredentialId;
        public byte* pbCredentialId;
        // Version 2.
        public Extensions Extensions;
        // Version 3.
        public uint dwUsedTransport;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Assertion
    {
        public uint dwVersion;
        public uint cbAuthenticatorData;
        public byte* pbAuthenticatorData;
        public uint cbSignature;
        public byte* pbSignature;
        public Credential Credential;
        public uint cbUserId;
        public byte* pbUserId;
    }

    [LibraryImport(Library)]
    public static partial uint WebAuthNGetApiVersionNumber();

    [LibraryImport(Library)]
    public static partial int WebAuthNAuthenticatorMakeCredential(IntPtr hWnd, RpEntityInformation* pRpInformation,
        UserEntityInformation* pUserInformation, CoseCredentialParameters* pPubKeyCredParams, ClientData* pClientData,
        MakeCredentialOptions* pOptions, CredentialAttestation** ppCredentialAttestation);

    [LibraryImport(Library)]
    public static partial int WebAuthNAuthenticatorGetAssertion(IntPtr hWnd, char* pwszRpId, ClientData* pClientData,
        GetAssertionOptions* pOptions, Assertion** ppAssertion);

    [LibraryImport(Library)]
    public static partial void WebAuthNFreeCredentialAttestation(CredentialAttestation* pCredentialAttestation);

    [LibraryImport(Library)]
    public static partial void WebAuthNFreeAssertion(Assertion* pAssertion);

    [LibraryImport(Library)]
    public static partial int WebAuthNGetCancellationId(Guid* pCancellationId);

    [LibraryImport(Library)]
    public static partial int WebAuthNCancelCurrentOperation(Guid* pCancellationId);

    [LibraryImport(Library)]
    public static partial char* WebAuthNGetErrorName(int hr);
}
