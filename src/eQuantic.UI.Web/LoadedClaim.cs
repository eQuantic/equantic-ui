using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>What one component loaded on the server, and what it had been handed when it did.</summary>
internal sealed class LoadedClaim
{
    private readonly ComponentFields _fields;
    private HandedValues _handed;
    private readonly Dictionary<FieldInfo, object?> _before;
    private readonly Dictionary<FieldInfo, (object? Value, bool IsData)> _loaded = [];

    private LoadedClaim(UiComponent component)
    {
        Component = component;
        _fields = ComponentFields.Of(component.GetType());
        _handed = HandedValues.Of(component);
        _before = _fields.Crossing.ToDictionary(field => field, field => field.GetValue(component));
    }

    /// <summary>An instance that may load, as its parent made it: asked before its first build.</summary>
    public static LoadedClaim Of(UiComponent component) => new(component);

    /// <summary>The instance that loaded, which holds its data already.</summary>
    public UiComponent Component { get; }

    /// <summary>
    /// Takes what the component holds once the page has loaded, which is what the page's data carries to the browser: a
    /// copy, since the instance goes on writing into its own. An argument that is still what its parent handed is no part
    /// of it, since a fresh instance has it from the same parent. What only the instance tells and nothing wrote (a focus
    /// node, a controller) stays with the instance that made it, as it stays with its side there, and so does what the
    /// page's data cannot carry (<see cref="Uncarried"/>).
    /// </summary>
    /// <param name="given">The instance its parent made last. A component with state stays the first one through the page's
    /// rounds, and what it is handed from now on is what that last one was: a title the page had not loaded yet when it
    /// made the first.</param>
    public void Land(UiComponent given)
    {
        if (!ReferenceEquals(given, Component)) _handed = HandedValues.Of(given);
        foreach (var field in _fields.Crossing)
        {
            var value = field.GetValue(Component);
            var told = ContentText.Of(value);
            if (_handed.Holds(field, told)) continue;
            if (told is not string && (value is ValueType ? Equals(_before[field], value) : ReferenceEquals(_before[field], value))) continue;
            if (!Uncarried.Is(value)) _loaded[field] = (told is string ? ContentCopy.Of(value, field.FieldType) : value, told is string);
        }

        _handed.Settle();
    }

    /// <summary>Whether this was loaded for a component handed what <paramref name="handed"/> says.</summary>
    public bool IsFor(HandedValues handed) => _handed.IsSame(handed);

    /// <summary>How many objects <paramref name="handed"/> has in place of the very ones this was loaded for.</summary>
    public int OthersIn(HandedValues handed) => _handed.OthersIn(handed);

    /// <summary>
    /// Puts what was loaded on <paramref name="component"/>, a fresh instance handed <paramref name="handed"/>. An
    /// argument its parent hands it another value for now, or has changed since, is the parent's.
    /// </summary>
    public void PutOn(UiComponent component, HandedValues handed)
    {
        foreach (var (field, (value, isData)) in _loaded)
            if (_handed.Says(handed, field)) field.SetValue(component, isData ? ContentCopy.Of(value, field.FieldType) : value);
    }
}
