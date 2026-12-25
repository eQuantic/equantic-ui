using eQuantic.UI.Compiler.CodeGen;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What the app registers in its container for the SDK's own capabilities, and which of it answers in the browser (#2967). The
/// SDK registers an answer of its own for each with a <c>TryAdd…</c>, so an app that registers its class
/// (<c>AddSingleton&lt;IAppStorage, NotesStorage&gt;()</c>) replaces it. That held on the server and on Photon, and the browser
/// went on answering with its own class: one line of <c>Program.cs</c> meant two things.
/// <para>
/// The class the app registers answers in the browser too, unless it is <c>[ServerOnly]</c>: a storage kept in the person's
/// session is the server's answer, and the browser's own class answers there. A class that is neither is compiled for the
/// browser as any other the browser reaches, so one that reads a file fails the build where it reads it.
/// </para>
/// <para>
/// A registration the browser cannot repeat is left out where the build knows nothing of what it hands out (a package's class, a
/// factory that says no more than the interface), and is refused where it knows: a class of the app's behind a factory or an
/// instance, two classes, a <c>TryAdd…</c> whose turn beside <c>AddUI</c> cannot be read. Left to the browser's own class, each of
/// those would be the app's answer on the server and another one in the browser, with nothing said.
/// </para>
/// </summary>
internal sealed class CapabilityRegistrations
{
    /// <summary>The method that registers the SDK's own answers, and the class that declares it.</summary>
    internal const string AddUI = nameof(AddUI);
    internal const string AddUIHome = "eQuantic.UI.Server.UIExtensions";

    /// <summary>An app that registers nothing for a capability.</summary>
    public static readonly CapabilityRegistrations None = new([]);

    private readonly ILookup<string, CapabilityRegistration> _byKey;

    public CapabilityRegistrations(IEnumerable<CapabilityRegistration> registrations) =>
        _byKey = registrations.ToLookup(written => written.Registration.Service.Name, StringComparer.Ordinal);

    /// <summary>Whether the app registers nothing for any of them.</summary>
    public bool IsEmpty => _byKey.Count == 0;

    /// <summary>What answers each capability the app registers for, by text (<see cref="ServiceRegistrations.Fingerprint"/>).</summary>
    public IEnumerable<string> Fingerprint => _byKey.Select(same => same.Key).Order(StringComparer.Ordinal)
        .Select(key => (Key: key, Answer: Answer(key)))
        .Select(pair => $"capability|{pair.Key}|{pair.Answer.Registration?.Implementation?.ToDisplayString()}|{pair.Answer.Registration?.Lifetime}|{pair.Answer.Refusal}");

    /// <summary>What answers the capability <paramref name="key"/>, the interface's simple name, in the browser.</summary>
    public CapabilityAnswer Answer(string key)
    {
        var written = _byKey[key].Where(MayAnswer).ToList();
        // An Add… is what the container hands out whenever it runs, and a TryAdd… only where nothing was registered before it.
        var added = written.Where(registration => !registration.Registration.OnlyIfAbsent).ToList();
        var deciding = added.Count > 0 ? added : written;
        if (deciding.Count == 0) return CapabilityAnswer.TheBrowsers;

        // None the build can name: a package's class, or a factory that says no more than the interface.
        if (deciding.Find(registration => registration.HandsOut is not null)?.HandsOut is not { } @class) return CapabilityAnswer.TheBrowsers;
        if (deciding.Any(other => !IsTheSame(other.HandsOut, @class) || other.Registration.Lifetime != deciding[0].Registration.Lifetime))
            return Refused($"The app registers {key} more than once: {Described(deciding)}. Which one the container keeps depends on the "
                + "order the code runs in, which the build cannot tell, so it cannot tell what answers in the browser. Keep one, or mark "
                + "with [ServerOnly] the class that answers on the server alone.");
        if (deciding.Find(registration => registration.Registration.Crosses) is not { } crosses)
            return Refused($"The class the app registers for {key} answers in the browser too, and its registration hands the container "
                + $"something only the server can run: {Described(deciding)}. Register the class itself, "
                + $"builder.Services.AddSingleton<{key}, {@class.Name}>() (or AddScoped, AddTransient), for the browser to build it. "
                + KeepsOnTheServer(@class.Name));
        if (deciding.All(registration => registration.Turn == RegistrationTurn.Unknown && registration.Registration.OnlyIfAbsent))
            return Refused($"{Described(deciding)} registers {@class.Name} only where nothing registered {key} before it, {AddUI} "
                + "registers the SDK's own answer, and the build cannot tell which of the two runs first. Write "
                + $"Add{Method(crosses.Registration)}, which answers whichever runs first. {KeepsOnTheServer(@class.Name)}");
        return new CapabilityAnswer(crosses.Registration, null);
    }

