namespace eQuantic.UI.Server;

/// <summary>
/// How one document carries the shell's stylesheet (#2298): in a style element of its head when the browser does not
/// have the file, with the file's address to fetch once the page is read, or as a link the browser's cache answers when
/// it does. Exactly one of <see cref="Inline"/> and <see cref="Linked"/> is set.
/// </summary>
/// <param name="Inline">The sheet's text, for the head's style element, or null when the head links it.</param>
/// <param name="Linked">The address the head links, or null when the head carries the sheet.</param>
/// <param name="Fetched">
/// The address the document fetches after its content without waiting for it, so the next page finds it in the cache,
/// or null when nothing would remember that it was fetched.
/// </param>
internal sealed record ShellStyle(string? Inline, string? Linked, string? Fetched);
