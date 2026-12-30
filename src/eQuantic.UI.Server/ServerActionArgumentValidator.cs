using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using eQuantic.UI.Server.Json;

namespace eQuantic.UI.Server;

/// <summary>
/// A Server Action's arguments checked against their DataAnnotations before the action runs (#1984): a
/// parameter's own attributes, every attribute and <see cref="IValidatableObject"/> of a model, and the same,
/// recursively, for each property that holds a model and each element of a collection.
/// <para>
/// The walk is the SDK's own over .NET's <see cref="Validator"/>, which checks one object's own properties and
/// never descends into a nested one. The mechanism .NET 10 has for the descent, <c>Microsoft.Extensions.Validation</c>,
/// discovers a type only from a minimal-API endpoint or a <c>[ValidatableType]</c> the developer would write, and
/// its host API is experimental (ASP0029). The errors are keyed as it keys them, by their path from the argument
/// (<c>Name</c>, <c>Address.PostalCode</c>, <c>Items[0].Name</c>), a scalar argument and a collection by its
/// parameter's name, so the walk is replaced by it, when that API leaves evaluation, without a page noticing.
/// </para>
/// <para>
/// A value tuple and a pair are entered as the array they cross as (#3110), each item named as .NET names it
/// (<c>Item1.Name</c>, <c>Value.Name</c>): what a tuple's author calls an item is not in the value.
/// </para>
/// <para>
/// A dictionary is not entered: a key is the caller's text, which a
/// path never carries (<c>Microsoft.Extensions.Validation</c> enters none either), in a dictionary class of the app's too. A model kept as a dictionary's value
/// is validated by the action.
/// </para>
/// <para>
/// It enters only what can hold a rule. Each type's shape is read once: whether it carries rules of its own, and
/// which of its properties lead, through any depth of models, to a type that does. A model whose graph carries no
/// rule is never read, so an action whose arguments have no DataAnnotations runs as it did before validation
/// existed, at the cost of one cached lookup per argument.
/// </para>
/// </summary>
internal sealed class ServerActionArgumentValidator
{
    /// <summary>How deep the walk enters models before it refuses to go on, the depth
    /// <c>Microsoft.Extensions.Validation</c> stops at. A page's call cannot reach it: the request is read with a
    /// depth of 32, the envelope's two levels included. A graph that does is the app's own, a getter that builds a
    /// new model on every read, and the walk ends there rather than going on forever.</summary>
    internal const int MaxDepth = 32;

    /// <summary>How many messages a refusal carries before the walk stops, the number MVC's
    /// <c>MaxModelValidationErrors</c> stops at. A caller that sends a collection of a hundred thousand empty
    /// models is answered with the first of their errors, and the walk does not go on running the rest's rules.</summary>
    internal const int MaxErrors = 200;

    private readonly Func<Type, bool> _isModel;
    private readonly ConcurrentDictionary<Type, bool> _ownRules = new();
    private readonly ConcurrentDictionary<Type, bool> _reaches = new();
    private readonly ConcurrentDictionary<Type, PropertyInfo[]> _descents = new();

    /// <summary>A walk over the models <paramref name="isModel"/> names: the types an action may receive, which
    /// are the app's own. Every other type is a value, its own attributes answered by its holder's.</summary>
    public ServerActionArgumentValidator(Func<Type, bool> isModel) => _isModel = isModel;

    /// <summary>
    /// The errors of <paramref name="arguments"/>, the deserialized arguments of <paramref name="action"/> in its
    /// parameters' order, as a map from each failing path to its messages, written in the current culture. Empty
    /// when every argument holds.
    /// </summary>
    [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
    public Dictionary<string, string[]> Validate(MethodInfo action, IReadOnlyList<object?> arguments, IServiceProvider services)
    {
        var walk = new Walk(this, services);
        var parameters = action.GetParameters();
        for (var i = 0; i < parameters.Length && i < arguments.Count; i++)
            walk.Argument(parameters[i], arguments[i]);
        return walk.Errors.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray());
    }

