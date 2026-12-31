using System;
using System.Collections.Generic;
using System.Linq;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// CODE, written. The same surface <see cref="CodeBlock"/> draws, plus a caret, a selection and a
/// keyboard — which is the whole difference between reading code and editing it.
/// <para>
/// The controller is STATE: it holds the document, the selection and the undo history, and it has
/// to outlive the rebuild that every keystroke causes. That is why this is a stateful component and
/// why the surface node carries the controller itself rather than a copy of what it currently says.
/// </para>
/// <para>
/// An app that wants to own the text passes <c>OnChanged</c> and gets the document back after every
/// edit; an app that just wants an editor can ignore it and read <see cref="Editor"/> when it needs
/// to. Both are ordinary — an editor is not a form field, and forcing every keystroke through the
/// app would make undo the app's problem too.
/// </para>
/// </summary>
public sealed class CodeEditor : StatefulComponent
{
    private CodeEditorController? _editor;
    // The find bar's field, which every ⌘F gives the keyboard (#1120).
    private readonly FocusNode _findField = new FocusNode();
    // The rename's field, which asks for the keyboard as it opens: a modal layer closing in the same frame, a command
    // palette's, gives it back to the code first (#1121).
    private readonly FocusNode _renameField = new FocusNode();
    private float _offset;
    private float _viewport;
    // Whether the viewport has said where it stands since it was mounted: one closed to no height at all has too.
    private bool _viewportStands;
    private float _viewportWidth;
    // How far the code has scrolled sideways: where the completion list's and the card's right edges
    // have to stop.
    private float _scrollX;
    // Whether the sideways view has said where it stands since it was mounted: one closed to no width at all has too.
    private bool _slideStands;

    // What the editor offers and explains at its caret, with the list's state across builds.
    private readonly CodeOffers _offers = new CodeOffers();

    // Whether the list of actions was opened from the light bulb, under which it then stands, and not from the caret (#1122).
    private bool _fromBulb;
    // The go-to field's first row in view (#1083).
    private int _goToTop;

    public CodeEditor(string code = "", string? language = null)
    {
        InitialCode = code;
        LanguageName = language;
    }

    /// <summary>The text the editor OPENS with. Later changes to it are ignored — the document is
    /// the editor's own from the first keystroke, and reopening it is a new editor.</summary>
    public string InitialCode { get; init; }

    /// <summary>Which language colours it — a name or an extension ("csharp", ".ts", "python").</summary>
    public string? LanguageName { get; set; }

    /// <summary>Raised after every edit, with the whole document. Null = the app is not tracking it.</summary>
    public Action<string>? OnChanged { get; set; }

    /// <summary>Raised when the caret or the selection moves — a status bar's cue.</summary>
    public Action<CodeRange>? OnSelectionChanged { get; set; }

    public bool ShowLineNumbers { get; set; } = true;
    public int FirstLineNumber { get; set; } = 1;
    /// <summary>
    /// How tall the editor is. Hug, the default, is as tall as the code, up to
    /// <see cref="MaxHeight"/> when one is set. Fill takes the height its place gives it, which is
    /// how an IDE's pane uses it, and a fixed height is that many dp. Anything but an uncapped Hug
    /// scrolls the code inside it and builds only the lines in view.
    /// </summary>
    public SizeValue Height { get; set; } = SizeValue.Hug;

    /// <summary>The most a Hug editor grows to before it scrolls, in dp. 0 = no cap.</summary>
    public float MaxHeight { get; set; }
    public SizeVariant Size { get; set; } = SizeVariant.Small;
    public bool Inverse { get; set; }
    public bool ReadOnly { get; set; }

    /// <summary>Whether the code takes the keyboard when the editor first appears, unless somebody is typing in a field
    /// of the same scope (<see cref="Focus.Autofocus"/>). To give it the keyboard later, ask its controller's
    /// <see cref="CodeEditorController.FocusNode"/>.</summary>
    public bool Autofocus { get; set; }
    public string? Caption { get; set; }

    /// <summary>Lines to point at — an error's line, a breakpoint, a diff hunk.</summary>
    public IReadOnlyList<CodeGutterMarker> GutterMarkers { get; set; } = [];

    /// <summary>Ranges to mark — search matches, a squiggle. The editor ADDS to these: the bracket
    /// under the caret, and the matches of whatever is being searched for.</summary>
    public IReadOnlyList<CodeDecoration> Decorations { get; set; } = [];

    /// <summary>Outlines the bracket the caret is against and the one it pairs with. On by default:
    /// it is how you find the end of a block without counting.</summary>
    public bool MatchBrackets { get; set; } = true;

    /// <summary>Colours each pair of brackets by how deep it is, and one that closes nothing as a mistake (#1125), in the
    /// theme's <see cref="CodeTokenKind.BracketFirst"/>, <see cref="CodeTokenKind.BracketSecond"/>,
    /// <see cref="CodeTokenKind.BracketThird"/> and <see cref="CodeTokenKind.BracketUnpaired"/>. On by default.</summary>
    public bool ColorBrackets { get; set; } = true;

    /// <summary>Draws a thin guide at every step of the indentation, the one of the block the caret is in stronger
    /// (#1125). On by default.</summary>
    public bool ShowIndentGuides { get; set; } = true;

    /// <summary>
    /// Keeps the lines that open the scopes the top of the view is inside, a class and the method in it, over the code as it
    /// scrolls (#1126), VS Code's sticky scroll: five at most and a quarter of the view, read from what
    /// <see cref="SymbolProviders"/> answer. A press on one goes to it. On by default, and nothing is pinned with no provider,
    /// or in an editor that grows with its code.
    /// </summary>
    public bool PinScopes { get; set; } = true;

    /// <summary>What the APP searches for: an IDE with a find UI of its own sets it (<c>new CodeSearch("total")</c>).
    /// Every match is washed and the one the caret is on outlined, while the editor's own find bar is closed or its
    /// field empty; null or an empty text marks nothing.</summary>
    public CodeSearch? Search { get; set; }

    /// <summary>A press on a gutter row — where an IDE toggles a breakpoint.</summary>
    public Action<int>? OnGutterPressed { get; set; }

    /// <summary>
    /// What the editor completes from as a word is typed: the providers its completion asks, in this
    /// order. Null, the default, is the language's own words and the document's
    /// (<see cref="CodeKeywordCompletionProvider"/>, <see cref="CodeWordCompletionProvider"/>). An
    /// empty list completes nothing, and an IDE passes its language service, with the built-ins
    /// beside it or without them. A read-only editor completes nothing, whatever it is given.
    /// <para>
    /// The editor puts these in its completion when it opens, and again only when the list holds
    /// other providers, so a parent rebuilding with the same ones changes nothing; a list already
    /// showing goes on with the providers it was asked of. It takes out only what it put in: a
    /// provider an app added to <c>Editor.Completion.Providers</c> itself stays beside them.
    /// </para>
    /// </summary>
    public IReadOnlyList<ICodeCompletionProvider>? Completions { get; set; }

    /// <summary>
    /// The problems the APP knows about: a build's output, an analyzer's run. The editor draws each under
    /// its range in its severity's colour, marks its line in the gutter, carries it through every edit
    /// until the app reports again, and explains it in the card the pointer or F8 brings up. A list of
    /// other problems than the last one replaces it; the same problems again change nothing, so a parent
    /// rebuilding with the list it keeps does not put a problem back where it was before an edit.
    /// </summary>
    public IReadOnlyList<CodeDiagnostic> Diagnostics { get; set; } = [];

    /// <summary>
    /// What the editor asks for problems as its text changes (<see cref="ICodeDiagnosticProvider"/>): a
    /// compiler, an analyzer, a server action that builds the buffer. They are asked once when they are
    /// handed and then once typing pauses, one request out at a time. The editor puts these in its
    /// diagnostics and takes out only what it put in, as it does with <see cref="Completions"/>.
    /// <para>
    /// A provider is known by reference, so keep each in a field, as a parent keeps a controller in
    /// Flutter: one made in a build is a new provider every build, and is asked again at once, the
    /// pause typing earns skipped.
    /// </para>
    /// </summary>
    public IReadOnlyList<ICodeDiagnosticProvider> DiagnosticProviders { get; set; } = [];

    /// <summary>
    /// What explains the code under the pointer or the caret (<see cref="ICodeHoverProvider"/>), in the
    /// card beside the problems reported there. Put in and taken out as <see cref="DiagnosticProviders"/>
    /// are.
    /// </summary>
    public IReadOnlyList<ICodeHoverProvider> HoverProviders { get; set; } = [];