    /// <summary>The sentence every message about a class registered for a capability ends with: the one way to have two answers.</summary>
    public static string KeepsOnTheServer(string @class) =>
        $"Mark {@class} with [ServerOnly] if it is the server's answer alone: the browser then answers as if the app registered none.";

    /// <summary>Whether a class is the app's answer to a capability in the browser, so what it cannot do there is said with the
    /// mark that keeps it on the server: the interface it is registered for, or null.</summary>
    public string? AnswersFor(INamedTypeSymbol @class) =>
        _byKey.Select(same => same.Key).Order(StringComparer.Ordinal)
            .FirstOrDefault(key => Answer(key).Registration is { Implementation: { } implementation }
                && PageRoutes.IdentityOf(implementation) == PageRoutes.IdentityOf(@class));

    /// <summary>
    /// Whether a registration takes part in the browser's answer: a class marked <c>[ServerOnly]</c> is the server's alone, by the
    /// app's own word, and a <c>TryAdd…</c> after <c>AddUI</c> registers nothing anywhere. One whose class the build cannot name
    /// takes part, since the container may hand it out on the server: alone it leaves the browser's own class answering, and
    /// beside a class of the app's it is a second answer.
    /// </summary>
    private static bool MayAnswer(CapabilityRegistration written) =>
        !(written.HandsOut is { } @class && PlainClassModule.NeverCrosses(@class))
        && !(written.Registration.OnlyIfAbsent && written.Turn == RegistrationTurn.After);

    /// <summary>One class, though the app and a referenced project may each hold a symbol of their own for it.</summary>
    private static bool IsTheSame(INamedTypeSymbol? one, INamedTypeSymbol other) =>
        one is not null && one.ContainingAssembly?.Name == other.ContainingAssembly?.Name && one.ToDisplayString() == other.ToDisplayString();

    private static CapabilityAnswer Refused(string message) => new(null, message);

    private static string Described(IEnumerable<CapabilityRegistration> written) =>
        string.Join(", ", written.Select(registration => registration.Registration.Describe()));

    private static string Method(ServiceRegistration registration) => registration.Lifetime switch
    {
        "scoped" => "Scoped",
        "transient" => "Transient",
        _ => "Singleton",
    };

    /// <summary>Reads the app's registrations of the SDK's capabilities, one at a time, with the calls of <c>AddUI</c> beside them.</summary>
    internal sealed class Reader
    {
        private readonly List<(ServiceRegistration Registration, INamedTypeSymbol? HandsOut, InvocationExpressionSyntax Call)> _written = [];
        private readonly List<InvocationExpressionSyntax> _sdks = [];

        /// <summary>A call of <c>AddUI</c>.</summary>
        public void Sdk(InvocationExpressionSyntax call) => _sdks.Add(call);

        /// <summary>A registration of a capability of the SDK's, with the class it hands out where its code says one.</summary>
        public void Add(ServiceRegistration registration, INamedTypeSymbol? handsOut, InvocationExpressionSyntax call) =>
            _written.Add((registration, handsOut, call));

        public CapabilityRegistrations Read() => _written.Count == 0
            ? None
            : new CapabilityRegistrations(_written.Select(written =>
                new CapabilityRegistration(written.Registration, written.HandsOut, TurnOf(written.Call))));

        /// <summary>
        /// Read by position in one body, where the calls run in the order they are written: a registration in another method, or
        /// in another file, runs where that method is called, which is not followed.
        /// </summary>
        private RegistrationTurn TurnOf(InvocationExpressionSyntax call)
        {
            if (_sdks.Count == 0) return RegistrationTurn.First;
            var beside = _sdks.Where(sdk => ReferenceEquals(BodyOf(sdk), BodyOf(call))).ToList();
            return beside.Count == 0 ? RegistrationTurn.Unknown
                : beside.Any(sdk => PlaceOf(sdk) < PlaceOf(call)) ? RegistrationTurn.After
                : RegistrationTurn.First;
        }

        /// <summary>Where the call itself stands: a chain of calls starts where its first one does, so the arguments place it.</summary>
        private static int PlaceOf(InvocationExpressionSyntax call) => call.ArgumentList.SpanStart;

        private static SyntaxNode BodyOf(SyntaxNode node) => node.Ancestors().First(ancestor => ancestor is
            BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax
            or AccessorDeclarationSyntax or CompilationUnitSyntax);
    }
}