    /// <summary>Whether a model of <paramref name="type"/> carries rules of its own: a validation attribute on the
    /// type or on one of its properties, a buddy class that may carry them, or <see cref="IValidatableObject"/>.</summary>
    private bool OwnRules(Type type) => _ownRules.GetOrAdd(type, static type =>
        typeof(IValidatableObject).IsAssignableFrom(type)
        || type.IsDefined(typeof(ValidationAttribute), inherit: true)
        || type.IsDefined(typeof(MetadataTypeAttribute), inherit: true)
        // Attribute.IsDefined, not PropertyInfo.IsDefined: a property's own IsDefined ignores `inherit`, so an override
        // that carried its base's [Required] read as ruleless, where the Validator's TypeDescriptor enforces it.
        || Readable(type).Any(property => Attribute.IsDefined(property, typeof(ValidationAttribute), inherit: true)));

    /// <summary>Whether a value of <paramref name="type"/> can lead to a rule: a model with rules of its own, or one
    /// a property of it leads from, at any depth, a type the walk cannot see past (an interface, an abstract
    /// class, <see cref="object"/>, a collection that does not say its element) counted as one that can. Read once
    /// per type, over the graph of its types, which a cycle in it does not make endless.</summary>
    private bool Reaches(Type type) => _reaches.GetOrAdd(type, start =>
    {
        var seen = new HashSet<Type> { start };
        var next = new Queue<Type>([start]);
        while (next.TryDequeue(out var at))
        {
            if (Opaque(at)) return true;
            if (IsDictionary(at)) continue;
            if (IsCollection(at))
            {
                if (ElementOf(at) is not { } element) return true;
                if (Holder(element) is { } held && seen.Add(held)) next.Enqueue(held);
                continue;
            }
            if (EqJson.Positions(at) is { } places)
            {
                foreach (var place in places)
                    if (Holder(place.Type) is { } held && seen.Add(held)) next.Enqueue(held);
                continue;
            }
            if (!_isModel(at)) continue;
            if (OwnRules(at)) return true;
            foreach (var property in Readable(at))
                if (Holder(property.PropertyType) is { } held && seen.Add(held)) next.Enqueue(held);
        }
        return false;
    });

    /// <summary>The properties of a model of <paramref name="type"/> the walk reads: those whose type can lead to
    /// a rule, read once.</summary>
    private PropertyInfo[] Descents(Type type) => _descents.GetOrAdd(type, type =>
        Readable(type).Where(property => Holder(property.PropertyType) is { } held && Reaches(held)).ToArray());

    /// <summary>What a property's type leads the walk to: the type itself, a collection's element type, or nothing
    /// for a scalar, whose attributes its holder answers for.</summary>
    private static Type? Holder(Type type)
    {
        // A nullable struct model is the struct: boxed, a value of it is one.
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (IsScalar(type)) return null;
        if (!IsCollection(type)) return type;
        var element = ElementOf(type);
        return element is null || Holder(element) is not null ? type : null;
    }

    private static Type? ElementOf(Type collection)
    {
        if (collection.IsArray) return collection.GetElementType();
        var enumerable = collection.IsGenericType && collection.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? collection
            : collection.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return enumerable?.GetGenericArguments()[0];
    }

