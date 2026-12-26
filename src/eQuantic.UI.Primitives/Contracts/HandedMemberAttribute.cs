using System;
using System.ComponentModel;

namespace eQuantic.UI.Primitives;

/// <summary>
/// One member of a component its PARENT hands it: the part of the hydration manifest that says whose the server's data is
/// once a page changes. The source generator writes it into the app's assembly beside each
/// <see cref="HydratedMemberAttribute"/>, and nothing else writes it.
/// <para>
/// A component that loads is known by its type, its key and what it was handed, and only its source says what that is: a
/// captured parameter, a member other code sets, or one its construction makes from an argument. Every other member is the
/// component's own. eqc writes the same list on the component's twin for the browser, and a component test, which has the
/// component and not its source, reads it here.
/// </para>
/// <para>
/// The types are named as <see cref="HydratedMemberAttribute"/> names them. A member that never crosses is named too, since
/// the parent hands it all the same, and a delegate is not: a parent makes a new one on every build.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class HandedMemberAttribute : Attribute
{
    /// <param name="component">The metadata name of the component.</param>
    /// <param name="declaringType">The metadata name of the type that declares the member: the component or one of its bases.</param>
    /// <param name="member">The member's name as C# declares it.</param>
    public HandedMemberAttribute(string component, string declaringType, string member)
    {
        Component = component;
        DeclaringType = declaringType;
        Member = member;
    }

    /// <summary>The metadata name of the component.</summary>
    public string Component { get; }

    /// <summary>The metadata name of the type that declares the member: the component or one of its bases.</summary>
    public string DeclaringType { get; }

    /// <summary>The member's name as C# declares it.</summary>
    public string Member { get; }
}
