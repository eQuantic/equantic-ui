using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server;

/// <summary>
/// The culture the SDK's endpoints run the app in: the one ASP.NET chose for the request, with .NET's own formats and not
/// the server account's (#2398).
/// <para>
/// On Windows, a culture built the way ASP.NET builds an app's by default takes the regional settings of the account the
/// process runs under when it is that account's culture, even if nobody ever changed them, and Windows' own data for it is
/// not .NET's. The same app then wrote two dates for the same day on two servers, and a page in that culture could not
/// link the culture's file (#2292), so its document carried the data. An option of ASP.NET's
/// (<c>CultureInfoUseUserOverride</c>) says otherwise, but the overload almost every app uses builds its options on the
/// spot and reads none the SDK could register, so the culture is put right where the SDK takes the request.
/// </para>
/// <para>
/// A culture the APP changed is the app's: it stays as the app wrote it, whichever way it was built.
/// </para>
/// </summary>
internal static class ServedCulture
{
    /// <summary>What each culture that took the account's settings is served as. ASP.NET answers its requests from the
    /// app's one list of cultures, so each is compared once.</summary>
    private static readonly ConditionalWeakTable<CultureInfo, CultureInfo> Served = [];

    /// <summary>
    /// Runs each of <paramref name="endpoints"/>'s requests in the served culture. Every endpoint the SDK maps goes through
    /// it, after the app's whole pipeline, its <c>UseRequestLocalization</c> included.
    /// </summary>
    public static TBuilder RunInTheServedCulture<TBuilder>(this TBuilder endpoints) where TBuilder : IEndpointConventionBuilder
    {
        endpoints.Finally(static endpoint =>
        {
            if (endpoint.RequestDelegate is not { } handle) return;
            endpoint.Metadata.Add(Marker.Instance);
            endpoint.RequestDelegate = async context =>
            {
                if (!context.RequestServices.GetRequiredService<UIOptions>().ServerAccountFormats)
                {
                    CultureInfo.CurrentCulture = Of(CultureInfo.CurrentCulture);
                    CultureInfo.CurrentUICulture = Of(CultureInfo.CurrentUICulture);
                }
                await handle(context);
            };
        });
        return endpoints;
    }

    /// <summary>What says an endpoint runs in the served culture: one the SDK maps without it is found by its absence.</summary>
    internal sealed class Marker
    {
        public static readonly Marker Instance = new();
    }

    /// <summary>The culture <paramref name="culture"/> is served as: .NET's own of its name when it took the account's
    /// settings and the app wrote nothing over them, and itself otherwise. A culture asked for with a sort order of its own
    /// (<c>zh-CN_stroke</c>) says so in its <see cref="CompareInfo"/> alone, whose name is the culture's everywhere else.</summary>
    internal static CultureInfo Of(CultureInfo culture) =>
        culture.UseUserOverride
            ? Served.GetValue(culture, static taken =>
                SameData(taken, new CultureInfo(taken.CompareInfo.Name)) ? CultureInfo.GetCultureInfo(taken.CompareInfo.Name) : taken)
            : culture;

    private static bool SameData(CultureInfo one, CultureInfo other) =>
        SameData(one.NumberFormat, other.NumberFormat)
        && SameData(one.DateTimeFormat, other.DateTimeFormat)
        && one.TextInfo.ListSeparator == other.TextInfo.ListSeparator;

    private static bool SameData(NumberFormatInfo one, NumberFormatInfo other) =>
        SameData(one, other, typeof(NumberFormatInfo).GetProperties(BindingFlags.Public | BindingFlags.Instance));

    private static bool SameData(DateTimeFormatInfo one, DateTimeFormatInfo other) =>
        SameData(one, other, typeof(DateTimeFormatInfo).GetProperties(BindingFlags.Public | BindingFlags.Instance));

    /// <summary>Whether two format objects hold the same data, property by property, whatever .NET adds to them. Being
    /// read-only is no data, and a calendar is its kind and the year its two-digit years turn at.</summary>
    private static bool SameData(object one, object other, PropertyInfo[] properties) => properties
        .Where(property => property.Name != nameof(NumberFormatInfo.IsReadOnly))
        .All(property => (property.GetValue(one), property.GetValue(other)) switch
        {
            (Array a, Array b) => a.Cast<object?>().SequenceEqual(b.Cast<object?>()),
            (Calendar a, Calendar b) => a.GetType() == b.GetType() && a.TwoDigitYearMax == b.TwoDigitYearMax,
            var (a, b) => Equals(a, b),
        });
}
