using System.Text.Json.Serialization;

namespace Microsoft.Contoso.Shop;

/// <summary>A model of an app's whose namespace begins as .NET's do: its assembly is the app's (#3166).</summary>
public sealed record Basket(string Name)
{
    /// <summary>An interface of an app's, which no argument is read as.</summary>
    public interface IPriced { }

    /// <summary>A base that names no class to build.</summary>
    public abstract record Offer;

    /// <summary>A base that names the class it is read as by a discriminator, which a page writes none of.</summary>
    [JsonDerivedType(typeof(Wrapped), "wrapped")]
    public abstract record Gift;

    public sealed record Wrapped : Gift;

    /// <summary>A collection of an app's own.</summary>
    public sealed class Many<T> : List<T>;

    /// <summary>A value that lives on the stack alone.</summary>
    public ref struct Line
    {
        public int At;
    }
}
