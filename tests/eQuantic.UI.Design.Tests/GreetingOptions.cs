using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design.Tests;

/// <summary>Property options a host adds: two greetings for any <c>string</c>, a type the engine offers nothing for.</summary>
internal sealed class GreetingOptions : IPropertyOptions
{
    public string[]? For(ITypeSymbol type, SemanticModel model) =>
        type.SpecialType == SpecialType.System_String ? ["\"Hello\"", "\"World\""] : null;
}
