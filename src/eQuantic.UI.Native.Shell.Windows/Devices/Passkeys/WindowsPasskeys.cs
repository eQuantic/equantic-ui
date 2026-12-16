using System.Runtime.InteropServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// <see cref="IPasskeys"/> on Windows, over the platform's Web Authentication API (#1020): the prompt the system draws
/// reaches Windows Hello, a security key and a phone, as it does for a browser on the same PC. The relying party's
/// JSON goes in and comes back as it does on the web, read and written in one place (<see cref="PasskeyJson"/>).
/// <para>
/// The API blocks its caller until the person finishes, so each ceremony runs on a thread of its own, with the app's
/// window as the prompt's owner, and the window's own thread keeps drawing. A cancelled token answers the caller at
/// once and asks the API to end its ceremony. The outcomes keep their web meaning, read from the name the API gives
/// its error: a refusal or a lapse is <see cref="PasskeyOutcome.Cancelled"/>, a credential the relying party excluded
/// is <see cref="PasskeyOutcome.AlreadyRegistered"/>.
/// </para>
/// </summary>
internal sealed unsafe class WindowsPasskeys : IPasskeys
{
    private readonly Func<IntPtr> _owner;

    public WindowsPasskeys() : this(OwnerWindow)
    {
    }

    /// <summary>A ceremony owned by the window <paramref name="owner"/> answers when it starts.</summary>
    internal WindowsPasskeys(Func<IntPtr> owner) => _owner = owner;

    /// <summary>Whether the system has the API: every Windows 10 from 1903 and every Windows 11.</summary>
    public bool IsAvailable => ApiVersion > 0;

    /// <summary>The API's version, 0 where the system has none.</summary>
    internal static uint ApiVersion { get; } = ReadApiVersion();

    public ValueTask<PasskeyResult> CreateAsync(string options, CancellationToken cancellationToken = default) =>
        Ceremony(cancellationToken, PasskeyJson.ReadCreation(options), Create);

    public ValueTask<PasskeyResult> AuthenticateAsync(string options, CancellationToken cancellationToken = default) =>
        Ceremony(cancellationToken, PasskeyJson.ReadRequest(options), Authenticate);

    /// <summary>
    /// How a ceremony the API refused ended, from the name it gives the error, in Web Authentication's words
    /// (<c>WebAuthNGetErrorName</c>): <c>NotAllowedError</c>, a refusal or a lapse, is a cancellation, as a browser
    /// reports both alike; <c>InvalidStateError</c> from a creation is a credential the relying party excluded.
    /// </summary>
    internal static PasskeyOutcome OutcomeOf(string? errorName, bool creating) => errorName switch
    {
        "NotAllowedError" => PasskeyOutcome.Cancelled,
        "InvalidStateError" when creating => PasskeyOutcome.AlreadyRegistered,
        _ => PasskeyOutcome.Failed,
    };

