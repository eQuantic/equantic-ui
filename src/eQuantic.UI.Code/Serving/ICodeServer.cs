namespace eQuantic.UI.Code;

/// <summary>
/// The app's server, asked by a page's editor for what a browser cannot know: the lists, the notes and the places of code a provider
/// on the server has. The server says what it serves under each name and who may ask, with <c>UseCodeServer</c>. A page takes this in
/// its constructor, opens a name, and hands what it opened to its editor:
/// <code>
/// private readonly IServedCode _csharp;
/// public ScriptPage(ICodeServer server) =&gt; _csharp = server.Open("pad");
///
/// new CodeEditor(_code, "csharp") { Completions = [_csharp], HoverProviders = [_csharp] };
/// </code>
/// <para>
/// It answers in a page. While the server draws that page nobody types in it, so what is opened there answers nothing. In a window
/// the provider is in the app itself, which hands it to the editor.
/// </para>
/// </summary>
public interface ICodeServer
{
    /// <summary>
    /// Opens <paramref name="name"/>, as the server serves it, for one editor. Each call is an editor of its own there, with a text of
    /// its own, so a component opens once and keeps what it opened.
    /// </summary>
    /// <param name="name">The name the app gave <c>Serve</c>.</param>
    /// <param name="path">Which of its files the editor is about, when the app serves more than one under the name: it reaches the
    /// app's own code as it is written here.</param>
    IServedCode Open(string name, string path = "");
}
