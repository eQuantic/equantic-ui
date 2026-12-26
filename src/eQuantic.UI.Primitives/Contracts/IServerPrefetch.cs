namespace eQuantic.UI.Primitives;

/// <summary>
/// SERVER DATA for the first render: a page — or any component the page composes — declares the
/// data it needs, the SSR pipeline awaits it BEFORE drawing the tree, and the values the prefetch
/// stores travel to the browser so hydration sees exactly what the server rendered — the markup
/// carries real numbers for crawlers and the client never flashes an empty state.
/// <para>
/// ANY COMPONENT, and that sentence used to be a promise the pipeline did not keep. Only the root of
/// the route was asked and only its fields travelled, so a header composed into every route drew the
/// right value during SSR and blanked the moment hydration rebuilt it — `curl` returned perfect
/// HTML and only a browser showed the loss. The traversal below is what makes the sentence true.
/// </para>
/// <para>
/// HOW IT REACHES YOU: the drawing is the discovery — it names every component it expands — and the
/// prefetches it found are then awaited ONE AT A TIME, because they are all handed the request's
/// service provider and a scoped dependency (an EF DbContext, the ordinary case) is not safe for two
/// of them at once. The drawing runs again with the values restored, and repeats while it keeps
/// finding components it has not asked: a page that loads a list and then composes one component per
/// row creates prefetchers that did not exist when the first round looked.
/// </para>
/// <para>
/// The payload names each component by where it stands, the tree, its type and the slots from the
/// tree's root down to it, and the client reads the same position as it builds, so each component is
/// handed back its own fields whatever order either side built in. A tree that
/// somehow differs between the two sides leaves a component with its DEFAULTS rather than another
/// component's data: the type in the key has to match before anything is written, and it is the
/// type's full name, so two components called <c>Row</c> from different namespaces are two types.
/// A component the
/// DATA replaced — your page loads, and composes a different row at the same position — is
/// recognised as a different component and asked for its own data rather than handed the previous
/// one's, as long as what distinguishes the two is a field this can compare: a string, a number, an
/// enum, any value type. Two rows told apart only by an object you pass them cannot be distinguished
/// here, so give such a component something comparable if its position is data-driven.
/// </para>
/// <para>
/// WHAT WAS LOADED STAYS WITH ITS COMPONENT. The place names the data while the browser's first tree is
/// still the server's. From then on the element that took it keeps it, so in a list the page changes give
/// each component that loads a <see cref="VisualNode.Key"/>: the key moves the data with the component.
/// Without one, a stateless component is known by its arguments, and one the server never drew shows what
/// its place holds beside them. With one it has only its defaults, since the browser cannot run its
/// prefetch. A value the parent hands is always the parent's (#2677). A test that draws a page through
/// <c>ComponentTester</c> keeps the data by the same rule (#2726).
/// </para>
/// <para>
/// The implementation is SERVER-ONLY, and the contract says it: the transpiler omits it from
/// the client bundle with no attribute of the component's own, and it may use the whole server surface (HttpClient, EF, the request's
/// services). Store results in ordinary FIELDS — those are what the hydration payload carries, by
/// field name within the component's entry, into the identical fields of the transpiled twin. A
/// field declared on a BASE class travels too, private ones included.
/// </para>
/// <example>
/// <code>
/// public sealed class HomePage : StatelessComponent, IServerPrefetch
/// {
///     private PackageStats _stats = PackageStats.Empty;
///
///     public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
///         => _stats = await services.GetRequiredService&lt;IPackageStats&gt;().LoadAsync(cancellationToken);
///
///     public override VisualNode Build(ComponentContext context) => new HeroSection(_stats);
/// }
/// </code>
/// </example>
/// <para>
/// A STATEFUL SECTION IS DRAWN WITH WHAT ITS PAGE LOADED. The example's <c>HeroSection</c> may be a
/// <see cref="StatefulComponent"/>: the page is built before its prefetch runs and again after it, and
/// while the server loads a page's data a position keeps only a component that loads data itself
/// (<see cref="BuildOwner.KeepsInstance"/>), so the section is built again with <c>_stats</c> as loaded,
/// the instance the browser builds from the same data. It kept the first one, with
/// <c>PackageStats.Empty</c>, and the served page showed that (#1776).
/// </para>
/// <para>
/// EVERY FIELD IS PUBLIC. The payload is written into the served HTML, so a value a prefetch stores
/// is readable by anyone who views the page source — it is not "server data" once it lands in a
/// field. Load what the page DISPLAYS, and nothing else: an access token used to fetch, the
/// connection string behind the query, the internal id you only needed while loading.
/// </para>
/// <para>
/// A secret belongs in neither place. A <c>[ServerAction]</c> runs on the server and may USE one —
/// read a token, open a connection, call an API with it — but its return value is serialized to the
/// browser exactly as a field is, so return the ANSWER and never the secret that produced it. The
/// rule is the same on both sides: what crosses is what the page may show.
/// </para>
/// <para>
/// What does NOT travel is a DEPENDENCY: a field whose type is an interface from outside
/// <c>System</c>, which the client resolves for itself. The <c>System</c> exclusion is deliberate
/// and not a detail — <c>IReadOnlyList&lt;T&gt;</c> is how a component RECEIVES its items, so
/// skipping every interface would delete state rather than protect anything.
/// </para>
/// <para>
/// Neither does an OBJECT EACH SIDE MAKES for itself: a node, the navigator, a form's or an editor's controller, or
/// another object of the SDK that works with what it keeps to itself. The browser starts with the one its own code makes,
/// so filling one in here fails the build (EQ2117): keep what was loaded in a field of its own, and hand it over in
/// <c>Build</c>, which the server runs before the prefetch too (#2771).
/// </para>
/// <para>
/// Everything else that CAN be written travels, including a <c>string</c> nobody meant to publish.
/// A null, a delegate, and a value that fails to serialize are left out — but read that as what it
/// is, a robustness rule so one field cannot empty the payload. It is NOT a protection: never rely
/// on a value being unserializable to keep it off the page.
/// </para>
/// <para>
/// Native fence: Photon hosts render locally, so nothing prefetches for them — a native shell loads
/// its data before constructing the tree (the same data, an explicit call).
/// </para>
/// </summary>
[NotAService]
public interface IServerPrefetch
{
    /// <summary>Loads this component's server data. Runs once per request, on the server alone, before the build that is served and
    /// after the one that found the component, where a build did: nothing of it reaches the browser.</summary>
    [ServerOnly]
    Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken);
}
