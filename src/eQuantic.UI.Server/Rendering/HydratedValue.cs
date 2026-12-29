namespace eQuantic.UI.Server.Rendering;

/// <summary>
/// One value of a <see cref="HydrationContract"/>: the name the twin reads it by, how to read it off the
/// live component, what of it crosses (<c>null</c> for all of it), and the type the member is declared
/// as, which a projection's reads are bound against as C# binds them.
/// </summary>
/// <param name="Name">The twin's name for the value.</param>
/// <param name="Read">Reads it off the live component.</param>
/// <param name="Projection">What of it crosses, or null for all of it.</param>
/// <param name="Declared">The member's type, as the component closes it.</param>
/// <param name="Open">The type the component's definition declares the member as, where that names a type parameter of its own, the
/// <c>List&lt;T&gt;</c> of a <c>Feed&lt;T&gt;</c>, and null for every other. The browser has one class for every closing, whose map
/// cannot say what a <c>T</c> is, so the server says it beside each value (<see cref="Json.HeldValueConverter"/>).</param>
internal sealed record HydratedValue(string Name, Func<object, object?> Read, string? Projection, Type Declared, Type? Open);
