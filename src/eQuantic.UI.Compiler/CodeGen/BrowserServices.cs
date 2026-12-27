using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The key a resolution in the browser names, and the one writer of it (#1335). Every place the
/// browser resolves a service writes its key here: a component's constructor dependency, a
/// <c>GetService&lt;T&gt;()</c> on any receiver, <c>CapabilityScope.Resolve&lt;T&gt;()</c>.
/// <para>
/// A key whose service the app registered (<see cref="ServiceRegistrations"/>) is written as
/// <c>$eq.services.provide('IWalletLedger', () =&gt; new WalletLedger(), 'singleton')</c>, which
/// registers the implementation when nothing has yet and answers the key, so the resolution around
/// it reads <c>$eq.services.resolve($eq.services.provide(…))</c>. EVERY site carries it, and that is
/// what makes the order of resolution irrelevant: whichever module resolves the service first
/// registers it, and every later one finds the same singleton. A registration written in one module
/// that boots first would have left the others depending on which page the browser opened.
/// </para>
/// <para>
/// A capability of the SDK's that a browser has is written the same way, with the class of the runtime that
/// answers it (<see cref="ConversionContext.Capabilities"/>, #2340): <c>provide('ICamera', () =&gt; new $WebCamera(),
/// 'singleton')</c>. The page's module imports that class (<see cref="BrowsersClass"/>), and a page that asks for no camera
/// downloads none. Where the app registers a class of its own for the capability (<see cref="CapabilityRegistrations"/>,
/// #2967), that class is the one written, unless it is <c>[ServerOnly]</c>.
/// </para>
/// <para>
/// The implementation is built as the container builds it: its widest public constructor, with each
/// dependency resolved the same way. Naming it in the output imports it, so it crosses as any type a
/// page reaches does, and the client boundary judges it where it is compiled: a class that reads a
/// file fails the build there, never at hydration.
/// </para>
/// </summary>
internal static class BrowserServices
{
    /// <summary>
    /// The key of <paramref name="service"/>, written for a resolution at <paramref name="at"/>.
    /// </summary>
    /// <param name="key">The interface's simple name, which the registry is keyed by.</param>
    /// <param name="service">The interface, when the site's model knows it.</param>
    /// <param name="requiredBy">The type that cannot work without the service (a constructor
    /// parameter that is not nullable), or null where its absence is an answer.</param>
    /// <param name="at">The resolution, where a diagnostic about it points.</param>
    /// <param name="context">The conversion, which carries the registrations and takes the
    /// diagnostics and the names the output introduces.</param>
    /// <param name="mayBePassed">Whether someone draws the type that needs it, and could pass the service were its
    /// interface a value (<c>[NotAService]</c>): a component that is no page. The container alone builds a page and a
    /// service, so there the mark would change nothing, and the diagnostic does not name it.</param>
    public static string Key(string key, ITypeSymbol? service, string? requiredBy, SyntaxNode at, ConversionContext context,
        bool mayBePassed = false) =>
        KeyOf(key, service, requiredBy, new Asking(at, context, [], null), mayBePassed);

    /// <summary>
    /// The registration of the class the app registers for a capability of the SDK's, <c>$eq.services.provide('IConsent',
    /// () =&gt; new ShopConsent(), 'singleton')</c>, or null where the browser's own class answers it: what a module runs as
    /// it loads for a component of the library that asks (<see cref="AppCapabilities"/>).
    /// </summary>
    public static string? AppsAnswer(string key, SyntaxNode at, ConversionContext context) =>
        AppsAnswer(key, new Asking(at, context, [], null));

    private static string? AppsAnswer(string key, Asking asking)
    {
        var answer = asking.Context.AppServices.Capabilities.Answer(key);
        if (answer.Refusal is { } refusal) (asking with { AnswersACapability = null }).Refuse(refusal);
        return answer.Registration is { Implementation: { } implementation } registration
            ? Provided(key, implementation, registration.Lifetime, asking with { AnswersACapability = implementation })
            : null;
    }

    private static string KeyOf(string key, ITypeSymbol? service, string? requiredBy, Asking asking, bool mayBePassed = false)
    {
        var context = asking.Context;
        var name = key;
        // The class the app registers answers a capability of the SDK's whether or not the browser has a class of its own for it:
        // the secrets, which no browser keeps, are the app's to answer.
        if (IsTheSdks(service) && AppsAnswer(key, asking) is { } theApps) return theApps;
        if (context.Capabilities.TryGetValue(key, out var realization))
        {
            // A capability of the SDK's is answered by the class the app registers for it, and by the browser's own where it
            // registers none, or one that answers on the server alone (a storage kept in the person's session): the class that
            // answers is written here, as an app's own service is, so the page's module imports it and no other page does.
            if (IsTheSdks(service))
            {
                var browsers = BrowsersClass(realization);
                context.UsedRuntimeTypes.Add(browsers);
                return Registered(context, name, $"new {browsers}()", "singleton");
            }
            // The app's own interface of that name is another service, and the registry is keyed by the simple name: it is
            // asked for by its full one, so a page that takes each is never handed the other's. The full one starts at the root: a type
            // in no namespace is displayed by its simple name, which is the SDK's key again.
            name = service!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }
        var registrations = context.AppServices;
        if (!registrations.WasRead) return $"'{name}'";

        if (registrations.Find(key) is { Implementation: { } implementation } registration)
            return Provided(name, implementation, registration.Lifetime, asking) ?? $"'{name}'";

        // Nothing the browser can build. Where the component declared it cannot work without one,
        // that is a page that fails at hydration, and the build says so now. A service of the SDK is
        // the runtime's to provide, and one from a package is out of the build's sight. What answers a capability of the SDK's
        // is judged against both: the browser answered before the app registered its class, and goes on answering where the
        // class stays on the server.
        if (requiredBy is not null && service is not null)
        {
            if (registrations.IsTheAppsToRegister(service))
                asking.Refuse(Missing(key, requiredBy, registrations.All(key), mayBePassed));
            else if (asking.AnswersACapability is not null)
                asking.Refuse($"{requiredBy} needs {key}, which no browser has.");
        }
        return $"'{name}'";
    }

    /// <summary>
    /// <c>$eq.services.provide('IWalletLedger', () =&gt; new WalletLedger(), 'singleton')</c>, or null when the browser cannot
    /// build the class, which it has reported.
    /// </summary>
    private static string? Provided(string name, INamedTypeSymbol implementation, string lifetime, Asking asking)
    {
        // A registration that needs itself, through any number of others, has no first instance.
        if (!asking.Building.Add(name))
        {
            asking.Refuse($"{Said(name)} cannot be built in the browser: its registration depends on itself through "
                + $"{string.Join(" → ", asking.Building.Append(name).Select(Said))}.");
            return null;
        }
        var construction = Construction(implementation, Said(name), asking);
        asking.Building.Remove(name);
        return construction is null ? null : Registered(asking.Context, name, construction, lifetime);
    }

    /// <summary>A registration as the browser runs it, <c>$eq.services.provide('ICamera', () =&gt; new $WebCamera(), 'singleton')</c>:
    /// the one place it is written.</summary>
    private static string Registered(ConversionContext context, string name, string construction, string lifetime)
    {
        context.UsedHelpers.Add(Eq.Import);
        return $"{Eq.ProvideService}('{name}', () => {construction}, '{lifetime}')";
    }

    /// <summary>The key as a message names it: a full name starts at the root in the registry alone.</summary>
    private static string Said(string name) => name.StartsWith("global::", StringComparison.Ordinal) ? name["global::".Length..] : name;

    /// <summary>One resolution, through every class its construction builds.</summary>
    /// <param name="At">The resolution, where a diagnostic about it points.</param>
    /// <param name="Context">The conversion the output is written in.</param>
    /// <param name="Building">The services being built, for one that needs itself.</param>
    /// <param name="AnswersACapability">The class the app registers for a capability of the SDK's, when that is what is being
    /// built: whatever keeps it out of the browser, the browser has an answer of its own, and the message says so.</param>
    private sealed record Asking(SyntaxNode At, ConversionContext Context, HashSet<string> Building, INamedTypeSymbol? AnswersACapability)
    {
        /// <summary>What leaves the class on the server, after the reason of a refusal: nothing for a service of the app's own.</summary>
        private string Remedy => AnswersACapability is { } registered ? " " + CapabilityRegistrations.KeepsOnTheServer(registered.Name) : "";

        public void Refuse(string message) => Context.Report(At, ConversionSeverity.Error, "EQ2116", message + Remedy);

        /// <summary>Whether no module of <paramref name="type"/> could load in the browser, which is reported here.</summary>
        public bool RefusesKeptOut(INamedTypeSymbol type) => type.ReportIfKeptOut(At, Context, Remedy);
    }

    /// <summary>
    /// The name a module knows the browser's class <paramref name="realization"/> by, <c>$WebCamera</c>: it is imported as
    /// <c>WebCamera as $WebCamera</c> (<see cref="RuntimeImports"/>). The app never wrote that class's name, so nothing keeps
    /// it from having one of its own called so, a page <c>WebCamera</c> that takes <c>ICamera</c> among them, and no C# name
    /// holds a <c>$</c>.
    /// </summary>
    internal static string BrowsersClass(string realization) => "$" + realization;

    /// <summary>Whether the interface is the SDK's, as far as the site's model knows: an app's own of the same simple name
    /// (an <c>IClock</c> of its domain) is not what the browser answers. A name the model cannot bind is taken at its word.</summary>
    private static bool IsTheSdks(ITypeSymbol? service) =>
        service is not INamedTypeSymbol { TypeKind: not TypeKind.Error } named || named.ContainingAssembly?.IsSdk() == true;

    /// <summary>
    /// <c>new Implementation(…)</c> as the container builds it, or null when the browser cannot,
    /// which it has reported. The widest public constructor is the one the container takes, and each
    /// of its dependencies is resolved here as any other.
    /// </summary>
    private static string? Construction(INamedTypeSymbol implementation, string key, Asking asking)
    {
        var context = asking.Context;
        if (ServiceRegistrations.HasTiedConstructors(implementation))
        {
            // .NET's container refuses to choose between two constructors it could equally use.
            asking.Refuse($"{key} cannot be built in the browser: {implementation.Name} has two public constructors that take "
                + "the most parameters, and the container cannot choose between them. Keep one.");
            return null;
        }
        if (asking.RefusesKeptOut(implementation)) return null;
        var constructor = ServiceRegistrations.ConstructorOf(implementation);
        if (constructor is null)
        {
            asking.Refuse($"{key} cannot be built in the browser: {implementation.Name} has no public constructor.");
            return null;
        }

        var arguments = new List<string>();
        foreach (var parameter in constructor.Parameters)
        {
            // An interface is a service, and so is a class the app registers under itself
            // (`AddSingleton<LedgerOptions>()`), which the container hands out as it does any other.
            if (CapabilityRule.IsCapability(parameter.Type)
                || context.AppServices.Find(parameter.Type.Name) is { Implementation: not null })
            {
                var dependency = KeyOf(parameter.Type.Name, parameter.Type,
                    CapabilityRule.IsRequired(parameter) ? implementation.Name : null, asking);
                arguments.Add($"{Eq.ResolveService}({dependency})");
            }
            else if (parameter.HasExplicitDefaultValue || parameter.IsParams)
            {
                // Its own default, which the twin's parameter carries.
                arguments.Add("undefined");
            }
            else
            {
                asking.Refuse($"{key} cannot be built in the browser: {implementation.Name}'s constructor takes "
                    + $"{parameter.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)} {parameter.Name}, "
                    + "which no container provides. Give it a default, or take it as a service of the app's.");
                return null;
            }
        }
        while (arguments.Count > 0 && arguments[^1] == "undefined") arguments.RemoveAt(arguments.Count - 1);

        var twin = implementation.TwinReference();
        (implementation.IsRuntimeProvided() ? context.UsedRuntimeTypes : context.UsedAppTypes).Add(twin);
        // And a write of it, recorded, so the import of a referenced project's class is found by what wrote it (#830).
        context.WrittenTwins.Wrote(implementation);
        return $"new {twin}({string.Join(", ", arguments)})";
    }

    /// <summary>The message for a service a component cannot work without and the browser cannot
    /// build: what was found, if anything, and the line to write.</summary>
    private static string Missing(string key, string requiredBy, IReadOnlyList<ServiceRegistration> found, bool mayBePassed)
    {
        var write = $"builder.Services.AddSingleton<{key}, TImplementation>() (or AddScoped, AddTransient)";
        if (found.Count == 0)
            return $"{requiredBy} needs {key} in the browser, and the app registers none. Register it in Program.cs with "
                + $"{write}, and the browser builds the same class; or declare the parameter as {key}? if {requiredBy} "
                + "can work without it"
                + (mayBePassed ? $"; or, where whoever draws {requiredBy} passes one, mark {key} with [NotAService]." : ".");
        if (found.Select(registration => registration.Service).Distinct(SymbolEqualityComparer.Default).Count() > 1)
            return $"{requiredBy} needs {key} in the browser, and the app declares more than one interface of that name: "
                + $"{string.Join(", ", found.Select(registration => registration.Describe()))}. The browser's container is keyed "
                + "by the interface's name, so the two cannot both be resolved there. Rename one.";
        if (found.All(registration => !registration.Crosses))
            return $"{requiredBy} needs {key} in the browser, and its registration hands the container something only the "
                + $"server can run: {string.Join(", ", found.Select(registration => registration.Describe()))}. Register the "
                + $"class itself, {write}, for the browser to build it.";
        return $"{requiredBy} needs {key} in the browser, and the app registers it more than once: "
            + $"{string.Join(", ", found.Select(registration => registration.Describe()))}. Which one the container keeps "
            + "depends on the order the code runs in, which the build cannot tell. Keep one registration.";
    }
}
