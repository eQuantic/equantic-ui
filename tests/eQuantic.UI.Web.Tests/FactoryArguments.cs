using System.Linq.Expressions;
using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What it takes to CALL a factory and the constructor it mirrors: plausible arguments for a
/// mirrored prefix, the value an omitted argument really carries, and a value distinguishable from
/// it. <c>UiFactoryConformanceTests</c> asks the questions; this answers "with what". The native
/// suite links this file too, to build every component for the semantics parity fixture (#339), so
/// it names the tests of one project in words rather than a reference the other cannot resolve.
///
/// <para>
/// It lives in a type of its own because it is machinery rather than a rule — the tests beside it
/// read as the contract they state, and this reads as reflection. Every entry point is TOTAL: a
/// type it cannot build or vary is reported by name and fails the test that asked, never skipped.
/// </para>
/// </summary>
internal static class FactoryArguments
{
    /// <summary>
    /// Plausible arguments for a mirrored prefix, so the factory and its constructor can both be
    /// CALLED. Total on purpose: a type it cannot build is reported by name and fails the test,
    /// never skipped — a check that steps over what it cannot construct answers "green" for exactly
    /// the factories nobody measured.
    /// </summary>
    internal static bool For(ParameterInfo[] parameters, out object?[] arguments, out string why) =>
        TryArguments(parameters, 0, out arguments, out why);

    private static bool TryArguments(ParameterInfo[] parameters, int depth,
        out object?[] arguments, out string why)
    {
        arguments = new object?[parameters.Length];
        why = "";
        var nullability = new NullabilityInfoContext();
        for (var i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            if (parameter.HasDefaultValue)
            {
                arguments[i] = Omitted(parameter);
                continue;
            }

            // A parameter the signature says may be null takes null: it is a legal argument, it is
            // the same on both sides, and building one would measure nothing the comparison reads.
            if (!parameter.ParameterType.IsValueType
                && nullability.Create(parameter).WriteState == NullabilityState.Nullable)
                continue;

            if (parameter.Member.DeclaringType is { } owner
                && Checked.TryGetValue((owner.Name, parameter.Name!), out var check))
            {
                arguments[i] = check();
                continue;
            }
            if (!TryMake(parameter.ParameterType, depth, out var made))
            {
                why = $"nothing plausible to pass for `{parameter.Name}` "
                    + $"({parameter.ParameterType.Name})";
                return false;
            }
            arguments[i] = made;
        }
        return true;
    }

    /// <summary>
    /// What an omitted argument IS at the call site. <c>= default</c> on a struct carries no
    /// metadata constant, so <see cref="ParameterInfo.DefaultValue"/> answers <c>null</c> where C#
    /// passes an all-zero value — the one case where the metadata and the language disagree.
    /// </summary>
    internal static object? Omitted(ParameterInfo parameter) =>
        parameter.DefaultValue is null && parameter.ParameterType.IsValueType
            ? Activator.CreateInstance(parameter.ParameterType)
            : parameter.DefaultValue;

    internal static readonly Type[] CollectionInterfaces =
    [
        typeof(IReadOnlyList<>), typeof(IReadOnlyCollection<>), typeof(IEnumerable<>),
        typeof(IList<>), typeof(ICollection<>),
    ];

    /// <summary>
    /// An argument a constructor checks beyond its type, by the type that declares it and the parameter's name: the
    /// value the type gives (a zero size, no destinations, no action) is one each of these refuses. Their factories
    /// had no tail until every factory took a key (#2500), so nothing called them with what this builds before.
    /// </summary>
    private static readonly Dictionary<(string Type, string Parameter), Func<object>> Checked = new()
    {
        [("Vector", "size")] = () => 24f,
        [("Drawing", "width")] = () => SizeValue.Fill,
        [("BottomNavigation", "items")] = () => Destinations(3),
        [("NavigationRail", "items")] = () => Destinations(3),
        [("Dialog", "actions")] = () => new eQuantic.UI.Components.DialogAction[] { new(new Text("x")) },
    };

    private static eQuantic.UI.Components.NavItem[] Destinations(int count) =>
        Enumerable.Range(0, count).Select(at => new eQuantic.UI.Components.NavItem(new Text("x"), $"x{at}")).ToArray();

    /// <summary>
    /// The other value of an argument whose type does not say which one its constructor takes: one more destination,
    /// a loop's other repeat, a size a field has, a kind an abstract slot is one of.
    /// </summary>
    private static readonly Dictionary<(string Type, string Parameter), Func<object>> Another = new()
    {
        [("Box", "style")] = () => new BoxStyle { Width = SizeValue.Fill },
        [("Text", "gradient")] = () =>
            new LinearGradient(GradientDirection.ToBottom, [new ColorToken(Color.Black), new ColorToken(Color.White)]),
        [("LayoutId", "id")] = () => "varied",
        [("CameraPreview", "session")] = () => new StillCamera(),
        [("LoopMotion", "repeat")] = () => AnimationRepeat.Reverse,
        [("LoopMotion", "phase")] = () => 0.5f,
        [("WebFrame", "content")] = () => WebContent.Url("/varied"),
        [("TextInput", "size")] = () => SizeVariant.Medium,
        [("NumberInput", "size")] = () => SizeVariant.Medium,
        [("MoneyInput", "size")] = () => SizeVariant.Medium,
        [("BottomNavigation", "items")] = () => Destinations(4),
        [("NavigationRail", "items")] = () => Destinations(4),
        [("Dialog", "actions")] = () =>
            new eQuantic.UI.Components.DialogAction[] { new(new Text("x")), new(new Text("y")) },
    };

