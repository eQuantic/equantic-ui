using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// ONE WAY OF DRAWING A CONTROL (#2567): the plain one the variant matrix pins, the FILLED one, and one per switch.
/// A control built with plausible arguments is built with an EMPTY collection, a zero count and a flag at rest, and a
/// table with no columns draws no header, a drawer that is not open draws nothing, an accordion with no section no
/// section: the looks a census exists to find are drawn by the control with something to show. So the census draws
/// <list type="bullet">
/// <item><b>plain</b>, every cell: the arguments of <see cref="ControlMatrix"/>;</item>
/// <item><b>filled</b>, every cell, when it differs: every constructor parameter that is a collection holds one element,
/// every integer is one more, every builder the control REQUIRES answers a word, and every word or node the control may go
/// without (a title, a helper, an error, a leading glyph) holds one. The machinery the factories' conformance suite varies
/// arguments with (<c>FactoryArguments.TryVary</c>) answers the elements, the integers and the words, so no list says which
/// control needs what. A builder the control may go without is left alone, since filling it would replace the default the
/// census exists to read, and so is a flag, which a switch throws alone;</item>
/// <item><b>a switch thrown</b>, in the first cell that draws, from the plain form and from the filled one: each public settable <c>bool</c>
/// of the control flipped, and each public settable enum (but its variant and its size, which the cells are) set to each
/// of its other values, alone, and each builder the control MAY go without given (an optional constructor parameter that
/// answers a node: a header, an item, a crumb) answering a word. A switch is a constructor parameter, or a property no
/// parameter carries;</item>
/// <item><b>a state flipped</b>, in the first cell that draws, from the plain form and from the filled one: each <c>bool</c> field a component
/// declares below the base component (focus, hover, open, expanded: a stateful component's state IS its fields) turned
/// on before the first build, alone. A look written for a state the component holds privately is drawn only then.</item>
/// </list>
/// A form a control refuses in every cell is dropped from the census and named in the census's list of dropped forms.
/// </summary>
internal sealed record ControlForm(Control Control, string Name, bool FirstCellOnly, Func<Cell, VisualNode> Build)
{
    /// <summary>The control's name and the form's, which tell one form's looks from another's.</summary>
    public string Label => $"{Control.Name} [{Name}]";

    /// <summary>The forms of a control.</summary>
    public static IEnumerable<ControlForm> Of(Control control, List<string> dropped)
    {
        yield return new ControlForm(control, "plain", false, cell => ControlMatrix.Build(control, cell));
        // A control the catalog builds its own way (an override) has no arguments to vary: its switches are its properties.
        var filled = control.Constructor is null || control.Override is not null ? null : Filled(control, dropped);
        if (filled is not null) yield return new ControlForm(filled, "filled", false, cell => ControlMatrix.Build(filled, cell));
        foreach (var form in Switches(control, "plain")) yield return form;
        if (filled is not null)
            foreach (var form in Switches(filled, "filled")) yield return form;
    }

