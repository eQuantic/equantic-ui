using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What the app registered in its container, read from its source: the registrations the browser
/// repeats in its own container, so a component that takes an app's service through its constructor
/// gets one there as it does on the server and on Photon (#1335).
/// <para>
/// The developer writes the ordinary .NET registration, <c>builder.Services.AddSingleton&lt;IWalletLedger,
/// WalletLedger&gt;()</c>, once, in <c>Program.cs</c>. The server's container hands the service out from
/// it, and this reads the same line for the browser. Nothing crosses because it is registered: a
/// registration crosses where browser code RESOLVES its service (<see cref="CodeGen.BrowserServices"/>),
/// so an app's server-only services (a repository over a database, a mail sender) are never compiled for
/// the browser.
/// </para>
/// <para>
/// An app's OWN interfaces, declared in the app's source or a referenced project's, and those that say no host
/// provides them (<c>[NotAService]</c>, <c>ITextInputFormatter</c> among the SDK's). What the app registers for the
/// SDK's capabilities (<c>IClock</c>, <c>IAppStorage</c>) is read apart (<see cref="Capabilities"/>, #2967), since the
/// browser has an answer of its own for each. An interface from a package names nothing the browser could build.
/// </para>
/// <para>
/// And the pages the container builds, routed by <c>app.MapPage&lt;T&gt;(…)</c> in the same sources (<see cref="PageRoutes"/>).
/// </para>
/// </summary>
internal sealed class ServiceRegistrations
{
    /// <summary>A build that read no registration: a source compiled alone, the playground's.</summary>
    public static readonly ServiceRegistrations None =
        new(new Dictionary<string, List<ServiceRegistration>>(), CapabilityRegistrations.None, [], _ => false);

    private const string ServiceCollectionExtensions = "Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";
    private const string DescriptorExtensions = "Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions";

    private readonly Dictionary<string, List<ServiceRegistration>> _byKey;
    private readonly HashSet<string> _routed;
    private readonly Func<string, bool> _isSourceOfTheBuild;

    private ServiceRegistrations(Dictionary<string, List<ServiceRegistration>> byKey, CapabilityRegistrations capabilities,
        HashSet<string> routed, Func<string, bool> isSourceOfTheBuild)
    {
        _byKey = byKey;
        Capabilities = capabilities;
        _routed = routed;
        _isSourceOfTheBuild = isSourceOfTheBuild;
    }

    /// <summary>What the app registers for the SDK's own capabilities, and which of it answers in the browser.</summary>
    public CapabilityRegistrations Capabilities { get; }

    /// <summary>
    /// The registrations written in <paramref name="compilations"/>' files that
    /// <paramref name="isSourceOfTheBuild"/> claims: the app's own and its referenced projects'. A
    /// library may register its services in an extension method the app calls (<c>AddWallet()</c>),
    /// and that is where the registration is written.
    /// </summary>
    public static ServiceRegistrations Read(IEnumerable<Compilation> compilations, Func<string, bool> isSourceOfTheBuild)
    {
        var byKey = new Dictionary<string, List<ServiceRegistration>>(StringComparer.Ordinal);
        var capabilities = new CapabilityRegistrations.Reader();
        var sources = new List<(Compilation Compilation, SyntaxTree Tree)>();
        var read = new HashSet<SyntaxTree>();
        foreach (var compilation in compilations)
        {
            foreach (var tree in compilation.SyntaxTrees)
            {
                if (!read.Add(tree) || string.IsNullOrEmpty(tree.FilePath) || !isSourceOfTheBuild(tree.FilePath)) continue;
                sources.Add((compilation, tree));
                SemanticModel? model = null;
                foreach (var invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    // The name first, which costs nothing: a model is asked only about a call that
                    // could be a registration.
                    var called = PageRoutes.NameOf(invocation);
                    if (called != CapabilityRegistrations.AddUI && LifetimeOf(called) is null) continue;
                    model ??= compilation.GetSemanticModel(tree);
                    if (model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method) continue;
                    if (called == CapabilityRegistrations.AddUI)
                    {
                        if (method.ContainingType?.ToDisplayString() == CapabilityRegistrations.AddUIHome) capabilities.Sdk(invocation);
                        continue;
                    }
                    if (Of(invocation, method, model, isSourceOfTheBuild) is not { } written) continue;
                    var (registration, handsOut) = written;
                    if (!IsTheAppsToRegister(registration.Service, isSourceOfTheBuild))
                    {
                        if (registration.Service is { TypeKind: TypeKind.Interface, ContainingAssembly: { } home } && home.IsSdk())
                            capabilities.Add(registration, handsOut, invocation);
                        continue;
                    }
                    var key = registration.Service.Name;
                    if (!byKey.TryGetValue(key, out var registrations)) byKey[key] = registrations = [];
                    registrations.Add(registration);
                }
            }
        }
        return new ServiceRegistrations(byKey, capabilities.Read(), PageRoutes.Read(sources), isSourceOfTheBuild);
    }

