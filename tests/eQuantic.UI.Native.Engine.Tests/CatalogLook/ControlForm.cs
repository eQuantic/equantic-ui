using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// ONE WAY OF DRAWING A CONTROL (#2567): the plain one the variant matrix pins, the FILLED one, the filled one with its
/// optional integers at rest, and one per switch.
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
/// <item><b>filled, its optional integers at rest</b>, in the first cell that draws, when the filled form raised one: the
/// filled form with each integer the control may go without back at its default. A look read only at such a default beside
/// something to show (a row of two lines, whose subtitle takes one line until told two) is drawn in no other form;</item>
/// <item><b>filled, one of each</b>, in the first cell that draws, when a collection was filled: the filled form with each
/// collection cut to its first element and the integers as the plain form has them. An element alone is both the first and
/// the last, and a look may be stated for it by name (<see cref="SegmentedTheme.Only"/>);</item>
/// <item><b>a switch thrown</b>, in the first cell that draws, from the plain form and from the filled one: each public settable <c>bool</c>
/// of the control flipped, and each public settable enum (but its variant and its size, which the cells are) set to each
/// of its other values, alone, and each builder the control MAY go without given (an optional constructor parameter that
/// answers a node: a header, an item, a crumb) answering a word. A switch is a constructor parameter, or a property no
/// parameter carries;</item>
/// <item><b>a choice of the style</b>, in the first cell that draws, from the plain form and from the filled one: each enum the
/// control's <c>Style</c> record states itself, other than a value a look holds (a role, an elevation), set on the instance's
/// style to each of its other values;</item>
/// <item><b>a state flipped</b>, in the first cell that draws, from the plain form and from the filled one: each <c>bool</c> field a component
/// declares below the base component (focus, hover, open, expanded: a stateful component's state IS its fields) turned
/// on before the first build, alone. A look written for a state the component holds privately is drawn only then.
/// The code editor's find is the one state kept in a model of the component's, so it is opened there.</item>
/// </list>
/// Each form also carries a <see cref="Twin"/>, itself drawn with another data set, which says what the data decides.
/// A form a control refuses in every cell is dropped from the census and named in the census's list of dropped forms.
/// </summary>
internal sealed record ControlForm(Control Control, string Name, bool FirstCellOnly, Func<Cell, VisualNode> Build)
{
    /// <summary>
    /// The same form drawn with ANOTHER DATA SET: every collection's elements and every required decimal number varied, the
    /// shape kept. A value that differs between the two is computed from the data (a bar's height, a marker's offset), and is
    /// layout, not a look: the census reads it as moved. Null when the form holds no such data.
    /// </summary>
    public ControlForm? Twin { get; init; }

    private static ControlForm Make(Control control, string name, bool firstCellOnly, Func<Control, Cell, VisualNode> build)
    {
        var twin = DataTwin(control);
        return new ControlForm(control, name, firstCellOnly, cell => build(control, cell))
        {
            Twin = twin is null ? null : new ControlForm(twin, $"{name} (other data)", firstCellOnly, cell => build(twin, cell)),
        };
    }

    /// <summary>The control's name and the form's, which tell one form's looks from another's.</summary>
    public string Label => $"{Control.Name} [{Name}]";

    /// <summary>How many elements a filled collection holds.</summary>
    private const int Elements = 3;

