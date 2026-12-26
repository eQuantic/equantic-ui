using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What eqc says a component carries that no assembly could (#2958): the members a project other than the component's
/// declares, or all of them where the component's own project ran no source generator. The build writes it beside the bundle
/// (<see cref="HydrationFile"/>), for the server.
/// </summary>
/// <param name="Assembly">The assembly that declares the component.</param>
/// <param name="Name">The component, by the name the runtime gives its type.</param>
/// <param name="Members">The members. One with none was read, and has nothing more that crosses.</param>
internal sealed record DescribedComponent(string Assembly, string Name, IReadOnlyList<DescribedMember> Members);
