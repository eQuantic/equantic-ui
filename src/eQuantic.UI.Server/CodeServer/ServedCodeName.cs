namespace eQuantic.UI.Server;

/// <summary>What the app serves under one name.</summary>
/// <param name="Open">What it answers for an editor that opens the name.</param>
/// <param name="Rule">Who may.</param>
internal sealed record ServedCodeName(Func<CodeServerEditor, ValueTask<object>> Open, CodeServerRule Rule);
