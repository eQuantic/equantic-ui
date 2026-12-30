namespace eQuantic.UI.Server;

/// <summary>
/// What the pages' code editors may cost the server, bound from the <c>Eq:CodeServer</c> section of the app's configuration and
/// overridable in <c>UseCodeServer(code =&gt; code.Configure(…))</c>.
/// </summary>
public sealed class CodeServerOptions
{
    /// <summary>The configuration section the options are bound from.</summary>
    public const string SectionName = "Eq:CodeServer";

    /// <summary>How many editors this instance keeps, each with what the app answered for it and the last texts it asked about. Past
    /// it, the one that rested longest is let go of, and is opened again at its next question. 200 by default.</summary>
    public int MaxEditors { get; set; } = 200;

    /// <summary>How long an editor is kept with no question. A page that is closed can seldom say so, and this is what lets go of its
    /// editors. Five minutes by default.</summary>
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>The longest text a question may be about, in characters. A longer one is refused, and the page asks nothing more until
    /// its text is shorter. 1 000 000 by default.</summary>
    public int MaxDocumentLength { get; set; } = 1_000_000;

    /// <summary>How many entries of a list are sent. Past it the best matches of what is typed are, and the editor asks again at the
    /// next letter. 200 by default.</summary>
    public int MaxItems { get; set; } = 200;

    /// <summary>How long a provider may take over one question before its token is cancelled. Ten seconds by default.</summary>
    public TimeSpan QuestionTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>How many questions this instance answers at once. The others wait, the newest answered first, since an older one is
    /// likelier to be of a word typed past. Twice the processors by default.</summary>
    public int MaxConcurrentQuestions { get; set; } = 2 * Environment.ProcessorCount;
}
