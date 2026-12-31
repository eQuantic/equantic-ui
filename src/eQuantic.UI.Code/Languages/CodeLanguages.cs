namespace eQuantic.UI.Code;

/// <summary>
/// The languages this SDK ships, by name. A registry rather than an enum because an app may bring
/// its own: <c>CodeLanguages.Register("lua", new LuaLanguage())</c> and the editor colours it with
/// no change here.
/// </summary>
public static class CodeLanguages
{
    public static readonly ICodeLanguage CSharp = new CSharpLanguage();
    public static readonly ICodeLanguage TypeScript = new TypeScriptLanguage();
    public static readonly ICodeLanguage Java = new JavaLanguage();
    public static readonly ICodeLanguage Kotlin = new KotlinLanguage();
    public static readonly ICodeLanguage Go = new GoLanguage();
    public static readonly ICodeLanguage Rust = new RustLanguage();
    public static readonly ICodeLanguage C = new CLanguage();
    public static readonly ICodeLanguage Cpp = new CppLanguage();
    public static readonly ICodeLanguage Swift = new SwiftLanguage();
    public static readonly ICodeLanguage Php = new PhpLanguage();
    public static readonly ICodeLanguage Python = new PythonLanguage();
    public static readonly ICodeLanguage Json = new JsonLanguage();
    public static readonly ICodeLanguage Xml = new XmlLanguage();
    public static readonly ICodeLanguage Html = new HtmlLanguage();
    public static readonly ICodeLanguage Css = new CssLanguage();
    public static readonly ICodeLanguage Markdown = new MarkdownLanguage();
    public static readonly ICodeLanguage Sql = new SqlLanguage();
    public static readonly ICodeLanguage Shell = new ShellLanguage();
    public static readonly ICodeLanguage PowerShell = new PowerShellLanguage();
    public static readonly ICodeLanguage Dockerfile = new DockerfileLanguage();
    public static readonly ICodeLanguage Yaml = new YamlLanguage();
    public static readonly ICodeLanguage Toml = new TomlLanguage();
    public static readonly ICodeLanguage Ini = new IniLanguage();
    public static readonly ICodeLanguage Properties = new IniLanguage(hashes: true);
    public static readonly ICodeLanguage PlainText = new PlainTextLanguage();

    /// <summary>
    /// Keyed in LOWER CASE, with every name lowered on its way in and on every lookup (<see cref="KeyOf"/>).
    /// A case-insensitive comparer said the same thing in C# and nothing on the web: the transpiled
    /// dictionary is a plain object, which compares keys exactly, so <c>For("CSharp")</c> answered
    /// C# natively and plain text in the browser (the compiler refuses such a comparer now, EQ2007).
    /// </summary>
    private static readonly Dictionary<string, ICodeLanguage> Known = new()
    {
        ["c#"] = CSharp, ["csharp"] = CSharp, ["cs"] = CSharp,
        ["typescript"] = TypeScript, ["ts"] = TypeScript,
        ["javascript"] = TypeScript, ["js"] = TypeScript, ["tsx"] = TypeScript, ["jsx"] = TypeScript,
        ["java"] = Java,
        ["kotlin"] = Kotlin, ["kt"] = Kotlin, ["kts"] = Kotlin,
        ["go"] = Go, ["golang"] = Go,
        ["rust"] = Rust, ["rs"] = Rust,
        ["c"] = C, ["h"] = C,
        ["c++"] = Cpp, ["cpp"] = Cpp, ["cc"] = Cpp, ["cxx"] = Cpp, ["hpp"] = Cpp, ["hh"] = Cpp, ["hxx"] = Cpp,
        ["swift"] = Swift,
        ["php"] = Php, ["phtml"] = Php,
        ["python"] = Python, ["py"] = Python,
        ["json"] = Json,
        ["xml"] = Xml, ["csproj"] = Xml, ["props"] = Xml, ["targets"] = Xml, ["plist"] = Xml, ["svg"] = Xml,
        ["html"] = Html, ["htm"] = Html,
        ["css"] = Css,
        ["markdown"] = Markdown, ["md"] = Markdown,
        ["sql"] = Sql, ["pgsql"] = Sql, ["tsql"] = Sql, ["mysql"] = Sql,
        ["shell"] = Shell, ["sh"] = Shell, ["bash"] = Shell, ["zsh"] = Shell,
        ["powershell"] = PowerShell, ["pwsh"] = PowerShell, ["ps1"] = PowerShell, ["psm1"] = PowerShell, ["psd1"] = PowerShell,
        ["dockerfile"] = Dockerfile, ["docker"] = Dockerfile, ["containerfile"] = Dockerfile,
        ["yaml"] = Yaml, ["yml"] = Yaml,
        ["toml"] = Toml,
        ["ini"] = Ini, ["cfg"] = Ini,
        ["properties"] = Properties, ["env"] = Properties, ["editorconfig"] = Properties, ["gitconfig"] = Properties,
        ["text"] = PlainText, ["txt"] = PlainText, ["plain"] = PlainText,
    };

    /// <summary>Adds (or replaces) a language under a name or an extension — an app's own dialect
    /// joins here, and is found again however the name is cased.</summary>
    public static void Register(string name, ICodeLanguage language) => Known[KeyOf(name)] = language;

    /// <summary>The language for a name or a file extension, in any case; plain text when nothing
    /// matches, which is the answer that renders rather than the one that throws.</summary>
    public static ICodeLanguage For(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return PlainText;
        return Known.TryGetValue(KeyOf(name), out var language) ? language : PlainText;
    }

    /// <summary>A name or an extension as the registry keys it: no leading dot, lower case.</summary>
    private static string KeyOf(string name) => name.TrimStart('.').ToLowerInvariant();
}