    /// <summary>
    /// What explains the call being written (<see cref="ICodeSignatureProvider"/>): its signatures and the
    /// argument the caret is on, in the panel over the caret's line. Put in and taken out as
    /// <see cref="DiagnosticProviders"/> are, and known by reference as they are.
    /// </summary>
    public IReadOnlyList<ICodeSignatureProvider> SignatureProviders { get; set; } = [];

    /// <summary>
    /// What declares the document's symbols (<see cref="ICodeSymbolProvider"/>), which ⇧⌘O lists and goes to
    /// (#1083). Put in and taken out as <see cref="DiagnosticProviders"/> are, and known by reference as they
    /// are.
    /// </summary>
    public IReadOnlyList<ICodeSymbolProvider> SymbolProviders { get; set; } = [];

    /// <summary>
    /// What says where a name is defined, declared, typed or implemented (<see cref="ICodeDefinitionProvider"/>),
    /// which F12 and ⌘F12 go to and ⌘ links over a name (#1084). Put in and taken out as
    /// <see cref="DiagnosticProviders"/> are, and known by reference as they are.
    /// </summary>
    public IReadOnlyList<ICodeDefinitionProvider> DefinitionProviders { get; set; } = [];

    /// <summary>What says where a name is used (<see cref="ICodeReferenceProvider"/>), which ⇧F12 lists and F4
    /// walks (#1084). Put in and taken out as <see cref="DiagnosticProviders"/> are.</summary>
    public IReadOnlyList<ICodeReferenceProvider> ReferenceProviders { get; set; } = [];

    /// <summary>
    /// What says where the code folds (<see cref="ICodeFoldProvider"/>), whose regions the gutter's chevrons fold
    /// (#1119). None, the default, folds by indentation. Put in and taken out as <see cref="DiagnosticProviders"/>
    /// are, and the regions asked again when they change.
    /// </summary>
    public IReadOnlyList<ICodeFoldProvider> FoldProviders { get; set; } = [];

    /// <summary>
    /// Whether the places of the name at the caret are washed (#1121), as VS Code highlights a symbol's occurrences:
    /// true. A place the code writes is washed apart from the others, where a provider says which those are.
    /// </summary>
    public bool HighlightOccurrences { get; set; } = true;

    /// <summary>
    /// What says where the name at the caret stands in the document (<see cref="ICodeOccurrenceProvider"/>, #1121).
    /// None, the default, washes the same word, whole and in the same case. Put in and taken out as
    /// <see cref="DiagnosticProviders"/> are, and the places asked again when they change.
    /// </summary>
    public IReadOnlyList<ICodeOccurrenceProvider> OccurrenceProviders { get; set; } = [];

    /// <summary>
    /// What renames the name at the caret (<see cref="ICodeRenameProvider"/>, #1121): F2 opens a field at it, and Enter
    /// writes what they answer. None, the default, renames nothing. Put in and taken out as
    /// <see cref="DiagnosticProviders"/> are.
    /// </summary>
    public IReadOnlyList<ICodeRenameProvider> RenameProviders { get; set; } = [];

    /// <summary>
    /// What can be done at the caret (<see cref="ICodeActionProvider"/>, #1122): a light bulb by the line that has
    /// something to offer, and the list a press on it or ⌘. (Ctrl+.) opens. None, the default, offers nothing. Put in and
    /// taken out as <see cref="DiagnosticProviders"/> are.
    /// </summary>
    public IReadOnlyList<ICodeActionProvider> ActionProviders { get; set; } = [];

    /// <summary>
    /// What formats the code (<see cref="ICodeFormattingProvider"/>, #1122): the document on ⇧⌥F and the selection on
    /// ⌘K ⌘F, and whenever the app asks (<c>Editor.Formatting.Format()</c>). None, the default, formats nothing. Put in
    /// and taken out as <see cref="DiagnosticProviders"/> are.
    /// </summary>
    public IReadOnlyList<ICodeFormattingProvider> FormattingProviders { get; set; } = [];

    /// <summary>The language services that say what the names of the code are, LSP's <c>semanticTokens</c> (#1123): a type,
    /// a method and a parameter each in its own colour, where the grammar guesses or sees one name like another. The first
    /// that answers is taken.</summary>
    public IReadOnlyList<ICodeSemanticTokenProvider> SemanticTokenProviders { get; set; } = [];

    /// <summary>
    /// The language services that say what nobody wrote inside the lines (<see cref="ICodeInlayHintProvider"/>, #1124): the
    /// name of the parameter an argument is given to, the type a name was inferred to have. A hint is drawn in the line and
    /// is no text of it: the caret steps over it, and nothing copies or finds it. None, the default, says nothing. Put in
    /// and taken out as <see cref="DiagnosticProviders"/> are, and the hints asked again when they change.
    /// </summary>
    public IReadOnlyList<ICodeInlayHintProvider> InlayHintProviders { get; set; } = [];

    /// <summary>Whether what <see cref="InlayHintProviders"/> say is drawn: true. Without it they are not asked, and a key or
    /// a menu of the app's own can turn it.</summary>
    public bool ShowInlayHints { get; set; } = true;

    /// <summary>
    /// The edits a rename (#1121) or an action (#1122) makes in OTHER documents, all in one call, after this one's are written. The editor
    /// holds one document, so the app writes them where it keeps the others
    /// (<see cref="CodeEditorController.EditRequested"/>).
    /// </summary>
    public Action<IReadOnlyList<CodeDocumentEdit>>? OnEditRequested { get; set; }

    /// <summary>
    /// A place in another document the person went to (#1084): a definition or a reference a provider answered
    /// there. The editor holds one document, so the app opens that one and puts the caret at the location's start
    /// (<see cref="CodeEditorController.OpenRequested"/>).
    /// </summary>
    public Action<CodeLocation>? OnOpenRequested { get; set; }

    /// <summary>
    /// An app's own key bindings over the editor's defaults (<see cref="CodeKeymap.Defaults"/>): a chord
    /// bound here is the app's alone, and one bound to <see cref="CodeCommand.None"/> is given back to the
    /// host. Handed to <see cref="CodeEditorController.KeyBindings"/>, and taken out again when a later
    /// build hands others.
    /// </summary>
    public IReadOnlyList<CodeKeyBinding> KeyBindings { get; set; } = [];

    /// <summary>The live editor: the document, the selection, and every command. An IDE reaches for
    /// this to run its own — a formatter, a refactor, a language server's edit — and they undo like
    /// anything the person typed, because they go through the same primitive.</summary>
    public CodeEditorController Editor => _editor ??= Create();