    /// <summary>
    /// Whether the container builds <paramref name="component"/> as a page: it carries <c>[Page]</c>, or an attribute
    /// that extends it, itself or through a base, whose attribute it inherits, or the app routes it with
    /// <c>MapPage&lt;T&gt;</c> (<see cref="PageRoutes"/>).
    /// </summary>
    public bool IsPage(INamedTypeSymbol component)
    {
        for (var holder = component; holder is not null; holder = holder.BaseType)
            foreach (var mark in holder.GetAttributes().Where(mark => ReferenceEquals(holder, component) || IsInherited(mark)))
                for (var type = mark.AttributeClass; type is not null; type = type.BaseType)
                    if (type.Name == "PageAttribute" && type.ContainingNamespace?.ToDisplayString() == "eQuantic.UI.Primitives")
                        return true;
        return _routed.Contains(PageRoutes.IdentityOf(component));
    }

    /// <summary>Whether a class derived from the one that carries <paramref name="mark"/> has it too, which the attribute's
    /// own <c>[AttributeUsage]</c>, or the nearest one it inherits, says, and C# answers yes where none does.</summary>
    private static bool IsInherited(AttributeData mark)
    {
        for (var type = mark.AttributeClass; type is not null; type = type.BaseType)
            if (type.GetAttributes().FirstOrDefault(usage => usage.AttributeClass?.ToDisplayString() == "System.AttributeUsageAttribute") is { } usage)
                return usage.NamedArguments.FirstOrDefault(argument => argument.Key == nameof(AttributeUsageAttribute.Inherited)).Value.Value is not false;
        return true;
    }

    /// <summary>Whether the build read any registration at all, which is what lets a resolution
    /// with none be called a mistake: a build that read nothing knows nothing.</summary>
    public bool WasRead => !ReferenceEquals(this, None);

    /// <summary>
    /// What the registrations say, by text, so two reads of the app's container are equal when they register
    /// the same classes for the same services with the same lifetimes: a served build takes a compile of the
    /// build before as it is only where the container it compiled against is the one it has (#2224). The pages it
    /// builds are part of it: a page's twin says how the container builds it.
    /// </summary>
    public string Fingerprint => string.Join('\n', _byKey
        .OrderBy(pair => pair.Key, StringComparer.Ordinal)
        .SelectMany(pair => pair.Value.Select(registration =>
            $"{pair.Key}|{registration.Service.ToDisplayString()}|{registration.Implementation?.ToDisplayString()}|{registration.Lifetime}|{registration.OnlyIfAbsent}"))
        .Concat(Capabilities.Fingerprint)
        .Concat(_routed.Order(StringComparer.Ordinal).Select(page => $"page|{page}")));

    /// <summary>Every registration of the service whose key is <paramref name="key"/>.</summary>
    public IReadOnlyList<ServiceRegistration> All(string key) =>
        _byKey.TryGetValue(key, out var registrations) ? registrations : [];

    /// <summary>
    /// The registration the container hands <paramref name="key"/> out by, or null when there is none
    /// or the build cannot tell which. A <c>TryAdd…</c> counts only where nothing else registers the
    /// service, which is what the container does with it. Two registrations of different classes are
    /// two answers: which one the container keeps depends on the order they run in, and code decides
    /// that, not the build.
    /// </summary>
    public ServiceRegistration? Find(string key)
    {
        var all = All(key);
        var added = all.Where(registration => !registration.OnlyIfAbsent).ToList();
        var deciding = added.Count > 0 ? added : all;
        var distinct = deciding
            .DistinctBy(registration => (registration.Service, registration.Implementation, registration.Lifetime),
                new RegistrationComparer())
            .ToList();
        return distinct.Count == 1 ? distinct[0] : null;
    }