    /// <summary>A dictionary, one of the app's own included, whose pairs a list's would be entered as.</summary>
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "The walk declares RequiresUnreferencedCode.")]
    private static bool IsDictionary(Type type) => type.GetInterfaces().Prepend(type).Any(contract => contract.IsGenericType
        && (contract.GetGenericTypeDefinition() == typeof(IDictionary<,>) || contract.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));

    private static bool IsCollection(Type type) => type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);

    /// <summary>A type the walk cannot see past by its declaration, what it holds being decided by the value:
    /// <see cref="object"/>, an interface that is no collection, an abstract model, and a model that declares the
    /// types the deserializer may hand in its place (<see cref="JsonDerivedTypeAttribute"/>), whose rules are the
    /// derived type's.</summary>
    private bool Opaque(Type type) =>
        type == typeof(object)
        || !IsCollection(type) && (type.IsInterface
            || _isModel(type) && (type.IsAbstract || type.IsDefined(typeof(JsonDerivedTypeAttribute), inherit: false)));

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "The walk declares RequiresUnreferencedCode.")]
    private static IEnumerable<PropertyInfo> Readable(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0 && property.GetMethod is { IsPublic: true });

    private static bool IsScalar(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying.IsPrimitive || underlying.IsEnum || underlying == typeof(string)
            || underlying == typeof(decimal) || underlying == typeof(DateTime) || underlying == typeof(DateTimeOffset)
            || underlying == typeof(DateOnly) || underlying == typeof(TimeOnly) || underlying == typeof(TimeSpan)
            || underlying == typeof(Guid) || underlying == typeof(Uri);
    }

    /// <summary>One call's walk: the errors it found, and the objects it has entered, which it never enters
    /// twice, so a cycle in a model graph ends. It stops at <see cref="MaxErrors"/> messages.</summary>
    private sealed class Walk(ServerActionArgumentValidator shapes, IServiceProvider services)
    {
        private readonly HashSet<object> _entered = new(ReferenceEqualityComparer.Instance);
        private int _messages;

        public Dictionary<string, List<string>> Errors { get; } = new(StringComparer.Ordinal);

        /// <summary>The refusal holds as many messages as it carries: the walk goes no further.</summary>
        private bool Full => _messages >= MaxErrors;

        [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
        public void Argument(ParameterInfo parameter, object? value)
        {
            if (Full) return;
            var name = parameter.Name ?? string.Empty;
            var attributes = parameter.GetCustomAttributes<ValidationAttribute>(inherit: true).ToList();
            if (attributes.Count > 0)
            {
                var context = new ValidationContext(value ?? parameter, services, items: null)
                {
                    MemberName = name,
                    DisplayName = parameter.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? name,
                };
                var results = new List<ValidationResult>();
                if (!Validator.TryValidateValue(value!, context, results, attributes))
                    foreach (var result in results) Add(name, result.ErrorMessage);
            }

            if (value is not null) Enter(value, string.Empty, name, depth: 0);
        }

        /// <summary>Enters <paramref name="value"/> when it can lead to a rule: a model at <paramref name="path"/>,
        /// or a collection whose elements are named under <paramref name="collectionPath"/>.</summary>
        [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
        private void Enter(object value, string path, string collectionPath, int depth)
        {
            var type = value.GetType();
            if (!shapes.Reaches(type)) return;
            if (shapes._isModel(type)) Model(value, path, depth);
            else if (EqJson.Positions(type) is { } places)
            {
                if (depth >= MaxDepth)
                    throw new InvalidOperationException(
                        $"A Server Action's argument nests tuples deeper than {MaxDepth} levels at '{path}', which its validation does not walk.");
                var items = EqJson.PlacedIn(value);
                for (var i = 0; i < places.Count && !Full; i++)
                    if (items[i] is { } item)
                        Enter(item, Join(path, places[i].Name), Join(path, places[i].Name), depth + 1);
            }
            else if (value is IEnumerable elements and not string)
            {
                // A collection of collections is entered too, each level one deeper, and a collection is entered
                // once, so one that holds itself ends the walk.
                if (depth >= MaxDepth)
                    throw new InvalidOperationException(
                        $"A Server Action's argument nests collections deeper than {MaxDepth} levels at '{collectionPath}', which its validation does not walk.");
                if (!_entered.Add(value)) return;
                var index = 0;
                foreach (var element in elements)
                {
                    if (Full) return;
                    if (element is not null)
                    {
                        var at = $"{collectionPath}[{index}]";
                        if (shapes._isModel(element.GetType())) Enter(element, at, at, depth);
                        else Enter(element, at, at, depth + 1);
                    }
                    index++;
                }
            }
        }

        [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
        private void Model(object model, string path, int depth)
        {
            if (depth >= MaxDepth)
                throw new InvalidOperationException(
                    $"A Server Action's argument nests models deeper than {MaxDepth} levels at '{path}', which its validation does not walk.");
            if (Full || !_entered.Add(model)) return;

            var type = model.GetType();
            if (shapes.OwnRules(type))
            {
                var results = new List<ValidationResult>();
                if (!Validator.TryValidateObject(model, new ValidationContext(model, services, items: null), results,
                        validateAllProperties: true))
                    foreach (var result in results)
                    {
                        var members = result.MemberNames.ToList();
                        if (members.Count == 0) Add(path, result.ErrorMessage);
                        foreach (var member in members) Add(Join(path, member), result.ErrorMessage);
                    }
            }

            foreach (var property in shapes.Descents(type))
                if (!Full && property.GetValue(model) is { } held)
                    Enter(held, Join(path, property.Name), Join(path, property.Name), depth + 1);
        }

        private void Add(string path, string? message)
        {
            if (Full) return;
            _messages++;
            if (!Errors.TryGetValue(path, out var messages)) Errors[path] = messages = [];
            messages.Add(message ?? string.Empty);
        }

        private static string Join(string path, string member) => path.Length == 0 ? member : $"{path}.{member}";
    }
}