    private CodeEditorController Create()
    {
        var editor = new CodeEditorController(InitialCode, CodeLanguages.For(LanguageName))
        {
            ReadOnly = ReadOnly,
        };
        _toldDocument = editor.Document;
        _toldSelection = editor.Selection;
        // An app edits and moves the caret with no input the surface handles (an undo in its toolbar, a formatter),
        // and what it wrote is drawn like a key's, whatever the sessions below have to say of it (#3115).
        editor.Changed += _ => SetState(() => { });
        editor.SelectionChanged += _ => SetState(() => { });
        // The list changes outside any input the surface handles (an answer arriving, an entry
        // resolved), and has to be drawn again when it does.
        editor.Completion.Changed += () => SetState(() => { });
        // So do the problems (an answer, a report) and the card (the pointer resting, an answer).
        editor.Diagnostics.Changed += () => SetState(() => { });
        editor.Hover.Changed += () => SetState(() => { });
        editor.SignatureHelp.Changed += () => SetState(() => { });
        // And a snippet's session, whose end on Escape moves neither the text nor the carets (#1013).
        editor.Snippet.Changed += () => SetState(() => { });
        // And the go-to field, and a scroll the editor asks of its view, which an app may ask for with no key
        // (#1083).
        // It moves the caret when an answer arrives after the key that asked (a definition gone to, #1084), so the
        // app hears where the caret went as it hears a key's move.
        editor.GoTo.HasField = true;
        editor.GoTo.Changed += () => SetState(() => TellSelection(editor));
        editor.ScrollRequested += () => SetState(() => { });
        // And the link ⌘ shows over a name, which an answer brings and a key, the pointer or a scroll takes away,
        // and a place in another document, which is the app's to open (#1084).
        editor.Definitions.Changed += () => SetState(() => { });
        // And the regions, which arrive after the text rests and fold and unfold by key (#1119).
        editor.Folding.Changed += () => SetState(() => { });
        // And the find bar, which an app's menu opens with no key, its field taking the keyboard each time (#1120). A
        // menu walks the matches and replaces them too, so the app hears what moved and what was written.
        editor.Find.HasBar = true;
        editor.Find.Changed += () => SetState(() => Notify(editor));
        editor.Find.Opened += () => _findField.RequestFocus();
        // And the places of the name at the caret, and the rename, whose edits an answer brings after the key that
        // asked: drawn, and heard by the app as any edit is (#1121).
        editor.Occurrences.Changed += () => SetState(() => { });
        editor.Rename.HasField = true;
        editor.Rename.Changed += () => SetState(() => Notify(editor));
        editor.Rename.Opened += () => _renameField.RequestFocus();
        // And what can be done at the caret, and a formatting, whose answers and edits arrive after the key that asked
        // too (#1122).
        editor.Actions.Enabled = true;
        editor.Actions.Changed += () => SetState(() => Notify(editor));
        editor.Formatting.Changed += () => SetState(() => Notify(editor));
        // And the colours a language service gives the names, which arrive after the text rests (#1123).
        editor.SemanticTokens.Changed += () => SetState(() => { });
        // And what is said inside the lines, which arrives after the text or the view rests (#1124).
        editor.InlayHints.Changed += () => SetState(() => { });
        // And the scopes pinned over the code, which come from the symbols (#1126).
        editor.PinnedScopes.Changed += () => SetState(() => { });
        // And a paste, whose text the web's clipboard hands over after the key that asked: drawn, and heard by the
        // app as any edit is (#1028).
        editor.Pasted += () => SetState(() => Notify(editor));
        editor.Completion.AcceptedLate += () => SetState(() => Notify(editor));
        // Methods, not lambdas: the twin's controller is untyped where an object initializer built it (#1106).
        editor.OpenRequested += Opened;
        editor.EditRequested += Edited;
        return editor;
    }

    /// <summary>A place in another document the person went to, handed on to the app (#1084).</summary>
    private void Opened(CodeLocation place) => OnOpenRequested?.Invoke(place);

    /// <summary>The edits of a rename (#1121) or an action (#1122) in other documents, handed on to the app.</summary>
    private void Edited(IReadOnlyList<CodeDocumentEdit> edits) => OnEditRequested?.Invoke(edits);

    /// <summary>The providers last handed to the completion (a copy, since a parent may change the list
    /// it keeps in place, and null for the built-ins), whether any have been, and the providers the
    /// editor put in for them: the only ones it ever takes out again.</summary>
    private IReadOnlyList<ICodeCompletionProvider>? _handed;
    private bool _handedAny;
    private List<ICodeCompletionProvider> _put = [];

    /// <summary>What was last reported, and the problem and hover providers the editor put in.</summary>
    private IReadOnlyList<CodeDiagnostic>? _reported;
    private List<ICodeDiagnosticProvider> _diagnosers = [];
    private List<ICodeHoverProvider> _explainers = [];
    private List<ICodeSignatureProvider> _signers = [];
    private List<ICodeSymbolProvider> _declarers = [];
    private List<ICodeDefinitionProvider> _definers = [];
    private List<ICodeReferenceProvider> _referrers = [];
    private List<ICodeFoldProvider> _folders = [];
    private List<ICodeOccurrenceProvider> _finders = [];
    private List<ICodeRenameProvider> _renamers = [];
    private List<ICodeActionProvider> _advisers = [];
    private List<ICodeFormattingProvider> _formatters = [];
    private List<ICodeSemanticTokenProvider> _namers = [];
    private List<ICodeInlayHintProvider> _annotators = [];

    /// <summary>Whether the editor is in the tree, which on a server it never is.</summary>
    private bool _inTree;

    /// <summary>
    /// What is said inside the lines is asked for from here on: the question waits for the view to say how much of the code
    /// shows, and a server, which mounts nothing, would hear the answer in the middle of the page it was writing.
    /// </summary>
    protected override void OnMount()
    {
        _inTree = true;
        Editor.InlayHints.Enabled = ShowInlayHints;
    }

    /// <summary>
    /// Reports <see cref="Diagnostics"/> when they are other problems than the last ones, and hands the
    /// providers when they are other providers, asking the problem providers at once and closing the card
    /// and the panel the providers before had filled.
    /// </summary>
    private void HandIntelligence(CodeEditorController editor)
    {
        if (_reported is null || !SameProblems(Diagnostics, _reported))
        {
            _reported = [.. Diagnostics];
            editor.Diagnostics.Report(_reported);
        }
        if (!SameProviders(DiagnosticProviders, _diagnosers))
        {
            TakeOut(editor.Diagnostics.Providers, _diagnosers, at => editor.Diagnostics.Providers.RemoveAt(at));
            _diagnosers = [.. DiagnosticProviders];
            foreach (var provider in _diagnosers) editor.Diagnostics.Providers.Add(provider);
            // Asked at once, and what the providers taken out had found goes with them.
            editor.Diagnostics.Check();
        }
        if (!SameProviders(HoverProviders, _explainers))
        {
            TakeOut(editor.Hover.Providers, _explainers, at => editor.Hover.Providers.RemoveAt(at));
            _explainers = [.. HoverProviders];
            foreach (var provider in _explainers) editor.Hover.Providers.Add(provider);
            // What the card shows, and what it waits for, came from the providers before.
            editor.Hover.Dismiss();
        }
        if (!SameProviders(SignatureProviders, _signers))
        {
            TakeOut(editor.SignatureHelp.Providers, _signers, at => editor.SignatureHelp.Providers.RemoveAt(at));
            _signers = [.. SignatureProviders];
            foreach (var provider in _signers) editor.SignatureHelp.Providers.Add(provider);
            // What the panel shows, and the requests still out for it, came from the providers before.
            editor.SignatureHelp.Dismiss();
        }
        if (!SameProviders(SymbolProviders, _declarers))
        {
            TakeOut(editor.Symbols.Providers, _declarers, at => editor.Symbols.Providers.RemoveAt(at));
            _declarers = [.. SymbolProviders];
            foreach (var provider in _declarers) editor.Symbols.Providers.Add(provider);
            // What is pinned came from the providers before.
            editor.PinnedScopes.Check();
        }
        if (!SameProviders(DefinitionProviders, _definers))
        {
            TakeOut(editor.Definitions.Providers, _definers, at => editor.Definitions.Providers.RemoveAt(at));
            _definers = [.. DefinitionProviders];
            foreach (var provider in _definers) editor.Definitions.Providers.Add(provider);
            // The link stood on what the providers before answered.
            editor.Definitions.ClearLink();
        }
        if (!SameProviders(ReferenceProviders, _referrers))
        {
            TakeOut(editor.References.Providers, _referrers, at => editor.References.Providers.RemoveAt(at));
            _referrers = [.. ReferenceProviders];
            foreach (var provider in _referrers) editor.References.Providers.Add(provider);
        }
        if (!SameProviders(FoldProviders, _folders))
        {
            TakeOut(editor.Folding.Providers, _folders, at => editor.Folding.Providers.RemoveAt(at));
            _folders = [.. FoldProviders];
            foreach (var provider in _folders) editor.Folding.Providers.Add(provider);
            // The regions came from the providers before.
            editor.Folding.Check();
        }
        editor.Occurrences.Enabled = HighlightOccurrences;
        if (!SameProviders(OccurrenceProviders, _finders))
        {
            TakeOut(editor.Occurrences.Providers, _finders, at => editor.Occurrences.Providers.RemoveAt(at));
            _finders = [.. OccurrenceProviders];
            foreach (var provider in _finders) editor.Occurrences.Providers.Add(provider);
            // The places shown came from the providers before.
            editor.Occurrences.Check();
        }
        if (!SameProviders(RenameProviders, _renamers))
        {
            TakeOut(editor.Rename.Providers, _renamers, at => editor.Rename.Providers.RemoveAt(at));
            _renamers = [.. RenameProviders];
            foreach (var provider in _renamers) editor.Rename.Providers.Add(provider);
        }
        if (!SameProviders(ActionProviders, _advisers))
        {
            TakeOut(editor.Actions.Providers, _advisers, at => editor.Actions.Providers.RemoveAt(at));
            _advisers = [.. ActionProviders];
            foreach (var provider in _advisers) editor.Actions.Providers.Add(provider);
            // What is offered came from the providers before.
            editor.Actions.Check();
        }
        if (!SameProviders(FormattingProviders, _formatters))
        {
            TakeOut(editor.Formatting.Providers, _formatters, at => editor.Formatting.Providers.RemoveAt(at));
            _formatters = [.. FormattingProviders];
            foreach (var provider in _formatters) editor.Formatting.Providers.Add(provider);
        }
        if (!SameProviders(SemanticTokenProviders, _namers))
        {
            TakeOut(editor.SemanticTokens.Providers, _namers, at => editor.SemanticTokens.Providers.RemoveAt(at));
            _namers = [.. SemanticTokenProviders];
            foreach (var provider in _namers) editor.SemanticTokens.Providers.Add(provider);
            // The colours came from the providers before.
            editor.SemanticTokens.Check();
        }
        editor.InlayHints.Enabled = ShowInlayHints && _inTree;
        editor.PinnedScopes.Enabled = PinScopes;
        if (!SameProviders(InlayHintProviders, _annotators))
        {
            TakeOut(editor.InlayHints.Providers, _annotators, at => editor.InlayHints.Providers.RemoveAt(at));
            _annotators = [.. InlayHintProviders];
            foreach (var provider in _annotators) editor.InlayHints.Providers.Add(provider);
            // The hints came from the providers before.
            editor.InlayHints.Check();
        }
    }