    /// <summary>The constructor the container builds <paramref name="implementation"/> with: its widest
    /// public one. Both the construction and the names it brings read it here.</summary>
    public static IMethodSymbol? ConstructorOf(INamedTypeSymbol implementation) =>
        implementation.InstanceConstructors
            .Where(candidate => candidate.DeclaredAccessibility == Accessibility.Public)
            .OrderByDescending(candidate => candidate.Parameters.Length)
            .FirstOrDefault();

    /// <summary>Whether two public constructors share the most parameters, which .NET's container refuses
    /// to choose between.</summary>
    public static bool HasTiedConstructors(INamedTypeSymbol implementation)
    {
        var lengths = implementation.InstanceConstructors
            .Where(candidate => candidate.DeclaredAccessibility == Accessibility.Public)
            .Select(candidate => candidate.Parameters.Length)
            .ToList();
        return lengths.Count > 1 && lengths.Count(length => length == lengths.Max()) > 1;
    }

    /// <summary>Whether <paramref name="service"/> is the app's to register, so that one nobody registers is a mistake:
    /// an interface declared in source the build reads as the app's or a referenced project's, or one that says no host
    /// provides it (<c>[NotAService]</c>).</summary>
    public bool IsTheAppsToRegister(ITypeSymbol service) => IsTheAppsToRegister(service, _isSourceOfTheBuild);

    private static bool IsTheAppsToRegister(ITypeSymbol service, Func<string, bool> isSourceOfTheBuild) =>
        CapabilityRule.IsAValue(service) || IsDeclaredIn(service, isSourceOfTheBuild);

    private static bool IsDeclaredIn(ITypeSymbol type, Func<string, bool> isSourceOfTheBuild) =>
        type.OriginalDefinition.ReadDeclarations().Any(reference =>
            !string.IsNullOrEmpty(reference.SyntaxTree.FilePath) && isSourceOfTheBuild(reference.SyntaxTree.FilePath));

    /// <summary>The registry's word for the lifetime a registration method names, or null for a
    /// method that registers nothing.</summary>
    private static string? LifetimeOf(string? method) => method switch
    {
        "AddSingleton" or "TryAddSingleton" => "singleton",
        "AddScoped" or "TryAddScoped" => "scoped",
        "AddTransient" or "TryAddTransient" => "transient",
        _ => null,
    };

    /// <summary>
    /// The registration a call writes, with the class it hands out where its code says one, or null for a call that writes
    /// none: one of another method, or one that registers a class under another.
    /// </summary>
    private static (ServiceRegistration Registration, INamedTypeSymbol? HandsOut)? Of(InvocationExpressionSyntax invocation,
        IMethodSymbol method, SemanticModel model, Func<string, bool> isSourceOfTheBuild)
    {
        var owner = (method.ReducedFrom ?? method).ContainingType?.ToDisplayString();
        if (owner is not (ServiceCollectionExtensions or DescriptorExtensions)) return null;
        var lifetime = LifetimeOf(method.Name)!;

        // What follows the collection: nothing, a factory, an instance, or the types as values.
        var parameters = method.ReducedFrom is null ? method.Parameters.Skip(1).ToList() : method.Parameters.ToList();
        var arguments = method.ReducedFrom is null
            ? invocation.ArgumentList.Arguments.Skip(1).ToList()
            : invocation.ArgumentList.Arguments.ToList();

        ITypeSymbol? service;
        ITypeSymbol? implementation;
        // The class a factory or an instance hands out, which the browser cannot run and the build can still name.
        ITypeSymbol? handed = null;
        if (method.TypeArguments.Length > 0)
        {
            service = method.TypeArguments[0];
            // `AddSingleton<I, C>()` names the class; a factory or an instance in its place is code the
            // server runs, which the browser cannot.
            implementation = parameters.Count == 0
                ? method.TypeArguments[^1]
                : null;
            if (parameters.Count > 0)
                handed = method.TypeArguments is [_, { TypeKind: TypeKind.Class } second] ? second : HandedOut(arguments.LastOrDefault(), model);
        }
        else
        {
            // `AddSingleton(typeof(I), typeof(C))`: the same registration with the types as values.
            if (parameters.Count == 0 || !IsSystemType(parameters[0].Type)) return null;
            service = TypeOf(arguments.ElementAtOrDefault(0), model);
            implementation = parameters.Count == 2 && IsSystemType(parameters[1].Type)
                ? TypeOf(arguments.ElementAtOrDefault(1), model)
                : null;
            if (parameters.Count == 1) implementation = service;
            else if (implementation is null) handed = HandedOut(arguments.ElementAtOrDefault(1), model);
        }

        // Keyed by an interface, or a class registered under itself (`AddSingleton<LedgerOptions>()`),
        // which the container builds as its own implementation.
        if (service is not INamedTypeSymbol { IsUnboundGenericType: false } named
            || !(CapabilityRule.IsCapability(named)
                 || (named.TypeKind == TypeKind.Class && SymbolEqualityComparer.Default.Equals(named, implementation))))
            return null;

        var buildable = Buildable(implementation, isSourceOfTheBuild);
        return (new ServiceRegistration(named, buildable, lifetime, method.Name.StartsWith("Try", StringComparison.Ordinal),
            invocation.GetLocation()), buildable ?? Buildable(handed, isSourceOfTheBuild));
    }