    /// <summary>
    /// The system's call of the last ceremony this instance started, which ends when the API returns: after the
    /// person answers or after the API honours a cancellation, which can be later than the caller's answer.
    /// </summary>
    internal Task SystemCall { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// A ceremony, <paramref name="run"/> calling the API on a thread of its own. A cancelled token answers the caller
    /// at once, as a browser's promise rejects when its signal aborts, and asks the API to end the ceremony: a system
    /// that does not, or not yet, leaves that thread waiting, never the app.
    /// </summary>
    internal ValueTask<PasskeyResult> Ceremony<T>(CancellationToken cancellationToken, T? request,
        Func<T, IntPtr, Guid, PasskeyResult> run) where T : class
    {
        if (!IsAvailable) return new(new PasskeyResult(PasskeyOutcome.Unavailable, null));
        if (request is null) return new(new PasskeyResult(PasskeyOutcome.Failed, null));
        if (cancellationToken.IsCancellationRequested) return new(new PasskeyResult(PasskeyOutcome.Cancelled, null));

        var cancellation = CancellationId();
        var owner = _owner();
        var done = new TaskCompletionSource<PasskeyResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var called = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        SystemCall = called.Task;
        // The API runs the ceremony on the calling thread and blocks it until the person finishes: never the window's.
        var thread = new Thread(() =>
        {
            try
            {
                // A token cancelled before the call would ask the API to cancel a ceremony it has not started yet.
                if (!cancellationToken.IsCancellationRequested) done.TrySetResult(run(request, owner, cancellation));
            }
            catch (Exception error)
            {
                done.TrySetException(error);
            }
            finally
            {
                called.SetResult();
            }
        })
        {
            IsBackground = true,
            Name = "Passkey ceremony",
        };
        var registration = cancellationToken.Register(() =>
        {
            if (cancellation != Guid.Empty)
            {
                var id = cancellation;
                _ = WebAuthn.WebAuthNCancelCurrentOperation(&id);
            }
            done.TrySetResult(new PasskeyResult(PasskeyOutcome.Cancelled, null));
        });
        thread.Start();
        return new(Finish(done.Task, registration));
    }

    /// <summary>The ceremony's result once it ends, the token let go of then. A continuation rather than an
    /// <c>await</c>, which an unsafe class cannot hold.</summary>
    private static Task<PasskeyResult> Finish(Task<PasskeyResult> ceremony, CancellationTokenRegistration registration) =>
        ceremony.ContinueWith(ended =>
        {
            registration.Dispose();
            return ended.GetAwaiter().GetResult();
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

    private static PasskeyResult Create(PasskeyJson.Creation request, IntPtr owner, Guid cancellation)
    {
        var clientData = PasskeyJson.ClientData("webauthn.create", request.Challenge, request.RpId);
        fixed (char* rpId = request.RpId, rpName = request.RpName, userName = request.UserName,
               displayName = request.UserDisplayName, publicKey = "public-key", sha256 = "SHA-256")
        fixed (byte* userId = request.UserId, client = clientData)
        // On the heap: the list is the relying party's, as long as its JSON makes it, and no thread's stack holds that.
        fixed (WebAuthn.CoseCredentialParameter* algorithms = new WebAuthn.CoseCredentialParameter[request.Algorithms.Length])
        {
            var rp = new WebAuthn.RpEntityInformation
            {
                dwVersion = WebAuthn.RpEntityInformationVersion,
                pwszId = rpId,
                pwszName = rpName,
            };
            var user = new WebAuthn.UserEntityInformation
            {
                dwVersion = WebAuthn.UserEntityInformationVersion,
                cbId = (uint)request.UserId.Length,
                pbId = userId,
                pwszName = userName,
                pwszDisplayName = displayName,
            };
            for (var i = 0; i < request.Algorithms.Length; i++)
                algorithms[i] = new WebAuthn.CoseCredentialParameter
                {
                    dwVersion = WebAuthn.CoseCredentialParameterVersion,
                    pwszCredentialType = publicKey,
                    lAlg = request.Algorithms[i],
                };
            var parameters = new WebAuthn.CoseCredentialParameters
            {
                cCredentialParameters = (uint)request.Algorithms.Length,
                pCredentialParameters = algorithms,
            };
            var data = new WebAuthn.ClientData
            {
                dwVersion = WebAuthn.ClientDataVersion,
                cbClientDataJSON = (uint)clientData.Length,
                pbClientDataJSON = client,
                pwszHashAlgId = sha256,
            };
            using var exclude = new CredentialListBuffer(request.Exclude, publicKey);
            var list = exclude.List;
            var options = new WebAuthn.MakeCredentialOptions
            {
                dwVersion = WebAuthn.MakeCredentialOptionsVersion3,
                dwTimeoutMilliseconds = request.TimeoutMilliseconds,
                dwAuthenticatorAttachment = request.Attachment,
                bRequireResidentKey = request.RequireResidentKey ? 1 : 0,
                dwUserVerificationRequirement = request.UserVerification,
                dwAttestationConveyancePreference = request.Attestation,
                pCancellationId = cancellation == Guid.Empty ? null : &cancellation,
                pExcludeCredentialList = request.Exclude.Length > 0 ? &list : null,
            };
            WebAuthn.CredentialAttestation* attestation = null;
            var hr = WebAuthn.WebAuthNAuthenticatorMakeCredential(owner, &rp, &user, &parameters, &data, &options,
                &attestation);
            try
            {
                if (hr < 0 || attestation is null) return Refused(hr, creating: true);
                return new PasskeyResult(PasskeyOutcome.Succeeded, PasskeyJson.Registration(
                    Bytes(attestation->pbCredentialId, attestation->cbCredentialId),
                    clientData,
                    Bytes(attestation->pbAttestationObject, attestation->cbAttestationObject),
                    Bytes(attestation->pbAuthenticatorData, attestation->cbAuthenticatorData),
                    attestation->dwVersion >= 3 ? attestation->dwUsedTransport : 0));
            }
            finally
            {
                if (attestation is not null) WebAuthn.WebAuthNFreeCredentialAttestation(attestation);
            }
        }
    }

    private static PasskeyResult Authenticate(PasskeyJson.Request request, IntPtr owner, Guid cancellation)
    {
        var clientData = PasskeyJson.ClientData("webauthn.get", request.Challenge, request.RpId);
        fixed (char* rpId = request.RpId, publicKey = "public-key", sha256 = "SHA-256")
        fixed (byte* client = clientData)
        {
            var data = new WebAuthn.ClientData
            {
                dwVersion = WebAuthn.ClientDataVersion,
                cbClientDataJSON = (uint)clientData.Length,
                pbClientDataJSON = client,
                pwszHashAlgId = sha256,
            };
            using var allow = new CredentialListBuffer(request.Allow, publicKey);
            var list = allow.List;
            var options = new WebAuthn.GetAssertionOptions
            {
                dwVersion = WebAuthn.GetAssertionOptionsVersion4,
                dwTimeoutMilliseconds = request.TimeoutMilliseconds,
                dwAuthenticatorAttachment = WebAuthn.AttachmentAny,
                dwUserVerificationRequirement = request.UserVerification,
                pCancellationId = cancellation == Guid.Empty ? null : &cancellation,
                pAllowCredentialList = request.Allow.Length > 0 ? &list : null,
            };
            WebAuthn.Assertion* assertion = null;
            var hr = WebAuthn.WebAuthNAuthenticatorGetAssertion(owner, rpId, &data, &options, &assertion);
            try
            {
                if (hr < 0 || assertion is null) return Refused(hr, creating: false);
                return new PasskeyResult(PasskeyOutcome.Succeeded, PasskeyJson.Authentication(
                    Bytes(assertion->Credential.pbId, assertion->Credential.cbId),
                    clientData,
                    Bytes(assertion->pbAuthenticatorData, assertion->cbAuthenticatorData),
                    Bytes(assertion->pbSignature, assertion->cbSignature),
                    Bytes(assertion->pbUserId, assertion->cbUserId)));
            }
            finally
            {
                if (assertion is not null) WebAuthn.WebAuthNFreeAssertion(assertion);
            }
        }
    }

    /// <summary>An id the API cancels a ceremony by, or none where the system's API is older than cancellation
    /// (version 1), whose ceremony then runs to its end or its timeout.</summary>
    private static Guid CancellationId()
    {
        try
        {
            Guid made;
            return WebAuthn.WebAuthNGetCancellationId(&made) < 0 ? Guid.Empty : made;
        }
        catch (EntryPointNotFoundException)
        {
            return Guid.Empty;
        }
    }

    private static PasskeyResult Refused(int hr, bool creating)
    {
        var name = WebAuthn.WebAuthNGetErrorName(hr);
        return new PasskeyResult(OutcomeOf(name is null ? null : new string(name), creating), null);
    }

    private static byte[] Bytes(byte* data, uint length) =>
        data is null || length == 0 ? [] : new ReadOnlySpan<byte>(data, (int)length).ToArray();

    private static uint ReadApiVersion()
    {
        if (!OperatingSystem.IsWindows() || !NativeLibrary.TryLoad("webauthn.dll", out var library)) return 0;
        try
        {
            return NativeLibrary.TryGetExport(library, "WebAuthNGetApiVersionNumber", out _)
                ? WebAuthn.WebAuthNGetApiVersionNumber()
                : 0;
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }

    /// <summary>The prompt's owner in this process now, by <see cref="OwnerOf"/>'s rule.</summary>
    internal static IntPtr OwnerWindow()
    {
        var process = (uint)Environment.ProcessId;
        var front = Win32.GetForegroundWindow();
        var frontIsOurs = front != IntPtr.Zero && Win32.GetWindowThreadProcessId(front, out var owner) != 0
            && owner == process;
        if (frontIsOurs) return front;
        var found = new FoundWindow { Process = process };
        _ = Win32.EnumWindows(&VisibleWindowOf, (nint)(&found));
        return OwnerOf(front, frontIsOurs, found.Window, Win32.GetShellWindow(), Win32.GetDesktopWindow());
    }

    /// <summary>
    /// The prompt's owner: the window in front when it is this app's, as it is when a press starts the ceremony, or
    /// else one of this app's visible windows, or else, for a process with no window of its own, the window in front.
    /// Never the <paramref name="shell"/>'s window or the <paramref name="desktop"/>: the API opens its prompt over
    /// either and then ignores the cancellation, leaving the prompt on the screen (measured, #1020). With no other
    /// window the owner is none, which the API refuses before it prompts.
    /// </summary>
    internal static IntPtr OwnerOf(IntPtr front, bool frontIsOurs, IntPtr ourVisible, IntPtr shell, IntPtr desktop) =>
        frontIsOurs ? front
        : ourVisible != IntPtr.Zero ? ourVisible
        : front == shell || front == desktop ? IntPtr.Zero
        : front;

    /// <summary>What <see cref="VisibleWindowOf"/> looks for and what it found.</summary>
    private struct FoundWindow
    {
        public uint Process;
        public IntPtr Window;
    }

    [UnmanagedCallersOnly]
    private static int VisibleWindowOf(IntPtr window, nint state)
    {
        var found = (FoundWindow*)state;
        if (!Win32.IsWindowVisible(window) || Win32.GetWindowThreadProcessId(window, out var process) == 0
            || process != found->Process)
            return 1;
        found->Window = window;
        return 0;
    }

    /// <summary>
    /// A <c>WEBAUTHN_CREDENTIAL_LIST</c> over the credentials a relying party names, kept in unmanaged memory for as long
    /// as the call that reads it, and freed after.
    /// </summary>
    private sealed class CredentialListBuffer : IDisposable
    {
        private readonly IntPtr _memory;

        public CredentialListBuffer(PasskeyJson.Known[] credentials, char* credentialType)
        {
            var bytes = 0;
            foreach (var credential in credentials) bytes += credential.Id.Length;
            var size = credentials.Length * (sizeof(WebAuthn.CredentialEx) + sizeof(IntPtr)) + bytes;
            _memory = size == 0 ? IntPtr.Zero : Marshal.AllocHGlobal(size);
            var entries = (WebAuthn.CredentialEx*)_memory;
            var pointers = (WebAuthn.CredentialEx**)(entries + credentials.Length);
            var ids = (byte*)(pointers + credentials.Length);
            for (var i = 0; i < credentials.Length; i++)
            {
                var id = credentials[i].Id;
                id.CopyTo(new Span<byte>(ids, id.Length));
                entries[i] = new WebAuthn.CredentialEx
                {
                    dwVersion = WebAuthn.CredentialExVersion,
                    cbId = (uint)id.Length,
                    pbId = ids,
                    pwszCredentialType = credentialType,
                    dwTransports = credentials[i].Transports,
                };
                pointers[i] = &entries[i];
                ids += id.Length;
            }
            List = new WebAuthn.CredentialList { cCredentials = (uint)credentials.Length, ppCredentials = pointers };
        }

        public WebAuthn.CredentialList List { get; }

        public void Dispose()
        {
            if (_memory != IntPtr.Zero) Marshal.FreeHGlobal(_memory);
        }
    }
}