    /// <summary>The switches and states of a control drawn as <paramref name="basis"/> says, from the plain arguments and from the
    /// filled ones: a filled control that shows an error draws no focus border of its own, and a plain one draws no error.</summary>
    private static IEnumerable<ControlForm> Switches(Control basis, string from)
    {
        var parameters = basis.Constructor is null || basis.Override is not null ? [] : basis.Constructor.GetParameters();
        var carried = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var parameter in parameters.Where(parameter => IsSwitch(parameter.ParameterType)))
        {
            carried.Add(parameter.Name!);
            var current = basis.Arguments[parameter.Position];
            foreach (var value in Throws(Core(parameter.ParameterType), current))
            {
                var thrown = (object?[])basis.Arguments.Clone();
                thrown[parameter.Position] = value;
                var form = basis with { Arguments = thrown };
                yield return new ControlForm(form, $"{from} {Named(parameter.Name!, value)}", true, cell => ControlMatrix.Build(form, cell));
            }
        }
        // A builder the control may go without, given: what the control draws for the developer's own content, which the
        // default it replaces hides.
        foreach (var parameter in parameters.Where(parameter => parameter.HasDefaultValue && parameter.ParameterType.IsAssignableTo(typeof(Delegate))
                     && basis.Arguments[parameter.Position] is null))
            if (AnswersANode(parameter.ParameterType) is { } builder)
            {
                var given = (object?[])basis.Arguments.Clone();
                given[parameter.Position] = builder;
                var form = basis with { Arguments = given };
                yield return new ControlForm(form, $"{from} {parameter.Name} given", true, cell => ControlMatrix.Build(form, cell));
            }
        foreach (var property in basis.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(property => IsSwitch(property.PropertyType) && property.SetMethod is { IsPublic: true }
                         && !carried.Contains(property.Name)))
            foreach (var value in ThrowsOnAProperty(basis, property))
                yield return new ControlForm(basis, $"{from} {Named(property.Name, value)}", true, cell =>
                {
                    var node = ControlMatrix.Build(basis, cell);
                    property.SetValue(node, value);
                    return node;
                });
        foreach (var state in States(basis, from)) yield return state;
    }

    /// <summary>The flags a component holds as its own state: the <c>bool</c> fields declared by its types, each flipped.</summary>
    private static IEnumerable<ControlForm> States(Control basis, string from)
    {
        for (var type = basis.Type; type is not null && type != typeof(StatefulComponent) && type != typeof(StatelessComponent)
             && type != typeof(UiComponent); type = type.BaseType)
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                         .Where(field => field.FieldType == typeof(bool) && !field.IsInitOnly && !field.Name.Contains('<')))
                yield return new ControlForm(basis, $"{from} state {field.Name}", true, cell =>
                {
                    var node = ControlMatrix.Build(basis, cell);
                    field.SetValue(node, !(bool)field.GetValue(node)!);
                    return node;
                });
    }

    /// <summary>A bool, or an enum that is neither the variant nor the size the cells already walk.</summary>
    private static bool IsSwitch(Type type)
    {
        var core = Core(type);
        return core == typeof(bool) || core.IsEnum && core != typeof(Variant) && core != typeof(SizeVariant);
    }

    private static Type Core(Type type) => Nullable.GetUnderlyingType(type) ?? type;

    private static string Named(string member, object? value) => value is bool ? $"{member} flipped" : $"{member}={value}";

    /// <summary>The other values of a switch: the flag turned, or each other value of the enum.</summary>
    private static IEnumerable<object> Throws(Type type, object? current)
    {
        if (type == typeof(bool)) return [!(current as bool? ?? false)];
        var held = current ?? Enum.ToObject(type, 0);
        return Enum.GetValues(type).Cast<object>().Where(value => !Equals(value, held));
    }

    private static IEnumerable<object> ThrowsOnAProperty(Control control, PropertyInfo property)
    {
        object? current = null;
        try { current = property.GetValue(ControlMatrix.InTheCulture(() => ControlMatrix.Build(control, ControlMatrix.CellsOf(control).First()))); }
        catch (Exception) { }
        return Throws(Core(property.PropertyType), current);
    }

    /// <summary>The control with a collection of one element for each collection parameter and every integer one more; with
    /// the collections alone when the integers make the control refuse; null when nothing changes or it refuses both.</summary>
    private static Control? Filled(Control control, List<string> dropped)
    {
        var parameters = control.Constructor!.GetParameters();
        foreach (var withIntegers in new[] { true, false })
        {
            var arguments = (object?[])control.Arguments.Clone();
            var changed = false;
            foreach (var parameter in parameters)
            {
                if (control.Variant is { Property: null } variant && variant.Parameter == parameter.Position) continue;
                if (control.Size is { Property: null } size && size.Parameter == parameter.Position) continue;
                var type = parameter.ParameterType;
                if (Element(type) is { } element)
                {
                    if (!eQuantic.UI.Web.Tests.FactoryArguments.TryVary(element, null, 1, out var item) || item is null) continue;
                    var items = Array.CreateInstance(element, 1);
                    items.SetValue(item, 0);
                    arguments[parameter.Position] = items;
                    changed = true;
                }
                else if (!parameter.HasDefaultValue && arguments[parameter.Position] is Delegate && AnswersANode(type) is { } builder)
                {
                    arguments[parameter.Position] = builder;
                    changed = true;
                }
                else if (arguments[parameter.Position] is null && !type.IsValueType
                         && (type == typeof(string) || typeof(VisualNode).IsAssignableFrom(type))
                         && eQuantic.UI.Web.Tests.FactoryArguments.TryVary(type, null, 1, out var content) && content is not null)
                {
                    arguments[parameter.Position] = content;
                    changed = true;
                }
                else if (withIntegers && type == typeof(int))
                {
                    arguments[parameter.Position] = (int)(arguments[parameter.Position] ?? 0) + 1;
                    changed = true;
                }
            }
            if (!changed) return null;
            var candidate = control with { Arguments = arguments };
            // The form is kept when it draws in some cell the matrix's own form draws.
            if (ControlMatrix.CellsOf(candidate).Any(cell => Draws(candidate, cell))) return candidate;
        }
        dropped.Add($"{control.Name}: refused with a collection of one and with none");
        return null;
    }

    /// <summary>A delegate of this type that answers a node, a word, for each call; null for a type that answers anything else.</summary>
    private static Delegate? AnswersANode(Type delegateType)
    {
        var invoke = delegateType.GetMethod("Invoke");
        if (invoke is null || !typeof(VisualNode).IsAssignableFrom(invoke.ReturnType)) return null;
        var parameters = invoke.GetParameters().Select(parameter => System.Linq.Expressions.Expression.Parameter(parameter.ParameterType)).ToArray();
        var word = System.Linq.Expressions.Expression.Call(typeof(ControlForm).GetMethod(nameof(Word), BindingFlags.NonPublic | BindingFlags.Static)!);
        return System.Linq.Expressions.Expression.Lambda(delegateType, System.Linq.Expressions.Expression.Convert(word, invoke.ReturnType), parameters).Compile();
    }

    private static VisualNode Word() => new Text("x");

    private static bool Draws(Control control, Cell cell)
    {
        try { BuiltTree.Of(ControlMatrix.InTheCulture(() => ControlMatrix.Build(control, cell)), control.Type, new ProbeTheme(), cell.Density); return true; }
        catch (Exception) { return false; }
    }

    /// <summary>The element of a collection parameter, or null for a type that is none.</summary>
    private static Type? Element(Type type)
    {
        if (type == typeof(string)) return null;
        if (type.IsArray) return type.GetElementType();
        return type.IsGenericType && eQuantic.UI.Web.Tests.FactoryArguments.CollectionInterfaces.Contains(type.GetGenericTypeDefinition())
            ? type.GetGenericArguments()[0]
            : null;
    }
}