    /// <summary>The forms of a control.</summary>
    public static IEnumerable<ControlForm> Of(Control control, List<string> dropped)
    {
        yield return Make(control, "plain", false, ControlMatrix.Build);
        // A control the catalog builds its own way (an override) has no arguments to vary: its switches are its properties,
        // and the constructor's where a property only reads.
        var filled = control.Constructor is null || control.Override is not null ? null : Filled(control, dropped);
        if (filled is not null) yield return Make(filled, "filled", false, ControlMatrix.Build);
        if (filled is not null && AtRest(control, filled) is { } rested)
            yield return Make(rested, "filled, its optional integers at rest", true, ControlMatrix.Build);
        if (filled is not null && OfOne(control, filled) is { } one)
            yield return Make(one, "filled, one of each", true, ControlMatrix.Build);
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
                yield return Make(form, $"{from} {Named(parameter.Name!, value)}", IsReadOnce(basis, parameter.Name!), ControlMatrix.Build);
            }
        }
        // A builder or a handler the control may go without, given: what the control draws for the developer's own content (the
        // default it replaces hides it), and what it adds when it can be acted on (a remove glyph for a handler that removes).
        foreach (var parameter in parameters.Where(parameter => parameter.HasDefaultValue && parameter.ParameterType.IsAssignableTo(typeof(Delegate))
                     && basis.Arguments[parameter.Position] is null))
            if (Answering(parameter.ParameterType) is { } given)
            {
                var arguments = (object?[])basis.Arguments.Clone();
                arguments[parameter.Position] = given;
                var form = basis with { Arguments = arguments };
                yield return Make(form, $"{from} {parameter.Name} given", true, ControlMatrix.Build);
            }
        foreach (var property in basis.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(property => IsSwitch(property.PropertyType) && property.SetMethod is { IsPublic: true }
                         && !carried.Contains(property.Name)))
            foreach (var value in ThrowsOnAProperty(basis, property))
                yield return Make(basis, $"{from} {Named(property.Name, value)}", IsReadOnce(basis, property.Name), (control, cell) =>
                {
                    var node = ControlMatrix.Build(control, cell);
                    property.SetValue(node, value);
                    return node;
                });
        foreach (var parameter in SwitchesOfAnOverride(basis))
            foreach (var value in ThrowsOnAProperty(basis, PropertyOf(basis.Type, parameter)!))
                yield return Make(basis, $"{from} {Named(PropertyOf(basis.Type, parameter)!.Name, value)}", IsReadOnce(basis, parameter.Name!), (control, cell) =>
                    Rebuilt(control, ControlMatrix.Build(control, cell), parameter, value));
        // A choice a style record makes between forms (where a field's label sits), stated by the instance's own style, so
        // what a member does only in one of them is drawn.
        if (basis.Type.GetProperty("Style") is { SetMethod.IsPublic: true } styled)
            foreach (var choice in ThemeSlot.MembersOf(Core(styled.PropertyType)).Where(member => Core(member.PropertyType).IsEnum && IsSwitch(member.PropertyType)
                         && !LookValues.Contains(Core(member.PropertyType))))
                foreach (var value in Throws(Core(choice.PropertyType), null))
                    yield return Make(basis, $"{from} style {choice.Name}={value}", true, (control, cell) =>
                    {
                        var node = ControlMatrix.Build(control, cell);
                        var style = Activator.CreateInstance(Core(styled.PropertyType))!;
                        choice.SetValue(style, value);
                        styled.SetValue(node, style);
                        return node;
                    });
        foreach (var state in States(basis, from)) yield return state;
        // The code editor's find bar is open when its controller says so, a state no field of the component holds.
        if (basis.Type == typeof(CodeEditor))
            foreach (var replacing in new[] { false, true })
                yield return Make(basis, $"{from} finding{(replacing ? " and replacing" : "")}", true, (control, cell) =>
                {
                    var editor = (CodeEditor)ControlMatrix.Build(control, cell);
                    editor.Editor.Find.Open(replacing);
                    return editor;
                });
    }

    /// <summary>The disabled condition is a look of every kind (#2568): a recipe states what disabled changes for each variant, so a
    /// control that has a variant is drawn disabled in all of them, where every other switch is read once. A control takes it as
    /// an argument or as a property (#2143), and both are the same condition.</summary>
    private static bool IsReadOnce(Control basis, string switched) =>
        basis.Variant is null || !string.Equals(switched, "Disabled", StringComparison.OrdinalIgnoreCase);

    /// <summary>The switches of a control an override builds that no setter reaches: a constructor parameter whose property only
    /// reads (#2143). The override chooses its own arguments, so the control is built again from what the built one holds. None
    /// for an override that shows the control inside a page, whose node is the page.</summary>
    private static IEnumerable<ParameterInfo> SwitchesOfAnOverride(Control basis)
    {
        if (basis.Override is not { } build || basis.Constructor is null) return [];
        if (!basis.Type.IsInstanceOfType(ControlMatrix.InTheCulture(build))) return [];
        return basis.Constructor.GetParameters().Where(parameter => IsSwitch(parameter.ParameterType)
            && PropertyOf(basis.Type, parameter) is { SetMethod: not { IsPublic: true } });
    }

    /// <summary>The control built again through its constructor, with each argument read back from <paramref name="node"/> and
    /// one switch thrown. A parameter no property holds fails by name: the form would draw something else.</summary>
    private static VisualNode Rebuilt(Control control, VisualNode node, ParameterInfo thrown, object value)
    {
        var arguments = control.Constructor!.GetParameters().Select(parameter => parameter.Position == thrown.Position
            ? value
            : (PropertyOf(control.Type, parameter) ?? throw new InvalidOperationException(
                $"{control.Name}: no property holds `{parameter.Name}`, so its override cannot be built again")).GetValue(node)).ToArray();
        return (VisualNode)control.Constructor.Invoke(arguments);
    }

    private static PropertyInfo? PropertyOf(Type type, ParameterInfo parameter) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(property => string.Equals(property.Name, parameter.Name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The flags a component holds as its own state: the <c>bool</c> fields declared by its types, each flipped.</summary>
    private static IEnumerable<ControlForm> States(Control basis, string from)
    {
        for (var type = basis.Type; type is not null && type != typeof(StatefulComponent) && type != typeof(StatelessComponent)
             && type != typeof(UiComponent); type = type.BaseType)
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                         .Where(field => field.FieldType == typeof(bool) && !field.IsInitOnly && !field.Name.Contains('<')))
                yield return Make(basis, $"{from} state {field.Name}", true, (control, cell) =>
                {
                    var node = ControlMatrix.Build(control, cell);
                    field.SetValue(node, !(bool)field.GetValue(node)!);
                    return node;
                });
    }

    /// <summary>The enums a look's members hold, which the census moves as values and so are no choice between forms.</summary>
    private static readonly HashSet<Type> LookValues =
    [
        .. new[] { typeof(PartStyle), typeof(PartDiff), typeof(BoxStyle) }.SelectMany(ThemeSlot.MembersOf)
            .Select(member => Core(member.PropertyType)).Where(type => type.IsEnum),
    ];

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
                    // Three, distinct, so that the first, the middle and the last differ: a component that draws the first one
                    // as a title, the last as the current one or puts a separator between two reads each of them.
                    var items = Array.CreateInstance(element, Elements);
                    var made = 0;
                    for (; made < Elements; made++)
                    {
                        if (!eQuantic.UI.Web.Tests.FactoryArguments.TryVary(element, null, 1, out var item) || item is null) break;
                        items.SetValue(Populate(item), made);
                    }
                    if (made < Elements) continue;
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

    /// <summary>The filled control with every integer it may go without back at its default; null when the filled form raised none,
    /// or when that leaves the control as the plain form draws it.</summary>
    private static Control? AtRest(Control control, Control filled)
    {
        var arguments = (object?[])filled.Arguments.Clone();
        foreach (var parameter in control.Constructor!.GetParameters()
                     .Where(parameter => parameter.HasDefaultValue && parameter.ParameterType == typeof(int)))
            arguments[parameter.Position] = control.Arguments[parameter.Position];
        return arguments.SequenceEqual(filled.Arguments) || arguments.SequenceEqual(control.Arguments)
            ? null
            : filled with { Arguments = arguments };
    }

    /// <summary>The filled control with the first element of each collection alone, and its integers the plain form's; null when
    /// it holds no collection of more than one.</summary>
    private static Control? OfOne(Control control, Control filled)
    {
        var arguments = (object?[])filled.Arguments.Clone();
        var cut = false;
        foreach (var parameter in control.Constructor!.GetParameters())
        {
            if (parameter.ParameterType == typeof(int)) arguments[parameter.Position] = control.Arguments[parameter.Position];
            if (Element(parameter.ParameterType) is not { } element || arguments[parameter.Position] is not Array { Length: > 1 } items) continue;
            var first = Array.CreateInstance(element, 1);
            Array.Copy(items, first, 1);
            arguments[parameter.Position] = first;
            cut = true;
        }
        return cut ? filled with { Arguments = arguments } : null;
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

    /// <summary>A delegate of this type that does something plausible: a node builder answers a word, anything else answers nothing.</summary>
    private static Delegate? Answering(Type delegateType)
    {
        if (AnswersANode(delegateType) is { } builder) return builder;
        var invoke = delegateType.GetMethod("Invoke");
        if (invoke is null) return null;
        var parameters = invoke.GetParameters().Select(parameter => System.Linq.Expressions.Expression.Parameter(parameter.ParameterType)).ToArray();
        System.Linq.Expressions.Expression body = invoke.ReturnType == typeof(void)
            ? System.Linq.Expressions.Expression.Empty()
            : System.Linq.Expressions.Expression.Default(invoke.ReturnType);
        return System.Linq.Expressions.Expression.Lambda(delegateType, body, parameters).Compile();
    }

    private static VisualNode Word() => new Text("x");

    /// <summary>An element with the numbers it holds as a list given three values (a series with no point draws no bar): the same
    /// element otherwise.</summary>
    private static object Populate(object item)
    {
        var type = item.GetType();
        if (type.Assembly.GetName().Name?.StartsWith("eQuantic.", StringComparison.Ordinal) != true) return item;
        var constructor = type.GetConstructors().OrderByDescending(candidate => candidate.GetParameters().Length).FirstOrDefault();
        if (constructor is null) return item;
        var arguments = new object?[constructor.GetParameters().Length];
        var changed = false;
        for (var i = 0; i < arguments.Length; i++)
        {
            var parameter = constructor.GetParameters()[i];
            var property = type.GetProperties().FirstOrDefault(candidate => string.Equals(candidate.Name, parameter.Name, StringComparison.OrdinalIgnoreCase));
            if (property is null) return item;
            arguments[i] = property.GetValue(item);
            if (Element(parameter.ParameterType) is { } element && (element == typeof(double) || element == typeof(float) || element == typeof(int))
                && arguments[i] is System.Collections.IEnumerable current && !current.Cast<object?>().Any())
            {
                var numbers = Array.CreateInstance(element, Elements);
                for (var n = 0; n < Elements; n++) numbers.SetValue(Convert.ChangeType(n + 1, element), n);
                arguments[i] = numbers;
                changed = true;
            }
        }
        if (!changed) return item;
        try { return constructor.Invoke(arguments); }
        catch (Exception) { return item; }
    }

    /// <summary>
    /// The control drawn with another data set: each collection's elements and each required <c>float</c> or <c>double</c> varied,
    /// the number of elements and every other argument kept (an index or a count is no data: it decides which part is drawn).
    /// Null when the control has no such data.
    /// </summary>
    private static Control? DataTwin(Control control)
    {
        if (control.Constructor is null || control.Override is not null) return null;
        var arguments = (object?[])control.Arguments.Clone();
        var changed = false;
        foreach (var parameter in control.Constructor.GetParameters())
        {
            var held = arguments[parameter.Position];
            if (held is float or double && !parameter.HasDefaultValue || Element(parameter.ParameterType) is not null && held is not null)
            {
                var varied = Vary(held, ref changed);
                arguments[parameter.Position] = varied;
            }
        }
        return changed ? control with { Arguments = arguments } : null;
    }

    private static object? Vary(object? value, ref bool changed)
    {
        switch (value)
        {
            case float number: changed = true; return number * 2 + 1;
            case double number: changed = true; return number * 2 + 1;
            case decimal number: changed = true; return number * 2 + 1;
            case null or string or bool or Delegate or VisualNode or Type: return value;
        }
        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum) return value;
        if (value is System.Collections.IEnumerable items)
        {
            var element = Element(type) ?? type.GetInterfaces().Select(Element).FirstOrDefault(found => found is not null);
            if (element is null) return value;
            var copies = new List<object?>();
            foreach (var item in items) copies.Add(Vary(item, ref changed));
            var array = Array.CreateInstance(element, copies.Count);
            for (var i = 0; i < copies.Count; i++) array.SetValue(copies[i], i);
            return array;
        }
        if (type.Assembly.GetName().Name?.StartsWith("eQuantic.", StringComparison.Ordinal) != true) return value;
        // A record or a class of the SDK: its widest constructor, each argument read from the member of its name and varied.
        var constructor = type.GetConstructors().OrderByDescending(candidate => candidate.GetParameters().Length).FirstOrDefault();
        if (constructor is null) return value;
        var arguments = new object?[constructor.GetParameters().Length];
        var any = false;
        for (var i = 0; i < arguments.Length; i++)
        {
            var parameter = constructor.GetParameters()[i];
            var property = type.GetProperties().FirstOrDefault(candidate => string.Equals(candidate.Name, parameter.Name, StringComparison.OrdinalIgnoreCase));
            if (property is null) return value;
            var inner = false;
            arguments[i] = Vary(property.GetValue(value), ref inner);
            any |= inner;
        }
        if (!any) return value;
        try { var made = constructor.Invoke(arguments); changed = true; return made; }
        catch (Exception) { return value; }
    }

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
