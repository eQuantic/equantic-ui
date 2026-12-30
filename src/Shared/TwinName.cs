namespace eQuantic.UI;

/// <summary>
/// The name a transpiled twin gives a C# name: its first character in lower case
/// (<c>FirstName</c> is <c>firstName</c>).
///
/// <para>
/// Two assemblies that cannot reference each other have to answer this identically. eqc names every
/// member it writes into a twin by it, and the hydration manifest the source generator writes names a
/// value the server sends under it, so the browser adopts the value into the member that reads it. While
/// the server guessed this for itself, an auto-property crossed as <c>Downloads</c> into a twin that
/// declares <c>downloads</c>, and never landed. So the rule is one file, linked into both.
/// </para>
/// </summary>
internal static class TwinName
{
    /// <summary>
    /// The twin's name for <paramref name="name"/>. Empty or null comes back unchanged. The verbatim
    /// escape is C#'s syntax and never part of a name, as a symbol's name already says: a member
    /// written <c>@class</c> is the member <c>class</c>, and it went out as <c>r.@class</c> and
    /// <c>{ @class: 5 }</c>, which no module parses (#467).
    /// </summary>
    public static string Of(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        if (name[0] == '@') name = name.Substring(1);
        return name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);
    }

    /// <summary>
    /// The slot a twin keeps a property's own store in when its accessors read or write it through C#'s
    /// <c>field</c>: the property's twin name after a <c>$</c>, which no C# identifier can start with, so
    /// the slot never meets a member the author declared.
    /// <para>
    /// An override has a store of its own in C#, beside the one of the property it overrides, so its slot names the
    /// type that declares it too: <c>$title$Home</c>, over the <c>$title</c> of its base. On one slot, what a base's
    /// constructor wrote to the property and what the base starts its own store as could not be told apart (#2772).
    /// </para>
    /// </summary>
    /// <param name="property">The property's C# name.</param>
    /// <param name="overriding">The twin name of the type that declares it, for an override; null for any other.</param>
    public static string BackingSlot(string property, string? overriding = null) =>
        overriding is null ? "$" + Of(property) : "$" + Of(property) + "$" + overriding;

    /// <summary>
    /// The slot a twin holds a primary constructor's parameter in when a member reads it: its twin name, and one that
    /// names the type that captures it, <c>title$Home</c>, where a base has a member of that name. C# keeps the
    /// parameter in a field of its own, and on one name the derived type's was written over the inherited one (#2772).
    /// </summary>
    /// <param name="parameter">The parameter's C# name.</param>
    /// <param name="meeting">The twin name of the type that captures it, where it inherits a member of the parameter's
    /// name; null for any other.</param>
    public static string HeldSlot(string parameter, string? meeting) =>
        meeting is null ? Of(parameter) : Of(parameter) + "$" + meeting;

    /// <summary>
    /// The name a type's twin and its module take: its own name after the twin names of the types that
    /// contain it, joined by <c>$</c> (<c>Cart$Item</c>, <c>A$B$C</c>, #584), which no C# name can hold,
    /// so a nested type's twin never meets a top-level one's. eqc names a module by it, from a symbol or a
    /// declaration, and the server names the page it serves by it (<see cref="OfType"/>): a nested page
    /// asked for a module named by its simple name, which nobody writes.
    /// <para>
    /// A top-level type named by a word JavaScript reserves, or by a global the emitted code reads, takes
    /// a trailing <c>$</c> as a local does (<see cref="JsNames.Untaken"/>): <c>class function</c> went out
    /// as <c>export class function</c>, which no module parses (#934), and a class of the app's named
    /// <c>Math</c> was imported under that name, so <c>System.Math.Max</c> beside it called the class
    /// (#890). One that starts as a variable does, <c>class item</c>, takes one too, so a variable of its name is not
    /// found in its place (<see cref="JsNames.OfType"/>, #2919). A nested type's name follows its owner's and a
    /// <c>$</c>, so it is never one of them.
    /// </para>
    /// </summary>
    public static string OfNested(string? ownerTwin, string name) =>
        ownerTwin is null ? JsNames.OfType(name) : ownerTwin + "$" + name;

    /// <summary>
    /// Whether a type's owners let it cross (#584): one declared inside a type marked <c>[ServerOnly]</c>
    /// or <c>[RuntimeProvided]</c>, or inside an attribute, has no twin, as its owner has none, the rule
    /// eqc writes modules by. The server publishes no route and maps no page for it. An exception class
    /// of the app's is a class with a module (#611), so what it declares crosses as it does.
    /// </summary>
    public static bool OwnersCross(System.Type type)
    {
        for (var owner = type.DeclaringType; owner is not null; owner = owner.DeclaringType)
        {
            if (owner.GetCustomAttributes(true).Any(attribute => attribute.GetType().Name is "ServerOnlyAttribute" or "RuntimeProvidedAttribute"))
                return false;
            if (typeof(System.Attribute).IsAssignableFrom(owner)) return false;
        }
        return true;
    }

    /// <summary>The twin name of a CLR type (<see cref="OfNested"/>): its declaring types' names and its
    /// own, without the generic arity the CLR spells (<c>Box`1</c> is <c>Box</c>).</summary>
    public static string OfType(System.Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0) name = name.Substring(0, tick);
        return OfNested(type.DeclaringType is { } owner ? OfType(owner) : null, name);
    }
}
