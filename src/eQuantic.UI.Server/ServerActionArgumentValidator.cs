using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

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
/// </summary>
internal static class ServerActionArgumentValidator
{
    /// <summary>Each model type's properties that may hold another model, read once.</summary>
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Descents = new();

    /// <summary>
    /// The errors of <paramref name="arguments"/>, the deserialized arguments of <paramref name="action"/> in its
    /// parameters' order, as a map from each failing path to its messages, written in the current culture. Empty
    /// when every argument holds. <paramref name="isModel"/> says which types are models the walk enters: the
    /// types the action may receive, which are the app's own.
    /// </summary>
    [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
    public static Dictionary<string, string[]> Validate(MethodInfo action, IReadOnlyList<object?> arguments,
        Func<Type, bool> isModel, IServiceProvider services)
    {
        var walk = new Walk(isModel, services);
        var parameters = action.GetParameters();
        for (var i = 0; i < parameters.Length && i < arguments.Count; i++)
            walk.Argument(parameters[i], arguments[i]);
        return walk.Errors.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray());
    }

    /// <summary>One call's walk: the errors it found, and the objects it has entered, which it never enters
    /// twice, so a cycle in a model graph ends.</summary>
    private sealed class Walk(Func<Type, bool> isModel, IServiceProvider services)
    {
        private readonly HashSet<object> _entered = new(ReferenceEqualityComparer.Instance);

        public Dictionary<string, List<string>> Errors { get; } = new(StringComparer.Ordinal);

        [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
        public void Argument(ParameterInfo parameter, object? value)
        {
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

            if (value is null) return;
            if (isModel(value.GetType())) Model(value, string.Empty);
            else if (value is IEnumerable elements and not string) Elements(elements, name);
        }

        [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
        private void Model(object model, string path)
        {
            if (!_entered.Add(model)) return;

            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(model, new ValidationContext(model, services, items: null), results,
                    validateAllProperties: true))
                foreach (var result in results)
                {
                    var members = result.MemberNames.ToList();
                    if (members.Count == 0) Add(path, result.ErrorMessage);
                    foreach (var member in members) Add(Join(path, member), result.ErrorMessage);
                }

            foreach (var property in Descents.GetOrAdd(model.GetType(), Holders))
            {
                if (property.GetValue(model) is not { } held) continue;
                if (isModel(held.GetType())) Model(held, Join(path, property.Name));
                else if (held is IEnumerable elements and not string) Elements(elements, Join(path, property.Name));
            }
        }

        [RequiresUnreferencedCode("DataAnnotations validation reads the members of the arguments' types by reflection.")]
        private void Elements(IEnumerable elements, string path)
        {
            var index = 0;
            foreach (var element in elements)
            {
                if (element is not null && isModel(element.GetType())) Model(element, $"{path}[{index}]");
                index++;
            }
        }

        private void Add(string path, string? message)
        {
            if (!Errors.TryGetValue(path, out var messages)) Errors[path] = messages = [];
            messages.Add(message ?? string.Empty);
        }

        private static string Join(string path, string member) => path.Length == 0 ? member : $"{path}.{member}";

        /// <summary>A type's public instance properties that can be read and may hold a model or a collection
        /// of them: none of the scalars a model's own attributes already answer for.</summary>
        [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "The walk declares RequiresUnreferencedCode.")]
        private static PropertyInfo[] Holders(Type type) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.CanRead && property.GetIndexParameters().Length == 0
                    && property.GetMethod is { IsPublic: true } && !IsScalar(property.PropertyType))
                .ToArray();

        private static bool IsScalar(Type type)
        {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;
            return underlying.IsPrimitive || underlying.IsEnum || underlying == typeof(string)
                || underlying == typeof(decimal) || underlying == typeof(DateTime) || underlying == typeof(DateTimeOffset)
                || underlying == typeof(DateOnly) || underlying == typeof(TimeOnly) || underlying == typeof(TimeSpan)
                || underlying == typeof(Guid) || underlying == typeof(Uri);
        }
    }
}
