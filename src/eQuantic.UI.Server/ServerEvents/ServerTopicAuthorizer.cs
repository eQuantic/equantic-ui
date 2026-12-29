using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Http;

namespace eQuantic.UI.Server;

/// <summary>
/// Decides one subscription against the configured templates: the templates that match the topic and fix
/// the most of it rule on it, each of their rules must allow the subscription, and a topic no template
/// matches is refused. Subscribing fails closed: an app that configured nothing for a topic has not said
/// anyone may hear it, and of two rules for one topic, a library's and the app's, neither opens what the
/// other closes.
/// </summary>
internal sealed class ServerTopicAuthorizer(IReadOnlyList<ServerTopicTemplate> templates)
{
    public async ValueTask<ServerTopicAuthorization> AuthorizeAsync(HttpContext http, string connectionId, string topic)
    {
        // Two templates that fix as much of the topic both rule on it. The first one registered decided
        // alone, so a library's anonymous `prices` hid the app's `prices` that required a signed-in user
        // (Copilot on #647). Their values meet in the topic's context, the first registered keeping a
        // name both give.
        var ruling = new List<ServerTopicRule>();
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var specificity = -1;
        foreach (var template in templates)
        {
            if (!template.TryMatch(topic, out var matched) || template.Specificity < specificity) continue;
            if (template.Specificity > specificity)
            {
                ruling.Clear();
                values.Clear();
                specificity = template.Specificity;
            }
            ruling.Add(template.Rule);
            foreach (var (name, value) in matched) values.TryAdd(name, value);
        }

        if (ruling.Count == 0) return ServerTopicRefusalReason.Unknown;

        var context = new ServerTopicContext(connectionId, topic, values, http);
        foreach (var rule in ruling)
        {
            if (!await rule.Requirement.AllowsAsync(context, http)) return ServerTopicRefusalReason.Forbidden;
        }
        return context;
    }
}
