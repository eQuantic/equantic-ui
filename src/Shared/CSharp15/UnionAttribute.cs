namespace System.Runtime.CompilerServices;

/// <summary>
/// The mark the compiler writes on the type a C# 15 <c>union</c> declaration lowers to. .NET 10 does
/// not declare it, so a project of the SDK that declares a union compiles this copy, internal, by
/// setting <c>EqCSharp15Types</c> (Directory.Build.props, #2018).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false)]
internal sealed class UnionAttribute : Attribute;
