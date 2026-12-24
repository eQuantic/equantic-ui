using System.Reflection;

namespace eQuantic.UI.Web;

/// <summary>A field of a component its parent may fill (<see cref="HandedValues"/>).</summary>
/// <param name="Field">The field.</param>
/// <param name="IsSettable">Whether code outside the component can set it, through a property or by itself.</param>
/// <param name="IsCaptured">Whether it holds a primary constructor's parameter.</param>
/// <param name="IsTime">Whether its type says when or which it was made: a time or a <see cref="Guid"/>, which a
/// field may start from anew on every build.</param>
/// <param name="TakesOne">Whether a constructor takes a value of the field's own type, or one that is such a value.</param>
internal readonly record struct HandedField(FieldInfo Field, bool IsSettable, bool IsCaptured, bool IsTime, bool TakesOne);
