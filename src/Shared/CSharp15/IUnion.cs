#nullable enable
namespace System.Runtime.CompilerServices;

/// <summary>
/// What a C# 15 <c>union</c> is to the compiler: a value of one of its case types, read through
/// <see cref="Value"/>. .NET 10 does not declare it, so a project of the SDK that declares a union
/// compiles this copy, internal, by setting <c>EqCSharp15Types</c> (Directory.Build.props says why,
/// #2018). Internal on purpose: no public type is added, and a contract assembly shows no union to an
/// app (<c>ContractSurfaceLanguageTests</c>). It goes the day the runtime the SDK targets declares it.
/// </summary>
internal interface IUnion
{
    /// <summary>The case the union holds.</summary>
    object? Value { get; }
}
