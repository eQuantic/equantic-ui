using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>A property of each kind over the store C#'s <c>field</c> gives it, which the runtime's strict <c>tsc</c> reads: one
/// whose getter answers for a null field, one whose getter does not, a nullable one, a value type's, a function's, and two of
/// the type's own (#3028).</summary>
public sealed class EmittedStores
{
    public string Text { get => field ?? ""; set => field = value.Length == 0 ? null : value; } = "";
    public string Lazy => field ??= "lazy";
    public string Checked { get { if (field is null) return "none"; return field; } set; }
    public string Trimmed { get => field; set => field = value.Trim(); } = "";
    public string? Maybe { get => field; set => field = value?.Trim(); }
    public int Count { get => field; set => field = value + 1; }
    public Func<int> Made { get => field ?? (() => 0); set => field = value() == 0 ? null : value; } = () => 1;
    public static string Shared { get => field ?? "none"; set => field = value.Length == 0 ? null : value; } = "shared";
    public static string Kept { get => field; set => field = value.Trim(); } = "kept";
}
