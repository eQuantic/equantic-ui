using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design.Tests;

/// <summary>Property options a host adds: two greetings for any <c>string</c>, a type the engine offers nothing for.</summary>
internal sealed class GreetingOptions : IPropertyOptions
{
    public string[]? For(PropertyContext context) =>
        context.Type.SpecialType == SpecialType.System_String
            // A value from the scope as well as from the type: the local the construction can see.
            ? ["\"Hello\"", "\"World\"", .. context.Model.LookupSymbols(context.Construction.SpanStart)
                .OfType<ILocalSymbol>().Where(local => local.Type.SpecialType == SpecialType.System_String)
                .Select(local => local.Name)]
            : null;
}
