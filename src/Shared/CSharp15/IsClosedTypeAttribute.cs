namespace System.Runtime.CompilerServices;

/// <summary>
/// The mark the compiler writes on a C# 15 <c>closed</c> class, whose subtypes are the ones its own
/// assembly declares. .NET 10 does not declare it, so a project of the SDK that declares a closed type
/// compiles this copy, internal, by setting <c>EqCSharp15Types</c> (Directory.Build.props, #2018).
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
internal sealed class IsClosedTypeAttribute : Attribute;
