using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// A page makes its content anew on every build, and a component test tells whose the loaded data is by what the content
/// holds (<see cref="ContentText"/>, #2726). So every node of the vocabulary and the catalog, made twice from equal
/// arguments, has one text: one that holds an object of a class nothing tells but its instance would be another content on
/// each build, and a loader handed it would lose what it loaded. A class of the SDK's that is what it holds says so
/// (<see cref="ToldByWhatItHoldsAttribute"/>).
/// </summary>
public class CatalogContentTextTests
{
    /// <summary>The nodes told apart on purpose: each takes an object its page keeps, and two of those are two.</summary>
    private static readonly Dictionary<string, string> ToldByAnObjectThePageKeeps = new()
    {
        ["Focus"] = "its focus node",
        ["DatePicker"] = "its field's focus node",
        ["DateTimePicker"] = "its field's focus node",
        ["SearchField"] = "its field's focus node",
        ["FocusScope"] = "its scope's node",
        ["FormInput"] = "its form's controller",
        ["FormSubmit"] = "its form's controller",
        ["TableView"] = "its scroll",
        ["Theme"] = "its theme",
        ["CookieConsent"] = "it holds itself, the instance its page made last",
        ["FileUpload"] = "it holds itself, the instance its page made last",
    };

    /// <summary>The nodes no arguments made here are valid for.</summary>
    private static readonly HashSet<string> NotMadeHere =
        ["CustomMultiChildLayout", "CustomSingleChildLayout", "Drawing", "BottomNavigation", "NavigationRail"];

    private static IEnumerable<Type> Nodes => new[]
        {
            typeof(VisualNode).Assembly, typeof(eQuantic.UI.Components.Button).Assembly, typeof(eQuantic.UI.Charts.BarChart).Assembly,
        }
        .SelectMany(assembly => assembly.GetExportedTypes())
        .Where(type => typeof(VisualNode).IsAssignableFrom(type) && !type.IsAbstract && type.GetConstructors().Length > 0);

    [Fact]
    public void EveryNodeMadeTwiceFromTheSameArguments_HasOneText()
    {
        var (apart, unmade, made) = (new List<string>(), new List<string>(), 0);
        foreach (var node in Nodes)
        {
            var name = node.Name.Split('`')[0];
            var isMade = false;
            foreach (var withOptional in new[] { false, true })
            {
                if (Make(node, withOptional) is not { } one || Make(node, withOptional) is not { } other) continue;
                isMade = true;
                if (ContentText.Of(one) is not string text || !text.Equals(ContentText.Of(other))) apart.Add(name);
            }

            if (isMade) made++;
            else unmade.Add(name);
        }

        made.Should().BeGreaterThan(100, "the catalog is what this reads");
        unmade.Should().BeSubsetOf(NotMadeHere);
        apart.Distinct().Should().BeEquivalentTo(ToldByAnObjectThePageKeeps.Keys);
    }

    private static object? Make(Type node, bool withOptional)
    {
        try
        {
            return Value(node, withOptional, 0);
        }
        // A constructor refuses what is out of its range.
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>A value of <paramref name="type"/>, the same one each time it is asked.</summary>
    private static object? Value(Type type, bool withOptional, int depth)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string) || type == typeof(object)) return "x";
        if (type == typeof(bool)) return true;
        if (type.IsPrimitive) return Convert.ChangeType(1, type);
        if (type.IsEnum) return Enum.GetValues(type).GetValue(0);
        if (type == typeof(DateOnly)) return new DateOnly(2026, 12, 25);
        if (type == typeof(DateTime)) return new DateTime(2026, 12, 25);
        if (type == typeof(VisualNode)) return new Text("content");
        if (typeof(Delegate).IsAssignableFrom(type)) return Handler(type);
        if (type.IsArray) return Filled(type.GetElementType()!, withOptional, depth);
        if (type is { IsGenericType: true, IsInterface: true })
        {
            var taken = type.GetGenericArguments();
            if (taken.Length == 1 && type.IsAssignableFrom(taken[0].MakeArrayType())) return Filled(taken[0], withOptional, depth);
            if (taken.Length == 2 && typeof(Dictionary<,>).MakeGenericType(taken) is var map && type.IsAssignableFrom(map)) return Activator.CreateInstance(map);
        }

        if (depth > 6) return null;
        if (type.IsAbstract)
            return type.Assembly.GetExportedTypes()
                .Where(one => !one.IsAbstract && !one.ContainsGenericParameters && type.IsAssignableFrom(one) && one.GetConstructors().Length > 0)
                .OrderBy(one => one.Name, StringComparer.Ordinal).FirstOrDefault() is { } first ? Value(first, withOptional, depth + 1) : null;
        if (type.ContainsGenericParameters) type = type.MakeGenericType([.. type.GetGenericArguments().Select(_ => typeof(string))]);
        Exception? refused = null;
        foreach (var constructor in type.GetConstructors().OrderByDescending(one => one.GetParameters().Length))
        {
            try
            {
                return constructor.Invoke(BindingFlags.OptionalParamBinding, null, [.. constructor.GetParameters().Select(parameter => parameter.IsOptional && !withOptional
                    ? Type.Missing
                    : Value(parameter.ParameterType, withOptional, depth + 1))], null);
            }
            catch (Exception failure)
            {
                refused = failure;
            }
        }

        return type.IsValueType ? Activator.CreateInstance(type) : throw refused ?? new MissingMethodException(type.Name);
    }

    private static Array Filled(Type item, bool withOptional, int depth)
    {
        IList items = Array.CreateInstance(item, 1);
        items[0] = Value(item, withOptional, depth + 1);
        return (Array)items;
    }

    private static Delegate Handler(Type type)
    {
        var invoke = type.GetMethod("Invoke")!;
        return Expression.Lambda(type,
            invoke.ReturnType == typeof(void) ? Expression.Empty() : Expression.Default(invoke.ReturnType),
            invoke.GetParameters().Select(parameter => Expression.Parameter(parameter.ParameterType))).Compile();
    }
}
