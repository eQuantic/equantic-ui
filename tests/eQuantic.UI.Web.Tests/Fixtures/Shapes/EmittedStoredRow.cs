using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>The same of a record's stores, whose twin writes its members itself (#3028).</summary>
public sealed record EmittedStoredRow(int Row)
{
    public string Text { get => field ?? ""; init => field = value.Length == 0 ? null : value; }
    public string Trimmed { get => field; init => field = value.Trim(); } = "";
    public static string Shared { get => field ?? "none"; set => field = value.Length == 0 ? null : value; } = "shared";
}
