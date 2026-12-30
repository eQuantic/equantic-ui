using System.Reflection;
using System.Text.Json.Serialization.Metadata;

namespace eQuantic.UI.Server.Json;

/// <summary>
/// A <see cref="Stack{T}"/> is written from its top, the order it enumerates in, by .NET and by the browser alike.
/// System.Text.Json reads that array by pushing each item in turn, so what was on top arrived at the bottom, and an action
/// popped the first thing the page had pushed (#3183).
/// </summary>
internal static class StackOrder
{
    private static readonly MethodInfo Turned = typeof(StackOrder).GetMethod(nameof(TurnOver), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>Has each stack turned over once it is read, so its top is the item the array began with.</summary>
    public static void Keep(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Enumerable || !type.Type.IsGenericType || type.Type.GetGenericTypeDefinition() != typeof(Stack<>)) return;
        type.OnDeserialized = Turned.MakeGenericMethod(type.Type.GetGenericArguments()).CreateDelegate<Action<object>>();
    }

    private static void TurnOver<T>(object read)
    {
        var stack = (Stack<T>)read;
        var items = stack.ToArray();
        stack.Clear();
        foreach (var item in items) stack.Push(item);
    }
}
