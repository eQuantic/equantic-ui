using System;

namespace eQuantic.UI.Primitives;

/// <summary>
/// The interface is a value an author passes, never a service the container provides. A component's constructor takes
/// its services as interfaces (<c>IClock clock</c>): on every target the container fills them, so the factory leaves
/// them out of its signature, and one the component cannot work without has to be registered. A rule, a strategy or a
/// content written against an interface is the opposite, and only the interface can say so:
/// <see cref="ITextInputFormatter"/> is what a field is handed, and marked, the factory of a component that takes one asks
/// its caller for it.
/// <para>
/// An app marks an interface of its own the same way, a row's renderer or a chart's scale, and its components take one
/// through their constructors like any other value. What extends a marked interface says it again for itself.
/// </para>
/// <para>
/// The container calls a page's constructor, so there it is the caller: it hands the page the marked interface the app
/// registers, as it hands it a service, on every target. A component that draws a page passes it what it takes.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Interface, Inherited = false)]
public sealed class NotAServiceAttribute : Attribute
{
}