    /// <summary><paramref name="type"/> as a class the browser can build: declared in source the build reads, or the SDK's own
    /// with a twin the runtime carries (<c>AddSingleton&lt;ICodeLanguage, JsonLanguage&gt;()</c>), and not abstract. Null for
    /// any other.</summary>
    private static INamedTypeSymbol? Buildable(ITypeSymbol? type, Func<string, bool> isSourceOfTheBuild) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsAbstract: false, IsUnboundGenericType: false } named
        && (named.IsRuntimeProvided() && named.HasTwin() || IsDeclaredIn(named, isSourceOfTheBuild))
            ? named
            : null;

    /// <summary>
    /// The class a factory or an instance hands the container, as far as its code says: the type of the instance, of what a
    /// lambda returns, or of what a method group does. A factory that returns more than one says none.
    /// </summary>
    private static ITypeSymbol? HandedOut(ArgumentSyntax? argument, SemanticModel model)
    {
        IReadOnlyList<ExpressionSyntax> returned = argument?.Expression switch
        {
            null => [],
            AnonymousFunctionExpressionSyntax { ExpressionBody: { } body } => [body],
            AnonymousFunctionExpressionSyntax { Block: { } block } => block
                .DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
                .OfType<ReturnStatementSyntax>().Select(statement => statement.Expression).OfType<ExpressionSyntax>().ToList(),
            var instance => [instance],
        };
        var types = returned.Select(expression => Written(expression, model))
            .Distinct(SymbolEqualityComparer.Default).ToList();
        return types is [ITypeSymbol only] ? only : null;
    }

    /// <summary>The type an expression has before the interface it is handed as converts it, or the one a method group returns.</summary>
    private static ITypeSymbol? Written(ExpressionSyntax expression, SemanticModel model)
    {
        while (expression is ParenthesizedExpressionSyntax or CastExpressionSyntax)
            expression = expression is CastExpressionSyntax cast ? cast.Expression : ((ParenthesizedExpressionSyntax)expression).Expression;
        return model.GetTypeInfo(expression).Type ?? (model.GetSymbolInfo(expression).Symbol as IMethodSymbol)?.ReturnType;
    }

    private static bool IsSystemType(ITypeSymbol type) => type.ToDisplayString() == "System.Type";

    /// <summary>The type a <c>typeof(T)</c> argument names, or null for any other argument.</summary>
    private static ITypeSymbol? TypeOf(ArgumentSyntax? argument, SemanticModel model) =>
        argument?.Expression is TypeOfExpressionSyntax typeOf ? model.GetTypeInfo(typeOf.Type).Type : null;

    /// <summary>Two registrations are one answer when they name the same service, class and lifetime.</summary>
    private sealed class RegistrationComparer : IEqualityComparer<(INamedTypeSymbol Service, INamedTypeSymbol? Implementation, string Lifetime)>
    {
        public bool Equals((INamedTypeSymbol Service, INamedTypeSymbol? Implementation, string Lifetime) x,
            (INamedTypeSymbol Service, INamedTypeSymbol? Implementation, string Lifetime) y) =>
            SymbolEqualityComparer.Default.Equals(x.Service, y.Service)
            && SymbolEqualityComparer.Default.Equals(x.Implementation, y.Implementation)
            && x.Lifetime == y.Lifetime;

        public int GetHashCode((INamedTypeSymbol Service, INamedTypeSymbol? Implementation, string Lifetime) obj) =>
            HashCode.Combine(SymbolEqualityComparer.Default.GetHashCode(obj.Service),
                obj.Implementation is null ? 0 : SymbolEqualityComparer.Default.GetHashCode(obj.Implementation), obj.Lifetime);
    }
}
