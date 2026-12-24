using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>What one component loaded on the server, and what it had been handed when it did.</summary>
internal sealed class LoadedClaim
{
    private readonly HandedValues _handed;
    private readonly Dictionary<FieldInfo, object?> _before;
    private readonly Dictionary<FieldInfo, object?> _loaded = [];
    private readonly HashSet<FieldInfo> _own = [];

    private LoadedClaim(UiComponent component)
    {
        Component = component;
        _handed = HandedValues.Of(component);
        _before = Read(component);
    }

    /// <summary>The instance that loads, as its parent built it: asked before its prefetch runs.</summary>
    public static LoadedClaim Of(UiComponent component) => new(component);

    /// <summary>The instance that loaded, which holds its data already.</summary>
    public UiComponent Component { get; }

    /// <summary>
    /// Takes what the prefetch left on the component: what the page's data carries to the browser. What only the
    /// instance tells and the prefetch did not write (a focus node, a controller) stays with the instance that made
    /// it, as it stays with its side there.
    /// </summary>
    public void Land()
    {
        foreach (var (field, value) in Read(Component))
        {
            var before = _before[field];
            var isWritten = field.FieldType.IsValueType ? !Equals(before, value) : !ReferenceEquals(before, value);
            if (isWritten || ContentText.Of(value) is string) _loaded[field] = value;
            // One that other code can set, and that starts from the time of the build, is the server's once it loaded it.
            if (isWritten && HandedValues.IsSettable(field) && HandedValues.IsTime(field.FieldType)
                && before is not null && !Equals(before, Activator.CreateInstance(before.GetType()))) _own.Add(field);
        }
    }

    /// <summary>Whether this was loaded for a component handed what <paramref name="handed"/> says.</summary>
    public bool IsFor(HandedValues handed) => _handed.IsSame(handed, _own);

    /// <summary>
    /// Puts what was loaded on <paramref name="component"/>, a fresh instance handed <paramref name="handed"/>. An
    /// argument its parent hands it another value for now is the parent's.
    /// </summary>
    public void PutOn(UiComponent component, HandedValues handed)
    {
        foreach (var (field, value) in _loaded)
            if (_own.Contains(field) || _handed.IsSame(handed, field)) field.SetValue(component, value);
    }

    private static Dictionary<FieldInfo, object?> Read(UiComponent component) => ComponentExpansionScope.FieldsOf(component.GetType())
        .Where(field => !typeof(Delegate).IsAssignableFrom(field.FieldType) && !HandedValues.IsDependency(field.FieldType))
        .ToDictionary(field => field, field => field.GetValue(component));
}
