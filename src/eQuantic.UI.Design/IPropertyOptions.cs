namespace eQuantic.UI.Design;

/// <summary>
/// The values a property may take, for a type the engine offers nothing for. Consulted after an enum's members and
/// before the siblings of a static scale, in registration order, and the first answer that is not null is the one
/// the property panel shows. Registered as <c>services.AddSingleton&lt;IPropertyOptions, MyOptions&gt;()</c>.
/// </summary>
public interface IPropertyOptions
{
    /// <summary>
    /// The values for the property <paramref name="context"/> describes, each as the C# the panel writes into the
    /// file, or null when this source has none. The context carries the construction, so the values may depend on
    /// what is in scope where it is written.
    /// </summary>
    string[]? For(PropertyContext context);
}
