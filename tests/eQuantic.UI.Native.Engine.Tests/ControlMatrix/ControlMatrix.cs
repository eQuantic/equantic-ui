using System.Globalization;
using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE CONTROLS AND THEIR CELLS, derived from <see cref="ComponentCatalog"/> and never listed: what the variant
/// matrix (#1247) pins and what the census of the catalog's looks (#2567) draws. A control ACCEPTS a
/// <see cref="Variant"/> or a <see cref="SizeVariant"/> when its widest constructor takes one, or when it has a
/// public property of that type an author can set, and it is drawn at every value of it. Every control accepts
/// both densities: the target picks one. A new control joins both suites with no edit to either.
/// </summary>
internal static class ControlMatrix
{
    /// <summary>Every component of the catalog, how it is built and the axes it accepts.</summary>
    public static IEnumerable<Control> Controls() => Of(ComponentCatalog.Components);

    /// <summary>The components of <paramref name="types"/>, how each is built and the axes it accepts: the catalog's, or a
    /// set a test draws its own components from.</summary>
    public static IEnumerable<Control> Of(IEnumerable<Type> types)
    {
        foreach (var type in types)
        {
            var built = ComponentCatalog.TryWidest(type, out var constructor, out var arguments, out var why);
            ComponentCatalog.Overrides.TryGetValue(type, out var build);
            if (!built && build is null)
            {
                yield return new(type, null, [], null, null, null, null, null, why);
                continue;
            }

            var parameters = built ? constructor!.GetParameters() : [];
            // An override that shows the control inside a page (a dialog over the page it opens on) returns
            // the page, where a property of the control cannot be set.
            var wrapped = build is not null && !type.IsInstanceOfType(InTheCulture(build));
            var variant = AxisOf<Variant>(type, parameters, build is not null, wrapped, out var variantWhy);
            var size = AxisOf<SizeVariant>(type, parameters, build is not null, wrapped, out var sizeWhy);
            yield return new(type, constructor, arguments, build, variant, size, variantWhy, sizeWhy, null);
        }
    }

    /// <summary>
    /// How a control takes <typeparamref name="T"/>: the one constructor parameter of that type, or else
    /// the one public property of that type with a public setter. Two of either is a control whose axis is
    /// not one thing, named rather than guessed. A control built by an override takes it by its property,
    /// since the override chooses its own arguments, unless the override wraps it in a page.
    /// </summary>
    private static Axis? AxisOf<T>(Type type, ParameterInfo[] parameters, bool overridden, bool wrapped, out string? why)
    {
        why = null;
        var byParameter = parameters.Where(parameter => Unwrap(parameter.ParameterType) == typeof(T)).ToList();
        if (byParameter.Count > 1)
        {
            why = $"{byParameter.Count} {typeof(T).Name} parameters";
            return null;
        }
        var byProperty = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => Unwrap(property.PropertyType) == typeof(T) && property.SetMethod is { IsPublic: true })
            .ToList();
        if (byParameter.Count == 1 && !overridden)
            return new(byParameter[0].Position, null, IsOptional(byParameter[0].ParameterType));
        if (byProperty.Count > 1)
        {
            why = $"{byProperty.Count} settable {typeof(T).Name} properties";
            return null;
        }
        if (byProperty.Count == 1 && wrapped)
        {
            why = $"its override shows it inside a page, where its {typeof(T).Name} cannot be set";
            return null;
        }
        if (byProperty.Count == 1) return new(-1, byProperty[0], IsOptional(byProperty[0].PropertyType));
        if (byParameter.Count == 1) why = $"its {typeof(T).Name} is a constructor parameter its override does not pass";
        return null;
    }

    private static Type Unwrap(Type type) => Nullable.GetUnderlyingType(type) ?? type;

    private static bool IsOptional(Type type) => Nullable.GetUnderlyingType(type) is not null;

    /// <summary>Every cell of a control: each variant, each size and each density it accepts, and the cell that states
    /// no size where it may be left unstated.</summary>
    public static IEnumerable<Cell> CellsOf(Control control)
    {
        Variant?[] variants = control.Variant is null ? [null] : Enum.GetValues<Variant>().Select(v => (Variant?)v).ToArray();
        SizeVariant?[] sizes = control.Size switch
        {
            null => [null],
            { Optional: true } => [.. Enum.GetValues<SizeVariant>(), null],
            _ => [.. Enum.GetValues<SizeVariant>()],
        };
        foreach (var variant in variants)
            foreach (var size in sizes)
                foreach (var density in Enum.GetValues<Density>())
                    yield return new(variant, size, density);
    }

    /// <summary>A fresh instance of the control at the cell's variant and size.</summary>
    public static VisualNode Build(Control control, Cell cell)
    {
        VisualNode node;
        if (control.Override is { } build) node = build();
        else
        {
            var arguments = (object?[])control.Arguments.Clone();
            if (control.Variant is { Property: null } variant) arguments[variant.Parameter] = cell.Variant;
            if (control.Size is { Property: null } size) arguments[size.Parameter] = cell.Size;
            node = (VisualNode)control.Constructor!.Invoke(arguments);
        }
        control.Variant?.Property?.SetValue(node, cell.Variant);
        control.Size?.Property?.SetValue(node, cell.Size);
        return node;
    }

    /// <summary>Built in the culture both targets read in: a constructor that formats would otherwise read
    /// the machine's.</summary>
    public static VisualNode InTheCulture(Func<VisualNode> build)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        try { return build(); }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture); }
    }
}