    private static bool TryMake(Type type, int depth, out object? value)
    {
        value = null;
        // A node needing five nested builds is not a plausible argument, it is a runaway.
        if (depth > 4) return false;
        if (type == typeof(string)) { value = "x"; return true; }
        if (typeof(Delegate).IsAssignableFrom(type)) { value = NoOp(type); return true; }
        if (type.IsArray) { value = Array.CreateInstance(type.GetElementType()!, 0); return true; }
        if (type.IsGenericType && CollectionInterfaces.Contains(type.GetGenericTypeDefinition()))
        {
            value = Array.CreateInstance(type.GetGenericArguments()[0], 0);
            return true;
        }
        if (type.IsValueType) { value = Activator.CreateInstance(type); return true; }
        // The vocabulary's own base: any leaf will do, and Text is the one every screen has.
        if (type == typeof(VisualNode)) { value = new Text("x"); return true; }
        // An editing surface's model is an interface in the vocabulary and a class in its engine; the
        // engine's controller is the one every such surface is built with.
        if (type == typeof(ICodeSurfaceModel)) { value = new eQuantic.UI.Code.CodeEditorController("x"); return true; }
        if (type == typeof(ISheetSurfaceModel)) { value = new eQuantic.UI.Sheet.SheetController(); return true; }
        // A text entry's formatter is an interface in the vocabulary and a class in the mask engine; a mask is the one
        // the SDK ships, and each is a new instance, so a varied argument is told apart from the first (#1974).
        if (type == typeof(ITextInputFormatter)) { value = new eQuantic.UI.Masking.MaskFormatter("0"); return true; }
        // A table viewport's axes and its scroll are interfaces in the vocabulary and classes in the
        // components: a uniform axis and a fresh scroll are what every TableView builds one with.
        if (type == typeof(TableSpans)) { value = new eQuantic.UI.Components.UniformTableSpans(10, 20); return true; }
        if (type == typeof(ITableScrollModel)) { value = new eQuantic.UI.Components.TableScroll(); return true; }
        // A theme is an interface the vocabulary implements; one laid over its own is a new instance each
        // time, so a varied argument is told apart from the first.
        if (type == typeof(IAppTheme)) { value = PhotonTheme.Instance.With(); return true; }
        // A picture states its size: an image of one with no size, and no width or height, is refused (#682).
        if (type == typeof(ImageSource)) { value = new ImageSource("x", 40, 20); return true; }
        // A policy refuses a largest size of zero, which is what a long defaults to.
        if (type == typeof(UploadPolicy)) { value = new UploadPolicy("x", [], 1); return true; }
        // A layout's delegate is a class the app derives (#1556): one that keeps the defaults is a delegate.
        if (type == typeof(MultiChildLayoutDelegate)) { value = new DefaultMultiChildLayout(); return true; }
        if (type == typeof(SingleChildLayoutDelegate)) { value = new DefaultSingleChildLayout(); return true; }
        // A mask is a closed set whose kinds hold what a gradient needs: one stop, fully opaque, is the plainest
        // one every kind accepts (#1938).
        if (type == typeof(OpacityGradient)) { value = new LinearOpacityGradient(90, [new OpacityStop(0, 1)]); return true; }
        // A brush is a closed set too, and a plain colour is what a line's background is written with (#2146).
        if (type == typeof(Brush)) { value = new SolidBrush(new ColorToken(Color.Black)); return true; }
        if (type.IsAbstract || type.IsInterface) return false;

        foreach (var ctor in type.GetConstructors().OrderBy(c => c.GetParameters().Length))
        {
            if (!TryArguments(ctor.GetParameters(), depth + 1, out var arguments, out _)) continue;
            try
            {
                value = ctor.Invoke(arguments);
                return true;
            }
            catch (TargetInvocationException)
            {
                // A constructor that refuses these arguments is not the one to build with.
            }
        }
        return false;
    }

    /// <summary>A delegate of the right shape that does nothing — any signature, no reflection
    /// over the callee, and the same instance kind on both sides of the comparison.</summary>
    private static Delegate NoOp(Type delegateType)
    {
        var invoke = delegateType.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters()
            .Select(parameter => Expression.Parameter(parameter.ParameterType)).ToArray();
        var body = invoke.ReturnType == typeof(void)
            ? (Expression)Expression.Empty()
            : Expression.Default(invoke.ReturnType);
        return Expression.Lambda(delegateType, body, parameters).Compile();
    }

