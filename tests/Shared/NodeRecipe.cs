using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// How the stage builds a node of rule 3: its widest constructor, the argument it hands each parameter, and the
/// init-only members it sets after. A member of the recipe is a parameter or an init-only member, by the name
/// <see cref="StyleSurface.NodeMembers"/> gives it.
/// </summary>
internal sealed class NodeRecipe
{
    private readonly ConstructorInfo _constructor;
    private readonly object?[] _arguments;
    private readonly Dictionary<string, object?> _inits;

    private NodeRecipe(ConstructorInfo constructor, object?[] arguments, Dictionary<string, object?> inits)
    {
        _constructor = constructor;
        _arguments = arguments;
        _inits = inits;
    }

    /// <summary>The node <paramref name="type"/> built from its <paramref name="required"/> arguments, in order, and the
    /// default of every optional one.</summary>
    public static NodeRecipe Of(Type type, params object?[] required)
    {
        var constructor = StyleSurface.WidestConstructor(type)
                          ?? throw new InvalidOperationException($"{type.Name} has no public constructor to stage it with.");
        var parameters = constructor.GetParameters();
        var arguments = new object?[parameters.Length];
        var given = 0;
        for (var i = 0; i < parameters.Length; i++)
            arguments[i] = parameters[i].HasDefaultValue
                ? DefaultOf(parameters[i])
                : given < required.Length ? required[given++]
                : throw new InvalidOperationException($"{type.Name}: no argument staged for `{parameters[i].Name}`.");
        return new NodeRecipe(constructor, arguments, new Dictionary<string, object?>(StringComparer.Ordinal));
    }

    /// <summary>The node's type.</summary>
    public Type Type => _constructor.DeclaringType!;

    /// <summary>The parameters of the constructor the recipe calls, in order.</summary>
    public IReadOnlyList<ParameterInfo> Parameters => _constructor.GetParameters();

    /// <summary>The argument the recipe hands each parameter, in order.</summary>
    public IReadOnlyList<object?> Arguments => _arguments;

    /// <summary>The init-only members the recipe sets after the constructor, by name.</summary>
    public IReadOnlyDictionary<string, object?> Inits => _inits;

    /// <summary>The value the recipe gives the member <paramref name="name"/>.</summary>
    public object? Get(string name)
    {
        var index = IndexOf(name);
        if (index >= 0) return _arguments[index];
        if (_inits.TryGetValue(name, out var value)) return value;
        return Property(name).GetValue(Build());
    }

    /// <summary>The same recipe with the member <paramref name="name"/> given <paramref name="value"/>.</summary>
    public NodeRecipe With(string name, object? value)
    {
        var arguments = (object?[])_arguments.Clone();
        var inits = new Dictionary<string, object?>(_inits, StringComparer.Ordinal);
        var index = IndexOf(name);
        if (index >= 0) arguments[index] = value;
        else inits[name] = value;
        var recipe = new NodeRecipe(_constructor, arguments, inits);
        recipe.Build(); // refused here, where the sample is tried, rather than where the scene is drawn
        return recipe;
    }

    /// <summary>The node.</summary>
    public VisualNode Build()
    {
        try
        {
            var node = (VisualNode)_constructor.Invoke(_arguments);
            foreach (var (name, value) in _inits) Property(name).SetValue(node, value);
            return node;
        }
        catch (TargetInvocationException invocation) when (invocation.InnerException is not null)
        {
            throw invocation.InnerException;
        }
    }

    /// <summary>What an omitted argument carries: its default, which for a struct written <c>= default</c> is its zero.</summary>
    internal static object? DefaultOf(ParameterInfo parameter) =>
        !parameter.HasDefaultValue ? null
        : parameter.DefaultValue is null && parameter.ParameterType.IsValueType && Nullable.GetUnderlyingType(parameter.ParameterType) is null
            ? Activator.CreateInstance(parameter.ParameterType)
            : parameter.DefaultValue;

    private int IndexOf(string name) =>
        Array.FindIndex(_constructor.GetParameters(), parameter => parameter.Name == name);

    private PropertyInfo Property(string name) =>
        Type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
        ?? throw new InvalidOperationException($"{Type.Name} has no member `{name}`.");
}
