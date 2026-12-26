using System.Reflection;
using eQuantic.UI.Server;
using eQuantic.UI.Server.Assets;
using eQuantic.UI.Server.Authorization;
using eQuantic.UI.Server.Json;
using eQuantic.UI.Server.Metadata;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A type of the Server is public because an app meets it: it names one of the doors below, or a door's own signatures hand
/// it over. Everything else is how the server does its work, and internal, so that it can change after 1.0 (#2374): the
/// shell's template, the hot-reload stream, the renderer and the capabilities of a render were promised to every app, and
/// the template's helper offered <c>Set</c> on every <c>Dictionary&lt;string, string&gt;</c> of a Program.cs.
/// </summary>
public class TheServersPlumbingIsItsOwnTests
{
    private static readonly Assembly Server = typeof(UIOptions).Assembly;

    /// <summary>The types an app names without another type of the Server handing them over, with what for.</summary>
    private static readonly Dictionary<Type, string> Doors = new()
    {
        [typeof(UIExtensions)] = "AddUI, MapUI and the rest of what Program.cs calls",
        [typeof(CultureRouteExtensions)] = "UseCultureRoutes, for an app that configures the localization middleware itself",
        [typeof(AlternateUrls)] = "the address of a page in another language, for UseAlternateLinks",
        [typeof(IHandleMetadata)] = "a page implements it to state its title and its metadata",
        [typeof(IRequireAssets)] = "a component implements it to state its scripts and styles",
        [typeof(IComponentAssetProvider<>)] = "an app states the scripts and styles of a component it did not write",
        [typeof(IServerEventPublisher)] = "an app's own services ask for it to publish an event",
        [typeof(ServerActionAuthorizationService)] = "an app replaces who may call an action, asking the SDK's own first",
        [typeof(IServerActionRegistry)] = "an app reads the actions it answers, or registers one",
        [typeof(ConsentCookie)] = "a package that loads something only after the visitor consents reads the answer, as UseGtm does",
        [typeof(EqJson)] = "how a value is written for the browser, for an endpoint of the app's own that answers its pages",
        [typeof(ContentSecurityPolicyAttribute)] = "the SDK's generator writes it into the app's assembly",
    };

    [Fact]
    public void EveryPublicType_IsADoor_OrADoorHandsItOver()
    {
        var reached = Reached(Doors.Keys.Concat(Server.GetExportedTypes().Where(IsASection)));

        Server.GetExportedTypes().Where(type => !reached.Contains(type)).Select(type => type.FullName)
            .Should().BeEmpty("a type no app meets is the server's own, and internal: make it so, or name it above with what "
                + "an app does with it");
    }

    [Fact]
    public void ADoorThatAnotherHandsOver_IsNoDoor()
    {
        foreach (var door in Doors.Keys)
            Reached(Doors.Keys.Except([door]).Concat(Server.GetExportedTypes().Where(IsASection))).Should().NotContain(door,
                $"{door.Name} is reached without its line above, so the line says nothing");
    }

    /// <summary>What the server holds for itself is no field an app can read: the build's id was one.</summary>
    [Fact]
    public void NoPublicField_IsAnythingButAConstant() =>
        Server.GetExportedTypes().Where(type => !type.IsEnum)
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(field => !field.IsLiteral)
            .Select(field => $"{field.DeclaringType!.Name}.{field.Name}")
            .Should().BeEmpty();

    /// <summary>The settings of a section of the app's configuration, which it may also say with <c>services.Configure</c>.</summary>
    private static bool IsASection(Type type) => type.GetField("SectionName") is { IsLiteral: true };

    private static HashSet<Type> Reached(IEnumerable<Type> doors)
    {
        var reached = new HashSet<Type>();
        var waiting = new Queue<Type>(doors);
        while (waiting.TryDequeue(out var type))
        {
            if (!reached.Add(type)) continue;
            foreach (var named in Signatures(type).SelectMany(Named)) waiting.Enqueue(named);
        }

        return reached;
    }

    /// <summary>Every type the public face of <paramref name="type"/> says: what it derives from, and what its members take
    /// and answer.</summary>
    private static IEnumerable<Type> Signatures(Type type)
    {
        const BindingFlags Face = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
            | BindingFlags.DeclaredOnly;
        if (type.BaseType is { } parent) yield return parent;
        foreach (var face in type.GetInterfaces()) yield return face;
        foreach (var nested in type.GetNestedTypes()) yield return nested;
        foreach (var field in type.GetFields(Face).Where(field => field.IsPublic || field.IsFamily)) yield return field.FieldType;
        foreach (var method in type.GetMethods(Face).Cast<MethodBase>().Concat(type.GetConstructors(Face))
                     .Where(method => method.IsPublic || method.IsFamily))
        {
            foreach (var parameter in method.GetParameters()) yield return parameter.ParameterType;
            if (method is not MethodInfo answer) continue;
            yield return answer.ReturnType;
            foreach (var argument in answer.GetGenericArguments().SelectMany(argument => argument.GetGenericParameterConstraints()))
                yield return argument;
        }
    }

    /// <summary>The Server's own types <paramref name="type"/> names: itself, what an array or a reference holds, and what a
    /// generic one is made of.</summary>
    private static IEnumerable<Type> Named(Type type)
    {
        if (type.HasElementType) return Named(type.GetElementType()!);
        var arguments = type.IsGenericType ? type.GetGenericArguments().SelectMany(Named) : [];
        var bare = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        return bare.Assembly == Server && !bare.IsGenericParameter ? arguments.Append(bare) : arguments;
    }
}