    /// <summary>A value of <paramref name="parameter"/> its constructor takes, different from <paramref name="from"/>:
    /// the one <see cref="Another"/> names, or one its type gives.</summary>
    internal static bool TryVary(ParameterInfo parameter, object? from, out object? value)
    {
        if (parameter.Member.DeclaringType is { } owner && Another.TryGetValue((owner.Name, parameter.Name!), out var another))
        {
            value = another();
            return !Equals(value, from);
        }
        return TryVary(parameter.ParameterType, from, 0, out value);
    }

    /// <summary>
    /// A value DIFFERENT from the one omitting the argument gives, which is the only way to ask
    /// whether a body applies what it declares: a dropped tail answers with the omitted value, and
    /// nothing but a distinguishable one tells the two apart. Total, like
    /// <see cref="TryMake"/>: a type it cannot vary is named and fails.
    /// </summary>
    internal static bool TryVary(Type type, object? from, int depth, out object? value)
    {
        value = null;
        if (depth > 4) return false;

        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            // A nullable tail's two states ARE the distinction: null becomes a value, a value null.
            if (from is null) return TryVary(underlying, Activator.CreateInstance(underlying), depth + 1, out value)
                || TryMake(underlying, depth + 1, out value);
            value = null;
            return true;
        }

        if (type == typeof(bool)) { value = !(bool)from!; return true; }
        if (type == typeof(string)) { value = (string?)from == "varied" ? "other" : "varied"; return true; }
        if (type.IsEnum)
        {
            value = Enum.GetValues(type).Cast<object>().FirstOrDefault(member => !Equals(member, from));
            return value is not null;
        }
        // One more, or 1 where the argument left out is a bound with nothing above it: an unbounded extent
        // (float.PositiveInfinity) or the end of a type's own range (int.MaxValue).
        if (type == typeof(float)) { value = from is float at && MathF.Abs(at) < 1e6f ? at + 1 : 1f; return true; }
        if (type == typeof(double)) { value = from is double at && Math.Abs(at) < 1e6 ? at + 1 : 1d; return true; }
        if (type.IsPrimitive || type == typeof(decimal))
        {
            try
            {
                value = Convert.ChangeType(Convert.ToDecimal(from) + 1, type);
            }
            catch (OverflowException)
            {
                value = Convert.ChangeType(1, type);
            }
            return true;
        }
        if (typeof(Delegate).IsAssignableFrom(type))
        {
            value = NoOp(type);
            return from is null || !Equals(value, from);
        }
        if (!type.IsValueType && from is null) return TryMake(type, depth + 1, out value);

        // A list's two states are empty and not: an empty one gains an element, one with elements
        // empties. The element is built when it can be and left at its default when it cannot (an
        // interface the engine implements), because a list of one null is still not an empty list.
        if (type.IsArray || type.IsGenericType && CollectionInterfaces.Contains(type.GetGenericTypeDefinition()))
        {
            var element = type.IsArray ? type.GetElementType()! : type.GetGenericArguments()[0];
            var items = Array.CreateInstance(element,
                from is System.Collections.IEnumerable sequence && sequence.Cast<object?>().Any() ? 0 : 1);
            if (items.Length == 1 && TryMake(element, depth + 1, out var item)) items.SetValue(item, 0);
            value = items;
            return true;
        }

        // A mask is told apart by being another kind: a linear one becomes a radial one, and the reverse.
        if (type == typeof(OpacityGradient))
        {
            value = from is LinearOpacityGradient
                ? new RadialOpacityGradient(new Point(0.5f, 0.5f), default, [new OpacityStop(0, 1)])
                : new LinearOpacityGradient(90, [new OpacityStop(0, 1)]);
            return true;
        }

        // An abstract slot already holding a value takes another instance of the leaf it is built
        // with: a node, a model, an axis. A class without value equality is told apart by being new.
        if (type.IsAbstract || type.IsInterface)
            return TryMake(type, depth + 1, out value) && !Equals(value, from);

        // Anything else — a struct like CornerRadii, or a class already holding a value — is varied
        // through its own widest constructor, with every argument varied in turn.
        foreach (var ctor in type.GetConstructors().OrderByDescending(c => c.GetParameters().Length))
        {
            var ctorParameters = ctor.GetParameters();
            if (ctorParameters.Length == 0) continue;
            if (!TryArguments(ctorParameters, depth + 1, out var arguments, out _)) continue;
            for (var i = 0; i < arguments.Length; i++)
                if (TryVary(ctorParameters[i].ParameterType, arguments[i], depth + 1, out var varied))
                    arguments[i] = varied;
            try
            {
                var made = ctor.Invoke(arguments);
                if (Equals(made, from)) continue;
                value = made;
                return true;
            }
            catch (TargetInvocationException)
            {
                // Not the constructor to vary through.
            }
        }
        return false;
    }

    /// <summary>A camera with no frame yet.</summary>
    private sealed class StillCamera : ICameraSession
    {
        public string Id => "still";
        public int FrameWidth => 0;
        public int FrameHeight => 0;
        public byte[]? FrameBytes => null;
        public int FrameVersion => 0;
        public ImageData? Capture() => null;
        public void Dispose() { }
    }

    private sealed class DefaultMultiChildLayout : MultiChildLayoutDelegate;

    private sealed class DefaultSingleChildLayout : SingleChildLayoutDelegate;
}
