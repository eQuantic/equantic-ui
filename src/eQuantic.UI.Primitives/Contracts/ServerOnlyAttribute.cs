using System;

namespace eQuantic.UI.Primitives;

/// <summary>
/// The method NEVER crosses to the client: the transpiler omits it from the TypeScript twin
/// entirely, whatever type declares it, so it may use the whole server surface (HttpClient, EF, file
/// IO) without tripping the client-boundary validation — and no trace of it ships in the bundle.
/// <para>
/// The counterpart of <see cref="ServerActionAttribute"/>, which keeps the method callable from the
/// browser through an RPC stub. Reach for ServerOnly when the SERVER calls the method itself: SSR
/// prefetch (<c>IServerPrefetch.PrefetchAsync</c>), request-time composition, background work.
/// A method the client's own code calls must NOT be ServerOnly — no twin holds it, so the build
/// refuses the call (EQ2010); make it a ServerAction instead.
/// </para>
/// <para>
/// On a CLASS it says the same of the whole type: the transpiler emits no module for it. Every
/// top-level static class and every plain class in an app is otherwise mirrored to JavaScript — a
/// Roslyn compilation service, a hosted warm-up, a repository living in the web project failed the
/// build with EQ2004 on their first server-only call, and nothing short of moving them to another
/// assembly could say "this never ships". On a COMPONENT it has no effect — the component path
/// ignores it, because a component always ships. And a class the client's code instantiates or
/// calls must not carry it, for the same reason as the method: no module is written for it, so the
/// build refuses every reference client code makes to it (EQ2010), a class derived from it included.
/// Its constants are the exception, as C# has it: one that client code or a Server Action's default
/// names is written as its value, so a secret is never a <c>const</c>. Nor is it the default value of a
/// parameter, which C# copies to the caller, nor the name of an enum's member.
/// </para>
/// <para>
/// On a STRUCT it says the same, and the compiler calls the whole rule the HOST-ONLY fence — which
/// is wider than this attribute's name. A value type in the vocabulary that only a RASTERIZER
/// consumes (<c>Matrix2D</c>, <c>RRect</c>) is host-only in exactly this sense: eqc routes the
/// namespace to the runtime by NAMESPACE, so naming one from a page compiles, emits an import, and
/// dies at hydration. Marking it moves that to the build.
/// </para>
/// <para>
/// On an INTERFACE's method it says the same of every method that implements it: a contract the server
/// calls (<c>IHandleMetadata.ConfigureMetadata</c>, <c>IServerPrefetch.PrefetchAsync</c>) says it once, and a page
/// that fulfils it writes no attribute of its own. A class's method says it so to what overrides it, and an
/// event's accessors (<c>[method: ServerOnly] event Action Saved;</c>) to those that answer them. It says so for the types
/// that take the interface alone, and where the method that answers one is another project's, which knows nothing of it, the
/// build refuses the type that takes it (EQ2019).
/// </para>
/// <para>
/// On a LOCAL FUNCTION or a LAMBDA, which C# takes it on, the build refuses it (EQ2019): the code around one crosses
/// and runs it, so there is no method to leave out. Its code goes into a method marked so. A component's <c>Build</c> is
/// refused with it (EQ2019), marked or answering a marked one: the browser draws the component with it.
/// </para>
/// <para>
/// On an OPERATOR it fences the operator alone, which is a shape worth stating because the failure
/// is silent rather than loud: JavaScript cannot overload one, so <c>a + b</c> on two framework
/// values emits JavaScript's own <c>+</c>. A twin that IS a primitive (<c>SizeValue</c>,
/// <c>Index</c>) passes the value through and the answer is right; a twin that is an OBJECT
/// concatenates it into a string, or answers NaN, in a page that compiled and shipped.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class ServerOnlyAttribute : Attribute
{
}
