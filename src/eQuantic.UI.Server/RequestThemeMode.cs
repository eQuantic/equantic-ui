using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
        var declared = Declared(context, options);
        var mode = options.ThemeCookie is { } remembered ? ThemeCookie.Resolve(context, declared, remembered.Name) : declared;
        context.Items[Answered] = mode;
        return mode;
    }

    /// <summary>What the app declares for the request. A function of the app's that throws is reported to its log and
    /// answers none: a mode is a preference, and the shell asks for it before anything that contains a failed page, so
    /// the throw would cost the app every page it has, its error page included.</summary>
    private static ThemeMode? Declared(HttpContext context, UIOptions options)
    {
        try
        {
            return options.InitialThemeMode?.Invoke(context);
        }
        catch (Exception error)
        {
            context.RequestServices.GetService<ILogger<UIOptions>>()?.LogError(error,
                "The function handed to UseInitialThemeMode threw; the page is drawn as if it had declared no mode.");
            return null;
        }
    }

    private static readonly object Answered = new();
}
