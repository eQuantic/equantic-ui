using System.Reflection;
using System.Text;
using eQuantic.UI.Codegen;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Build;

/// <summary>
/// Generates what the runtime's hand-written twins read their text from (<c>src/shared/record-text.generated.ts</c>):
/// a vocabulary record's <c>ToString</c>, <c>Point { X = 1, Y = 2.5 }</c>, which the C# compiler writes from the
/// record's members and their types and a JavaScript class answers <c>[object Object]</c> for (#2838).
/// <para>
/// A twin says its members itself, its own keys in C#'s order, and most of a value's text too, so the module carries
/// only what a twin cannot say: the members of a record that prints one it derives (<c>Rect.Right</c>, a getter in the
/// browser), and what a member's type says of its text that the value does not (an <c>int</c>, a <c>double</c>, a
/// <c>string</c> beside an enum's member, a <c>[Flags]</c> enum's names, a list's type name). Written out whole, the
/// vocabulary's 111 records cost the served runtime 3.7 KB compressed, most of it the theme's slots, whose every member
/// is its twin's own.
/// </para>
/// </summary>
public static class RecordTextTsGenerator
{
    /// <summary>The module, as it is committed.</summary>
    /// <exception cref="InvalidOperationException">A record prints a member of a type the browser has no text for.</exception>
    public static string Generate()
    {
        var records = Records().ToList();
        var flags = records.SelectMany(PrintedMembers).Select(TypeOf).Where(IsFlags).Distinct()
            .OrderBy(type => type.Name, StringComparer.Ordinal).ToList();

        var ts = new CodeWriter();
        ts.AppendLine("/**");
        ts.AppendLine(" * GENERATED — do not edit. What a vocabulary record's text says that its twin does not (`value-twins.ts`).");
        ts.AppendLine(" * Regenerate: EQ_UPDATE_RECORD_TEXT_TS=1 dotnet test eQuantic.UI.Web.Tests");
        ts.AppendLine(" * (RecordTextTsGeneratorTests pins this file byte-for-byte against the generator).");
        ts.AppendLine(" */");
        ts.AppendLine("import type { EnumShape } from '../utils/enums';");
        ts.AppendLine("import type { PrintedAs } from './value-twins';");
        foreach (var type in flags)
        {
            ts.AppendLine();
            ts.AppendLine($"const {Local(type)}: EnumShape = {{ names: [{Joined(Enum.GetNames(type).Select(Quoted))}], "
                + $"values: [{Joined(Enum.GetValuesAsUnderlyingType(type).Cast<object>().Select(value => $"{value}"))}], flags: true, digits: {Digits(type)} }};");
        }

        ts.AppendLine();
        ts.AppendLine("/** Every member .NET prints, in its order, of each record that prints one it derives, or not in its constructor's order. */");
        using (ts.BeginBlock("export const printedMembers: Readonly<Record<string, string | undefined>> = {", "};"))
            foreach (var record in records.Where(record => PrintedMembers(record).Any(IsDerived) || PrintsOutOfOrder(record)))
                ts.AppendLine($"{NameOf(record)}: '{string.Join(' ', PrintedMembers(record).Select(member => member.Name))}',");

        ts.AppendLine();
        ts.AppendLine("/** What a member's type says of its text, of each member whose value does not say it. */");
        using (ts.BeginBlock("export const printedKinds: Readonly<Record<string, Readonly<Record<string, PrintedAs>> | undefined>> = {", "};"))
            foreach (var record in records)
            {
                var said = PrintedMembers(record).Select(member => (member.Name, As: PrintedAs(member))).Where(member => member.As is not null).ToList();
                if (said.Count > 0) ts.AppendLine($"{NameOf(record)}: {{ {Joined(said.Select(member => $"{member.Name}: {member.As}"))} }},");
            }

        return ts.ToString();
    }

    /// <summary>Every public record of the vocabulary a page may hold whose text is the one the compiler writes: not one
    /// that declares its own <c>ToString</c>, whose twin declares it too, one that stays on the server, nor one eqc
    /// writes the twin of, with its text.</summary>
    public static IEnumerable<Type> Records() =>
        typeof(VisualNode).Assembly.GetExportedTypes()
            .Where(type => IsRecord(type) && !type.IsAbstract && !StaysOnTheServer(type)
                && !type.IsDefined(typeof(TwinIsTranspiledAttribute), inherit: false) && !WritesItsOwnText(type))
            .OrderBy(NameOf, StringComparer.Ordinal);