    /// <summary>Takes <paramref name="put"/>, the providers the editor put in a session before, out of
    /// <paramref name="held"/>, the ones it holds, through <paramref name="removeAt"/>. One the app added to the
    /// session itself stays.</summary>
    private static void TakeOut(IEnumerable<object> held, IReadOnlyList<object> put, Action<int> removeAt)
    {
        foreach (var provider in put)
        {
            var at = IndexOfInstance(held, provider);
            if (at >= 0) removeAt(at);
        }
    }

    private List<CodeKeyBinding> _bindings = [];

    /// <summary>
    /// Hands <see cref="KeyBindings"/> to the controller when they are other bindings than the last ones:
    /// the block handed before comes out and the new one goes in at the end, and what the app put on the
    /// controller itself stays, in its order. The block comes out whole, where it stands last, since it went
    /// in at the end and whatever the app puts before it leaves it there; never by value, binding by binding,
    /// where a binding of the controller's equal to one of the component's went in its place, and the
    /// controller's own order, and with it what a key ran, changed (Copilot's second round on #1027).
    /// </summary>
    private void HandKeyBindings(CodeEditorController editor)
    {
        if (SameBindings(KeyBindings, _bindings)) return;
        var list = editor.KeyBindings;
        var at = LastBlockAt(list, _bindings);
        if (at >= 0)
        {
            for (var i = 0; i < _bindings.Count; i++) list.RemoveAt(at);
        }
        else
        {
            // The app split the block up: each binding comes out where it stands last, nearest the end the
            // block was put at.
            for (var i = _bindings.Count - 1; i >= 0; i--)
            {
                var last = LastIndexOf(list, _bindings[i]);
                if (last >= 0) list.RemoveAt(last);
            }
        }
        _bindings = [.. KeyBindings];
        foreach (var binding in _bindings) list.Add(binding);
    }

    /// <summary>The last place <paramref name="block"/> stands whole and in order in <paramref name="list"/>,
    /// or -1.</summary>
    private static int LastBlockAt(IList<CodeKeyBinding> list, List<CodeKeyBinding> block)
    {
        if (block.Count == 0) return -1;
        for (var at = list.Count - block.Count; at >= 0; at--)
        {
            if (Holds(list, block, at)) return at;
        }
        return -1;
    }

    private static bool Holds(IList<CodeKeyBinding> list, List<CodeKeyBinding> block, int at)
    {
        if (at < 0 || at + block.Count > list.Count) return false;
        for (var i = 0; i < block.Count; i++)
        {
            if (!list[at + i].Equals(block[i])) return false;
        }
        return true;
    }

