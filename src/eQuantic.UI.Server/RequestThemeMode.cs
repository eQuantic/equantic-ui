using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Http;

namespace eQuantic.UI.Server;

/// <summary>
/// The mode a request's page is drawn in, answered in ONE place: the stylesheet's <c>color-scheme</c>, the themed
/// images and what the page's components read as <see cref="ComponentContext.AppMode"/> all come from here. They
/// came from two, and an app that renamed its theme cookie painted the visitor's mode while its switch marked the
/// other one (#2613).
/// </summary>
internal static class RequestThemeMode
{
    /// <summary>
    /// What the visitor chose, when the app remembers a choice; else the mode the app declared for the request; else
    /// null, where the page follows the visitor's system, which no request says.
    /// </summary>
    /// <remarks>Answered once per request and kept with it: the app's own function may read a store, and a page asks
    /// more than once.</remarks>
    internal static ThemeMode? Of(HttpContext context, UIOptions options)
    {
        if (context.Items.TryGetValue(Answered, out var kept)) return (ThemeMode?)kept;
        var declared = options.InitialThemeMode?.Invoke(context);
        var mode = options.ThemeCookie is { } remembered ? ThemeCookie.Resolve(context, declared, remembered.Name) : declared;
        context.Items[Answered] = mode;
        return mode;
    }

    private static readonly object Answered = new();
}