    /// <summary>The members a record's text prints, as its <c>PrintMembers</c> lists them: the base's first, each type's
    /// public instance properties and fields in the order they are declared, an override where its base declared it.</summary>
    public static IEnumerable<MemberInfo> PrintedMembers(Type record)
    {
        var levels = new Stack<Type>();
        for (var at = record; at is not null && at != typeof(object) && at != typeof(ValueType); at = at.BaseType) levels.Push(at);
        return levels.SelectMany(level => level
            .GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(member => member is FieldInfo || member is PropertyInfo { GetMethod.IsPublic: true } property
                && property.GetIndexParameters().Length == 0 && !IsOverride(property.GetMethod))
            .OrderBy(member => member.MetadataToken));
    }

    /// <summary>The type of a member, without the <c>Nullable</c> around it: a null one writes nothing whatever it is.</summary>
    public static Type TypeOf(MemberInfo member)
    {
        var type = member is PropertyInfo property ? property.PropertyType : ((FieldInfo)member).FieldType;
        return Nullable.GetUnderlyingType(type) ?? type;
    }

    /// <summary>What the runtime is told of a member (its <c>PrintedAs</c>), or null where the value says its text: a
    /// float, a bool, an enum's member and another record, whose twin writes its own.</summary>
    private static string? PrintedAs(MemberInfo member)
    {
        var type = TypeOf(member);
        if (type.IsEnum) return IsFlags(type) ? Local(type) : null;
        if (type == typeof(float) || type == typeof(bool)) return null;
        if (type == typeof(double)) return "'double'";
        if (type == typeof(int)) return "'int32'";
        if (type == typeof(byte)) return "'byte'";
        if (type == typeof(string)) return "'text'";
        if (type.IsDefined(typeof(TwinIsDataAttribute), inherit: false)) return $"{{ data: {Quoted(type.Name)} }}";
        if (type.IsArray || typeof(Delegate).IsAssignableFrom(type)) return $"{{ type: {Quoted(type.ToString())} }}";
        // A list is typed by its interface, and .NET writes the name of whatever holds it: the array a page writes one as.
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            return $"{{ type: {Quoted(type.GetGenericArguments()[0] + "[]")} }}";
        if (IsRecord(type)) return null;
        throw new InvalidOperationException($"{member.DeclaringType!.Name}.{member.Name} is a {type}, whose text in the browser "
            + $"{nameof(RecordTextTsGenerator)} does not know: say what its value does not.");
    }

    /// <summary>Whether a record prints a member no page sets, so its twin computes it where C# does and has no key for it.</summary>
    private static bool IsDerived(MemberInfo member) => member is PropertyInfo { SetMethod: null };

    /// <summary>Whether a record prints what its constructor takes in another order: one that declares some of its parameters'
    /// properties itself prints those after the ones the compiler declares (<c>FontFile</c>), and its twin holds them as its
    /// constructor takes them.</summary>
    private static bool PrintsOutOfOrder(Type record)
    {
        var taken = record.GetConstructors().Select(constructor => constructor.GetParameters().Select(parameter => parameter.Name!).ToList())
            .MaxBy(names => names.Count) ?? [];
        var printed = PrintedMembers(record).Select(member => member.Name).Where(name => taken.Contains(name, StringComparer.OrdinalIgnoreCase)).ToList();
        return !printed.SequenceEqual(taken.Where(name => printed.Contains(name, StringComparer.OrdinalIgnoreCase)), StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsRecord(Type type) =>
        type.GetMethod("PrintMembers", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(StringBuilder)]) is not null;

    private static bool WritesItsOwnText(Type type) =>
        !type.GetMethod(nameof(ToString), Type.EmptyTypes)!.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute));

    private static bool StaysOnTheServer(Type? type) =>
        type is not null && (type.IsDefined(typeof(ServerOnlyAttribute), inherit: false) || StaysOnTheServer(type.DeclaringType));

    private static bool IsOverride(MethodInfo method) => method.GetBaseDefinition().DeclaringType != method.DeclaringType;

    private static bool IsFlags(Type type) => type.IsEnum && type.IsDefined(typeof(FlagsAttribute), inherit: false);

    /// <summary>The hex digits of the enum's underlying type, as the runtime's <c>EnumShape</c> counts them.</summary>
    private static int Digits(Type type) => 2 * System.Runtime.InteropServices.Marshal.SizeOf(Enum.GetUnderlyingType(type));

    private static string NameOf(Type type) => type.Name.Split('`')[0];

    private static string Local(Type type) => char.ToLowerInvariant(type.Name[0]) + type.Name[1..];

    private static string Quoted(string text) => $"'{text}'";

    private static string Joined(IEnumerable<string> parts) => string.Join(", ", parts);
}
