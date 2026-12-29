namespace eQuantic.UI.Server;

/// <summary>
/// Which editor a question is of. Who asks is part of it: the id is the page's own, and a list says words of the text it is about, so
/// the same id from anyone else is an editor of theirs, with nothing in it.
/// </summary>
/// <param name="Person">Who is signed in, or null for nobody.</param>
/// <param name="Name">The name it opened.</param>
/// <param name="Path">Which of the name's files.</param>
/// <param name="Id">The page's own id for it.</param>
internal readonly record struct CodeEditorKey(string? Person, string Name, string Path, string Id);