    private static int LastIndexOf(IList<CodeKeyBinding> list, CodeKeyBinding binding)
    {
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (list[i].Equals(binding)) return i;
        }
        return -1;
    }

    private static bool SameBindings(IReadOnlyList<CodeKeyBinding> one, IReadOnlyList<CodeKeyBinding> other)
    {
        if (one.Count != other.Count) return false;
        for (var i = 0; i < one.Count; i++)
            if (!one[i].Equals(other[i])) return false;
        return true;
    }

    /// <summary>Whether two lists hold the same problems in the same order.</summary>
    private static bool SameProblems(IReadOnlyList<CodeDiagnostic> one, IReadOnlyList<CodeDiagnostic> other)
    {
        if (one.Count != other.Count) return false;
        for (var i = 0; i < one.Count; i++)
            if (!one[i].Equals(other[i])) return false;
        return true;
    }

    /// <summary>Hands <see cref="Completions"/> to the completion, the built-ins for null, unless
    /// what it holds already came from a list of the same providers. A provider the app added to the
    /// completion itself stays: the controller's own documentation tells an IDE to add its language
    /// service there, and clearing the list wiped it on the first build.</summary>
    private void HandProviders(CodeCompletion completion)
    {
        if (_handedAny && SameProviders(Completions, _handed)) return;
        _handedAny = true;
        var providers = completion.Providers;
        TakeOut(providers, _put, at => providers.RemoveAt(at));
        _put = Completions is null
            ? [new CodeKeywordCompletionProvider(), new CodeWordCompletionProvider()]
            : [.. Completions];
        // The copy, never the list itself: compared with itself, a list the parent changed in place
        // would always hold the same providers, and the ones it gained would never be handed.
        _handed = Completions is null ? null : _put;
        foreach (var provider in _put) providers.Add(provider);
    }

    /// <summary>Where <paramref name="provider"/> itself stands in <paramref name="providers"/>, or -1:
    /// found by reference, since <c>Remove</c> takes the first one that EQUALS it, which for a provider
    /// that is a record can be one the app added.</summary>
    private static int IndexOfInstance(IEnumerable<object> providers, object provider)
    {
        var at = 0;
        foreach (var held in providers)
        {
            if (ReferenceEquals(held, provider)) return at;
            at++;
        }
        return -1;
    }

    /// <summary>Whether two lists hold the same providers in the same order: a parent's build makes
    /// a new list every time, around the providers it keeps.</summary>
    private static bool SameProviders(IReadOnlyList<object>? one, IReadOnlyList<object>? other)
    {
        if (one is null || other is null) return one is null && other is null;
        if (one.Count != other.Count) return false;
        for (var i = 0; i < one.Count; i++)
        {
            if (!ReferenceEquals(one[i], other[i])) return false;
        }
        return true;
    }

    /// <summary>A press on a row of the list, the completion's or the actions' (#1122), of which one shows: selects that
    /// entry and accepts it, and the app hears of the edit as it does of a key's.</summary>
    private void Pick(CodeEditorController editor, int index) => SetState(() =>
    {
        if (editor.Completion.Select(index)) editor.Completion.Accept();
        else if (editor.Actions.Select(index)) editor.Actions.Accept();
        Notify(editor);
    });

    /// <summary>The document and the selection the app was last told about (see <see cref="Notify"/>).</summary>
    private CodeDocument? _toldDocument;
    private CodeRange _toldSelection;

    /// <summary>
    /// Tells the app what CHANGED since it was last told: the document after an edit, the selection
    /// after a move. Both were raised together for anything the surface did, so an arrow reached the
    /// app as an edit (an app re-reading the document on every change did it for every arrow), and
    /// the find bar's steps moved the selection without a word.
    /// </summary>
    private void Notify(CodeEditorController editor)
    {
        if (editor.Document != _toldDocument)
        {
            _toldDocument = editor.Document;
            OnChanged?.Invoke(editor.Document.Text);
        }
        TellSelection(editor);
    }

    /// <summary>What a chevron of the gutter runs: one handler for the editor's life, since a line's row is drawn again when
    /// what it answers with changes.</summary>
    private void ToggleFold(int line) => Editor.Folding.Toggle(line);

    /// <summary>The header line of each of <paramref name="folds"/>.</summary>
    private static List<int> HeadersOf(IReadOnlyList<CodeFold> folds)
    {
        var headers = new List<int>();
        foreach (var fold in folds) headers.Add(fold.StartLine);
        return headers;
    }

    /// <summary>Tells the app where the caret is when it is not where it was last told.</summary>
    private void TellSelection(CodeEditorController editor)
    {
        if (editor.Selection == _toldSelection) return;
        _toldSelection = editor.Selection;
        OnSelectionChanged?.Invoke(editor.Selection);
    }

    /// <summary>
    /// The gutter's markers: the app's own, and on every other line in view, or pinned over it, that holds a problem, an
    /// error's or a warning's marker, the worst problem of the line deciding. An information or a hint
    /// marks no line: the gutter is where the eye looks for what is wrong.
    /// </summary>
    private IReadOnlyList<CodeGutterMarker> Gutter(CodeEditorController editor, int first, int last,
        IReadOnlyList<CodePinnedLine> pinned)
    {
        var problems = editor.Diagnostics.Items;
        if (problems.Count == 0) return GutterMarkers;
        // The worst severity of each line, as the number it is: a severity is a word in the browser,
        // where comparing two would compare their letters.
        var worst = new Dictionary<int, int>();
        foreach (var problem in problems)
        {
            var severity = (int)problem.Severity;
            if (severity < (int)CodeDiagnosticSeverity.Warning) continue;
            var line = problem.Range.Start.Line;
            if ((line < first || line > last) && !pinned.Any(at => at.Line == line)) continue;
            if (!worst.TryGetValue(line, out var known) || severity > known) worst[line] = severity;
        }
        if (worst.Count == 0) return GutterMarkers;
        var markers = new List<CodeGutterMarker>(GutterMarkers);
        foreach (var entry in worst)
        {
            if (markers.Any(marker => marker.Line == entry.Key)) continue;
            markers.Add(new CodeGutterMarker(entry.Key,
                entry.Value == (int)CodeDiagnosticSeverity.Error ? CodeGutterKind.Error : CodeGutterKind.Warning));
        }
        return markers;
    }

    /// <summary>
    /// Everything the block should mark: what the app handed in, the search matches on the lines from
    /// <paramref name="first"/> to <paramref name="last"/>, the places of the name at the caret and the problems on
    /// those lines, the bracket pair under the caret, and a snippet's placeholders, in the colours of <paramref name="theme"/>. Computed per frame from the
    /// model rather than stored, because the first three are functions of where the caret is — and a
    /// stored copy would be one keystroke behind.
    /// <para>
    /// Only the matches and the problems in the window become marks. A search over a long file finds
    /// tens of thousands, and every one of them was a decoration the block walked twice to throw away,
    /// on every build.
    /// </para>
    /// </summary>
    private IReadOnlyList<CodeDecoration> Marks(CodeEditorController editor, IReadOnlyList<CodeRange> matches,
        int first, int last, IAppTheme theme)
    {
        var problems = editor.Diagnostics.Items;
        var occurrences = editor.Occurrences.Items;
        if (matches.Count == 0 && occurrences.Count == 0 && !MatchBrackets && editor.Composition is null && problems.Count == 0
            && !editor.Snippet.IsActive && editor.GoTo.Preview is null && editor.Definitions.Link is null) return Decorations;

        var marks = new List<CodeDecoration>(Decorations);
        // What the go-to field reads, its lines washed whole under every other mark, as VS Code washes the
        // range it previews (#1083).
        if (editor.GoTo.Preview is { } previewed && previewed.End.Line >= first && previewed.Start.Line <= last)
            marks.Add(new CodeDecoration(previewed, CodeDecorationKind.Line) { Color = theme.Colors(Variant.Info).Subtle });
        // The word ⌘ links to its definition, underlined in the accent colour, as VS Code draws its
        // goto-definition-link (#1084).
        if (editor.Definitions.Link is { } link && link.End.Line >= first && link.Start.Line <= last)
            marks.Add(new CodeDecoration(link, CodeDecorationKind.Underline) { Color = theme.Colors(Variant.Primary).Base });
        // A snippet's placeholders in view are washed while it is being filled in, the one the carets stand at
        // too, as VS Code washes every tab stop (#1013).
        foreach (var placeholder in editor.Snippet.PlaceholdersIn(first, last))
            marks.Add(new CodeDecoration(placeholder, CodeDecorationKind.Highlight) { Color = theme.Colors(Variant.Info).Subtle });
        // Each problem in view under its range, as a wave in its severity's colour, or three dots for a
        // hint; the block draws one of no width under the cell where it stands.
        foreach (var problem in problems)
        {
            if (problem.Range.End.Line < first || problem.Range.Start.Line > last) continue;
            marks.Add(new CodeDecoration(problem.Range,
                problem.Severity == CodeDiagnosticSeverity.Hint ? CodeDecorationKind.Dots : CodeDecorationKind.Squiggle)
            {
                Color = CodeHoverCard.SeverityColor(theme, problem.Severity),
            });
        }
        // The text an input method is still composing is IN the document, and says so: underlined,
        // in the code's own ink, until it is committed or cancelled.
        if (editor.Composition is { } composition)
            marks.Add(new CodeDecoration(composition, CodeDecorationKind.Underline));
        // The places of the name at the caret in view, under the search's own matches (#1121).
        for (var i = FirstEndingOnOrAfter(occurrences.Count, at => occurrences[at].Range.End.Line, first);
             i < occurrences.Count && occurrences[i].Range.Start.Line <= last; i++)
            marks.Add(new CodeDecoration(occurrences[i].Range, CodeDecorationKind.Highlight)
            {
                Color = CodeBlock.OccurrenceFor(Inverse, theme, occurrences[i].Kind),
            });
        if (matches.Count > 0)
        {
            var current = editor.Selection;
            for (var i = FirstEndingOnOrAfter(matches.Count, at => matches[at].End.Line, first); i < matches.Count && matches[i].Start.Line <= last; i++)
            {
                var match = matches[i];
                // The one the caret is ON wears the outline; the rest are washed. Without that,
                // "next match" moves something nobody can see.
                marks.Add(new CodeDecoration(match,
                    match.Start.Equals(current.Start) && match.End.Equals(current.End)
                        ? CodeDecorationKind.Outline
                        : CodeDecorationKind.Highlight));
            }
        }
        if (MatchBrackets && editor.BracketAtCaret() is { } pair)
        {
            marks.Add(new CodeDecoration(
                new CodeRange(pair.Here, pair.Here with { Column = pair.Here.Column + 1 }),
                CodeDecorationKind.Outline));
            marks.Add(new CodeDecoration(
                new CodeRange(pair.There, pair.There with { Column = pair.There.Column + 1 }),
                CodeDecorationKind.Outline));
        }
        return marks;
    }

    /// <summary>
    /// Adopt the fresh configuration when the reconciler retains this instance across a parent
    /// rebuild — the hook every stateful component needs and this one did not have.
    /// <para>
    /// The base implementation does nothing, which is right for a component whose props never
    /// change, and silently wrong for one whose props do: a page that recomputed
    /// <see cref="Decorations"/> (diagnostics as you type), <see cref="Search"/> or
    /// <see cref="GutterMarkers"/> handed them to a NEW node the reconciler then threw away in
    /// favour of the retained one. The parent rebuilt, its own text updated, and the editor kept
    /// drawing the first frame's configuration forever — with nothing anywhere to say so.
    /// </para>
    /// <para>
    /// <see cref="InitialCode"/> is deliberately NOT adopted: the editor takes its text when it
    /// opens and the document is its own from then on, which is the whole reason it is called
    /// <em>initial</em>. Adopting it would overwrite what someone is typing on every parent build.
    /// </para>
    /// </summary>
    public override void AdoptConfig(UiComponent next)
    {
        if (next is not CodeEditor fresh) return;
        LanguageName = fresh.LanguageName;
        OnChanged = fresh.OnChanged;
        OnSelectionChanged = fresh.OnSelectionChanged;
        ShowLineNumbers = fresh.ShowLineNumbers;
        FirstLineNumber = fresh.FirstLineNumber;
        Height = fresh.Height;
        MaxHeight = fresh.MaxHeight;
        Size = fresh.Size;
        Inverse = fresh.Inverse;
        ReadOnly = fresh.ReadOnly;
        Autofocus = fresh.Autofocus;
        Caption = fresh.Caption;
        GutterMarkers = fresh.GutterMarkers;
        Decorations = fresh.Decorations;
        MatchBrackets = fresh.MatchBrackets;
        ColorBrackets = fresh.ColorBrackets;
        ShowIndentGuides = fresh.ShowIndentGuides;
        PinScopes = fresh.PinScopes;
        Search = fresh.Search;
        OnGutterPressed = fresh.OnGutterPressed;
        Completions = fresh.Completions;
        Diagnostics = fresh.Diagnostics;
        DiagnosticProviders = fresh.DiagnosticProviders;
        HoverProviders = fresh.HoverProviders;
        SignatureProviders = fresh.SignatureProviders;
        SymbolProviders = fresh.SymbolProviders;
        DefinitionProviders = fresh.DefinitionProviders;
        ReferenceProviders = fresh.ReferenceProviders;
        FoldProviders = fresh.FoldProviders;
        HighlightOccurrences = fresh.HighlightOccurrences;
        OccurrenceProviders = fresh.OccurrenceProviders;
        RenameProviders = fresh.RenameProviders;
        ActionProviders = fresh.ActionProviders;
        FormattingProviders = fresh.FormattingProviders;
        SemanticTokenProviders = fresh.SemanticTokenProviders;
        InlayHintProviders = fresh.InlayHintProviders;
        ShowInlayHints = fresh.ShowInlayHints;
        OnEditRequested = fresh.OnEditRequested;
        OnOpenRequested = fresh.OnOpenRequested;
        KeyBindings = fresh.KeyBindings;
    }

    /// <summary>The matches of the app's own <see cref="Search"/>, and the document and the search they were found
    /// for. A document is immutable, so its reference says whether the text changed.</summary>
    private IReadOnlyList<CodeRange> _matches = [];
    private CodeDocument? _matchedIn;
    private CodeSearch? _matchedFor;

    /// <summary>
    /// The matches to mark: those of the find bar while it is open with something in its field, else those of what
    /// the app asked for through <see cref="Search"/>, found again only when the document or the search changed.
    /// Every build scanned the whole file, and a build is a keystroke, a caret blink's worth of state and every step
    /// of a scroll: over 50,000 lines, 4 ms a step before anything was drawn.
    /// </summary>
    private IReadOnlyList<CodeRange> Marked(CodeEditorController editor)
    {
        if (editor.Find.IsOpen && editor.Find.Search.Text.Length > 0) return editor.Find.Matches;
        if (Search is not { } search) return [];
        if (editor.Document != _matchedIn || search != _matchedFor)
        {
            _matches = editor.FindAll(search);
            _matchedIn = editor.Document;
            _matchedFor = search;
        }
        return _matches;
    }

    /// <summary>The index of the first of <paramref name="count"/> ranges that ends on <paramref name="line"/> or after
    /// it, each one's end asked of <paramref name="endLine"/>. They are in document order and never overlap, so their
    /// ends are in order too.</summary>
    private static int FirstEndingOnOrAfter(int count, Func<int, int> endLine, int line)
    {
        var low = 0;
        var high = count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (endLine(middle) < line) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    /// <summary>Whether <paramref name="editor"/> has something open that stands at a place in the code, drawn or not:
    /// a list, a card, a message or a panel, which move as the room around the code does.</summary>
    private static bool Offers(CodeEditorController editor) =>
        editor.Completion.IsOpen || editor.Actions.IsOpen || editor.Hover.IsOpen || editor.SignatureHelp.IsOpen
        || editor.GoTo.NotFound is not null || editor.Rename.Refusal is not null || editor.Actions.NothingAt is not null;

    public override VisualNode Build(ComponentContext context)
    {
        var editor = Editor;
        editor.ReadOnly = ReadOnly;
        HandProviders(editor.Completion);
        HandIntelligence(editor);
        HandKeyBindings(editor);
        // The controller's OWN highlighter, kept across frames: a keystroke re-colours the line it
        // touched and stops, where a fresh one per frame would re-tokenize the file per character.
        var highlighter = editor.Highlighter;

        var metrics = CodeBlock.MetricsFor(context, Size, ShowLineNumbers,
            FirstLineNumber + editor.Document.LineCount - 1);
        // The gutter takes the chevrons right of its numbers, as VS Code's folding column stands (#1119): always,
        // regions or none, or the code would move sideways each time the first one came or the last one went.
        // With no numbers there is no gutter, and a folded header still shows its marker.
        if (ShowLineNumbers) metrics = metrics with { GutterWidth = metrics.GutterWidth + CodeBlock.FoldSlot };

        // THE grid, handed to the engine — the only thing that turns a position into a point. The
        // block draws the lines on these same numbers, so the caret and the glyphs cannot disagree.
        // BEFORE the block reads the selection's bands: read first, they were drawn on the grid of
        // the build before, which on the first frame is the default one.
        editor.Grid = new CodeGrid(new Point(metrics.ContentLeft, metrics.ContentTop),
            new Size(metrics.ColumnWidth, metrics.LineHeight));

        // A BOUNDED editor scrolls the code inside it and builds only the lines in view: one that
        // fills its place (an IDE's pane), one of a fixed height, and one capped by MaxHeight. Only
        // an uncapped Hug grows with the code, and builds all of it, because all of it is on screen.
        var bounded = Height.Kind != SizeKind.Hug;
        var windowed = bounded || MaxHeight > 0;
        if (!windowed)
        {
            // An editor with no viewport shows every line. The window it had while it had one went
            // on limiting the build: a Fill editor switched to Hug went on building lines 1168 to
            // 1220 of 2000, and every other line was blank. And a viewport mounted again later
            // starts at the top, where this offset has to start too.
            ForgetViewport();
        }
        // A viewport mounted now goes to the last place the editor was asked to show before it says where it
        // stands, so its first window is there: at the top, the frame a person sees had no line in it (#2808).
        else if (!_viewportStands && editor.VerticalScroll is { } asked) _offset = asked.Offset;
        // And across, for the columns of a long line in view (#3144).
        if (!_slideStands && editor.HorizontalScroll is { } across) _scrollX = across.Offset;
        // The lines this build draws, and the only ones anything is measured on: the selection's
        // bands and the matches are asked for between these two, not over the whole file.
        // Counted in ROWS: a folded region's lines have none (#1119), as a diff's hidden runs have one.
        var shown = editor.Grid.Rows;
        var rowCount = shown?.RowCount ?? editor.Document.LineCount;
        var viewportHeight = windowed ? CodeBlock.ViewportOf(_viewport, Height, MaxHeight) : 0;
        var (firstRow, lastRow) = CodeBlock.WindowOf(rowCount, metrics.LineHeight, _offset, viewportHeight);
        var (first, last) = shown?.LinesIn(firstRow, lastRow) ?? (firstRow, lastRow);

        // The lines pinned over the first ones the view has (#1126), which the lines this build draws may not hold.
        ReportView(editor, windowed);
        var pinned = editor.PinnedScopes.Lines;

        // Every match, found once per search: the marks and the bar's count both read it.
        var matches = Marked(editor);

        // The empty-string constructor + inits, NOT the (document, language) pair as arguments:
        // the transpiled twin has one constructor whose body is the string shape, and the property
        // assignment lands after it on both sides. CodeBlock.Of is this same move, packaged.
        var block = new CodeBlock("")
        {
            Document = editor.Document,
            Language = highlighter.Language,
            Decorations = Marks(editor, matches, first, last, context.Theme),
            ShowLineNumbers = ShowLineNumbers,
            FirstLineNumber = FirstLineNumber,
            // Bare content — see CodeBlock.Standalone. The slab and both scroll views are built
            // below, OUTSIDE the surface, so the marks travel with the code instead of being
            // painted against a box the code slid out from under.
            Standalone = false,
            Size = Size,
            Inverse = Inverse,
            GutterMarkers = Gutter(editor, first, last, pinned),
            OnGutterPressed = OnGutterPressed,
            // The rows a folded region hides, and the regions the gutter's chevrons fold (#1119): the ones of the
            // lines this build draws, and every folded one, whose marker the code is made wide enough for. A key
            // read every region of the file here (#3115).
            Rows = shown,
            Folds = [.. editor.Folding.RegionsIn(first, last), .. editor.Folding.FoldedRegions],
            FoldedLines = HeadersOf(editor.Folding.FoldedRegions),
            // Folding.Changed asks for the build.
            OnFoldPressed = ToggleFold,
            Highlighter = highlighter,
            // THE grid — the same numbers the surface places the caret and the band on.
            Metrics = metrics,
            // The window the block builds. Both numbers come back from layout, and until they do the
            // window is as tall as it can turn out to be.
            ViewportOffset = _offset,
            ViewportHeight = viewportHeight,
            ViewportWidth = _viewportWidth,
            ViewportLeft = _scrollX,
            // Every caret's line is washed, and the selections are drawn under the text — the pieces of
            // state the read-only block cannot know about. All are the ENGINE's measurements, on the grid
            // handed to it above, and only for the lines the window builds.
            ActiveLines = editor.CaretLinesIn(first, last),
            SelectionBands = editor.SelectionBandsIn(first, last),
            Selections = editor.SelectionsIn(first, last),
            WidestLine = editor.WidestLine,
            LineCells = line => editor.CellsOf(line),
            ColorBrackets = ColorBrackets,
            ShowIndentGuides = ShowIndentGuides,
            ActiveGuideLine = editor.Caret.Line,
            IndentGuides = editor.IndentGuides,
        };

        // The editor's own view, in the surface's coordinates: what of the code its scrollers show.
        var codeHeight = 2 * metrics.ContentTop + rowCount * metrics.LineHeight;
        var surfaceHeight = bounded ? MathF.Max(codeHeight, _viewport) : codeHeight;
        var viewTop = windowed ? _offset : 0;
        var viewBottom = windowed && _viewport > 0 ? MathF.Min(_offset + _viewport, surfaceHeight) : surfaceHeight;
        // What stands in the view stands under the lines pinned over it.
        var clearTop = viewTop + CodePinnedScopesView.HeightOf(pinned, metrics.LineHeight);
        // The list and the notes, drawn by the surface over the code, in its own coordinates, so they move with the
        // code (docs/CODE-EDITOR-PLAN.md, §7): a note over the line it explains, under it when the window has no room above.
        // What a pinned line covers is out of sight, as what is scrolled away is.
        var view = new Rect(_scrollX, clearTop, _viewportWidth, viewBottom - clearTop);
        // The light bulb's place, while the line has something to offer (#1122), which the list opened from it stands under.
        var bulb = editor.Actions.IsOffering ? CodeActionView.BulbAt(editor, metrics, view) : null;
        if (!editor.Actions.IsOpen) _fromBulb = false;
        // They stand in the window, past the editor's own edges, once the surface has said how much of it there is (#1024):
        // until then, in a page a server wrote and in the first build, in the editor's view.
        var noteRoom = _offers.Room is { } told
            ? new SurfaceRoom(told.Window, CodePinnedScopesView.ClearOf(told.Shown, clearTop))
            : new SurfaceRoom(view, view);
        var offers = _offers.Build(context, editor, metrics, noteRoom,
            notesAbove: true, notesUnderList: false, around: null, explained: null, index => Pick(editor, index),
            _fromBulb ? bulb : null);

        VisualNode surface = new CodeSurface(block, editor)
        {
            Label = Caption ?? SdkStrings.CodeEditor,
            // The caret writes with the BLOCK's ink, not the page's — see CodeBlock.InkFor.
            CaretColor = CodeBlock.InkFor(Inverse, context.Theme),
            // The controller mutates outside the tree, so the rebuild has to be asked for. This is
            // the seam: everything the surface does ends here, and here is where the app hears it.
            OnChanged = () => SetState(() => Notify(editor)),
            Options = offers.Options,
            OptionsOrigin = offers.OptionsOrigin,
            HighlightedOption = offers.HighlightedOption,
            Notes = offers.Notes,
            OnRoomChanged = room => _offers.Keep(room, Offers(editor), change => SetState(change)),
            // A caret that goes up is brought under what is pinned for its line, never behind it.
            ScrollPadding = new EdgeInsets(0, editor.PinnedScopes.HeightOver(editor.Caret.Line), 0, 0),
        };

        // The viewport lives OUT HERE, around the surface, rather than inside the block. One
        // coordinate space is the whole point: the surface travels with the code, so the caret and
        // the selection — which are drawn against it — travel with it too, and a pointer lands on
        // the column it is pointing at however far the file has been scrolled.
        //
        // Note the order: the SCROLLERS take the room they are given, and the surface is never smaller
        // than that room and as large as its code past it. That is what keeps a long line from widening
        // the pane it sits in — the viewport takes the width it is given and the line overflows INSIDE
        // it, which is the whole reason a scroll view is here at all.
        //
        // And it is LAYOUT that makes the surface fill the room, never a number reported from it (#1143):
        // both scroll views fill their viewports, and the row below stretches this one to the vertical
        // viewport's height, so the code under a short file is as tall as the room under this scroll
        // view's own scrollbar. A press under the last line is in the code, and a short file never scrolls
        // by the scrollbar a reported height counted as room.
        VisualNode viewport = new ScrollView(surface, ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fill,
            FillViewport = true,
            // How wide it turned out to be, handed back to the block so the code is never narrower
            // than the space you can click in.
            OnViewportChanged = viewport =>
            {
                if (MathF.Abs(viewport.Width - _viewportWidth) < 1) return;
                SetState(() => _viewportWidth = viewport.Width);
            },
            // How far it slid, which what stands at a place in the code reads, the completion list, the card, the panel, the
            // rename's field, the light bulb and the pinned lines, and a long line for the columns it draws: a rebuild while
            // one shows, or as other columns come into view, and otherwise a number kept for when one opens.
            OnScrolled = offset =>
            {
                _slideStands = true;
                if (MathF.Abs(offset - _scrollX) < 1) return;
                if (Offers(editor) || editor.Rename.IsOpen || editor.Actions.IsOffering || pinned.Count > 0
                    || CodeBlock.ShowsOtherColumns(editor.WidestLine, _scrollX, offset, metrics.ColumnWidth))
                    SetState(() => _scrollX = offset);
                else _scrollX = offset;
                ReportView(editor, windowed);
            },
            // Where the editor asks the code to slide to: a position brought into view across (#1083).
            Request = editor.HorizontalScroll,
        };

        // THE GUTTER, beside the sideways scroll and inside the vertical one below: the numbers
        // travel down the file with the code and stay put as it slides across. The block's own
        // instance builds them, over the same window, so there is one set of numbers built from one
        // measurement — and ContentLeft counts from where the CODE begins, not from where the gutter
        // does, which is what makes this arrangement possible at all.
        //
        // The row is there with no gutter too, and STRETCHES what it holds: the sideways scroll view is
        // then as tall as the row, which the vertical viewport fills, so the code fills the room. Straight
        // inside the vertical scroll view, the web resolved the sideways one's `height: 100%` to exactly
        // the viewport, and a file longer than its pane was cut at its bottom with nothing to scroll.
        //
        // In a view of its own it takes the height of what the vertical scroll view holds, the pinned lines, which have
        // none, and this.
        var row = new Row(gap: 0)
        {
            Width = SizeValue.Fill, Height = windowed ? SizeValue.Fill : SizeValue.Hug, Cross = CrossAlign.Stretch,
        };
        if (ShowLineNumbers) row.Add(block.Gutter(context));
        // The editor's autofocus is the Focus around the code alone: the gutter before it holds stops of its own, the line
        // numbers an app gives a press. There whether it asks or not, so the code keeps its place in the tree.
        row.Add(new Flexible(new Focus(viewport, autofocus: Autofocus)));
        viewport = row;

        if (windowed)
        {
            var scrolled = new Column(gap: 0) { Width = SizeValue.Fill };
            scrolled.Add(CodePinnedScopesView.Build(context, block, pinned, metrics.LineHeight, _scrollX,
                line => Act(() => editor.PinnedScopes.GoTo(line))));
            scrolled.Add(row);
            viewport = scrolled;
            viewport = new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = bounded ? SizeValue.Fill : SizeValue.Hug,
                // A Hug editor's cap is the viewport's; a bounded one's caps the whole editor below.
                MaxHeight = !bounded && MaxHeight > 0 ? SizeValue.Fixed(MaxHeight) : SizeValue.Hug,
            }, new ScrollView(viewport)
            {
                Width = SizeValue.Fill,
                Height = bounded ? SizeValue.Fill : SizeValue.Hug,
                // The row is never shorter than the viewport, so the code under a short file is the
                // code's own room, from the first frame.
                FillViewport = true,
                // The window the block builds, reported from the viewport that actually moves.
                OnScrolled = offset =>
                {
                    _viewportStands = true;
                    if (MathF.Abs(offset - _offset) < 1) return;
                    SetState(() => _offset = offset);
                    ReportView(editor, windowed);
                },
                // Where the editor asks the code to scroll to: a line centred, the view given back (#1083).
                Request = editor.VerticalScroll,
                OnViewportChanged = viewport =>
                {
                    _viewportStands = true;
                    if (MathF.Abs(viewport.Height - _viewport) < 1) return;
                    SetState(() => _viewport = viewport.Height);
                },
            });
        }

        // The slab the block used to paint for itself. It is out here now because it has to be the
        // VIEWPORT's frame, not the content's: a slab as wide as the file would round its corners
        // somewhere off screen.
        surface = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = bounded ? SizeValue.Fill : SizeValue.Hug,
            Background = CodeBlock.SurfaceFor(Inverse, context.Theme),
            CornerRadius = new CornerRadii(context.Theme.Shape(ShapeScale.Medium)),
            Clip = true,
        }, viewport);

        // THE LAYERS, always: the code first, then its caption in the corner, then the find bar over
        // both. The code is the first layer whether or not anything is over it, so it keeps its place
        // in the tree. Opening find used to wrap it in a Stack it did not have before, which made it
        // a new surface to every host: the scroll went back to the top, "next" revealed nothing
        // (a surface seen for the first time is where it opened), and on Photon the keyboard pointed
        // at a path nothing had any more.
        // A bounded editor with a cap takes the height its place gives it up to the cap, slab and
        // all. The cap was the inner viewport's alone, and a Fill editor in a pane taller than it
        // drew an empty slab below the code. The box that caps it is always there, capping or not,
        // so a cap set or taken away leaves the code where it was in the tree.
        var capped = bounded && MaxHeight > 0;
        var layers = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        layers.Add(surface);
        if (CodeBlock.Corner(Caption, null, Inverse, context.Theme) is { } corner) layers.Add(corner);
        if (editor.Find.IsOpen)
            layers.Add(new Positioned(CodeFindBar.Build(context, editor, _viewportWidth, _findField, Act),
                top: Space.S2, end: Space.S2));
        // The light bulb by the caret's line, over the code's frame too, so a press on it is its own and moves no caret
        // (#1122).
        if (bulb is { } lit)
            layers.Add(new Positioned(CodeActionView.Button(context.Theme, metrics, () => Act(() =>
            {
                if (editor.Actions.Close()) return;
                _fromBulb = editor.Actions.Open();
            })), top: lit.Y - viewTop, start: (ShowLineNumbers ? metrics.GutterWidth : 0) + lit.X - _scrollX));
        // The rename's field at the name, over the code's frame rather than in it: a field inside the surface would have
        // its own caret and its own presses in the code's (#1121).
        if (editor.Rename.Range is { } renamed && editor.Rename.IsOpen)
        {
            var name = editor.CaretRect(renamed.Start);
            var gutter = ShowLineNumbers ? metrics.GutterWidth : 0;
            layers.Add(CodeRenameField.Build(context, editor.Rename, _renameField, new Point(gutter + name.X - _scrollX, name.Y - viewTop),
                name.Height, new Size(_viewportWidth > 0 ? gutter + _viewportWidth : 0, viewBottom - viewTop), Act));
        }
        // The go-to field over the top of the code, centred, as VS Code's quick input stands over its editor
        // (#1083), over the find bar when both show.
        var goTo = editor.GoTo;
        if (goTo.IsOpen)
        {
            var width = _viewportWidth > 0
                ? MathF.Min(CodeGoToView.MaxWidth, MathF.Max(Space.S4 * 12, _viewportWidth - 2 * Space.S4))
                : CodeGoToView.MaxWidth;
            // The page follows the selection past either end, and PageUp and PageDown step by it.
            if (goTo.Selected >= 0)
            {
                if (goTo.Selected < _goToTop) _goToTop = goTo.Selected;
                if (goTo.Selected >= _goToTop + CodeGoToView.PageRows) _goToTop = goTo.Selected - CodeGoToView.PageRows + 1;
            }
            _goToTop = Math.Max(0, Math.Min(_goToTop, goTo.Entries.Count - CodeGoToView.PageRows));
            goTo.PageSize = CodeGoToView.PageRows;
            var centred = new Row(main: MainAlign.Center) { Width = SizeValue.Fill };
            centred.Add(CodeGoToView.Build(context, editor, metrics, width, _goToTop,
                typed => SetState(() => goTo.Query = typed),
                () => SetState(() =>
                {
                    if (goTo.Accept()) Notify(editor);
                }),
                () => SetState(() => goTo.Dismiss()),
                index => SetState(() =>
                {
                    goTo.Select(index);
                    if (goTo.Accept()) Notify(editor);
                })));
            layers.Add(new Positioned(centred, top: Space.S2, start: 0, end: 0));
        }
        else _goToTop = 0;
        // The field's keys, wherever the keyboard is in this editor and only while it shows: the arrows and the
        // page keys walk its list and Escape closes it, giving the view back; the list hangs with no scrim, so
        // no panel's Escape stands in for it. Enter is the field's own. Chords
        // of the editor's own, as the find bar's Escape is, and inside it, so Escape closes the field first;
        // and mounted whether it shows or not, so nothing under them moves in the tree.
        VisualNode keyed = layers;
        keyed = GoToKey(keyed, "ArrowDown", goTo.IsOpen, () => goTo.SelectNext());
        keyed = GoToKey(keyed, "ArrowUp", goTo.IsOpen, () => goTo.SelectPrevious());
        keyed = GoToKey(keyed, "PageDown", goTo.IsOpen, () => goTo.SelectNextPage());
        keyed = GoToKey(keyed, "PageUp", goTo.IsOpen, () => goTo.SelectPreviousPage());
        keyed = GoToKey(keyed, "Escape", goTo.IsOpen, () => goTo.Close());
        // F4 and ⇧F4 walk a list of places while it shows, as they walk its places once it is closed (#1084).
        var placesShown = goTo.IsOpen && CodeGoToView.Lists(goTo.Mode);
        keyed = GoToKey(keyed, "F4", placesShown, () => goTo.NextPlace());
        keyed = new Shortcut(keyed, new KeyChord("F4", KeyModifiers.Shift), () => SetState(() => goTo.PreviousPlace()),
            focusScoped: true, enabled: placesShown);
        // Escape closes the bar wherever the keyboard is in this editor, the bar or the code, and only
        // while the bar is open: a chord of the editor's own, so that of two editors on one page the
        // one in use closes its bar, and one that binds nothing while the bar is closed, so a dialog
        // around the editor keeps its Escape (#457). Page-wide, the last bar mounted closed wherever
        // the keyboard was.
        var closable = new Shortcut(keyed, KeyChord.Escape, () => Act(() => editor.Find.Close()),
            focusScoped: true, enabled: editor.Find.IsOpen);
        // The chords that open the bar, answered wherever the keyboard is in this editor: in the code, whose keymap
        // names them, and on whatever stands over it, a chevron, the caption's button, the bar. Of two editors on one
        // page the one in use opens its find: page-wide, the last editor mounted took ⌘F wherever the keyboard was.
        // They wrap the layers whether the bar is open or not, so nothing under them moves in the tree.
        var findable = CodeFindBar.Keyed(closable, editor, CodeFindBar.Opens, Act);
        // Code reads left to right in every language, and the notes, the caret's door and the go-to
        // field stand where the engine measured them, from the left (#1568).
        return new Directionality(TextDirection.LeftToRight, new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = Height,
            MaxHeight = capped ? SizeValue.Fixed(MaxHeight) : SizeValue.Hug,
        }, findable));
    }

    /// <summary>One key of the go-to field, answered while the keyboard is in this editor and only while the
    /// field shows.</summary>
    private Shortcut GoToKey(VisualNode child, string key, bool open, Func<bool> act) =>
        new(child, new KeyChord(key, KeyModifiers.None), () => SetState(() => act()), focusScoped: true, enabled: open);

    /// <summary>
    /// An app keeps an editor in a field and shows it again, in a tab. The viewport it is given then is a new one, at the
    /// top or where the editor was last asked to go, so nothing is kept of where the one before it stood (#2808).
    /// </summary>
    protected override void OnUnmount()
    {
        ForgetViewport();
        _viewportWidth = 0;
        _scrollX = 0;
        _slideStands = false;
    }

    private void ForgetViewport()
    {
        _offset = 0;
        _viewport = 0;
        _viewportStands = false;
    }

    /// <summary>Tells the editor the part of its code on screen, in the surface's coordinates (#1083): the two
    /// scroll views' offsets and sizes. Only a windowed editor scrolls its code; an uncapped Hug one is all on
    /// screen, its page scrolling instead, and has no height to centre in.</summary>
    private void ReportView(CodeEditorController editor, bool windowed) =>
        editor.View = new Rect(_scrollX, windowed ? _offset : 0, _viewportWidth, windowed ? _viewport : 0);

    /// <summary>Runs what a control or a chord of the editor's own does, draws the editor again, and tells the app
    /// what it changed, as it is told of a key's.</summary>
    private void Act(Action change) => SetState(() =>
    {
        change();
        Notify(Editor);
    });
}
