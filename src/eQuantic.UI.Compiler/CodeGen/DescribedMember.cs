namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>One member a <see cref="DescribedComponent"/> carries, as the server reads it. Text alone: a build keeps what it
/// compiled for the next one, and a symbol would keep the whole compilation it was read from.</summary>
/// <param name="DeclaringType">The type that declares it, by the name the runtime gives it.</param>
/// <param name="Member">The member.</param>
/// <param name="Kind">The name of its <c>HydratedMemberKind</c>.</param>
/// <param name="Projection">What the browser reads of a server value, or null for a value that crosses whole.</param>
internal sealed record DescribedMember(string DeclaringType, string Member, string Kind, string? Projection);
