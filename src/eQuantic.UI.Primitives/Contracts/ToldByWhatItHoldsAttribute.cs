using System;
using System.ComponentModel;

namespace eQuantic.UI.Primitives;

/// <summary>
/// Marks a class of the SDK's that is no record and is still nothing but what it holds, as a node is: a page makes one
/// anew on every build, and nothing writes into it once it is made (a sliver, a grid's delegate, a code document).
/// <para>
/// A component test asks whether a page hands a component what it handed it before, which says whose the data the page
/// loaded is. It compares the members of an object marked with this one, those only its construction sets, and it tells
/// any other class of the SDK's by its instance: a controller, a focus node or a key is the one the page keeps, whatever
/// it says of itself.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ToldByWhatItHoldsAttribute : Attribute
{
}
