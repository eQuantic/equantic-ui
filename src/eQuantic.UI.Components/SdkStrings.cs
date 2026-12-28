using System.Collections.Generic;
using System.Globalization;
using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The SDK's OWN user-facing strings — every built-in label a component shows or announces,
/// behind one seam (I18N-PLAN D14). Components never hardcode a UI string: they read a property
/// here, and the property reads <c>SdkResources</c> — an ordinary ResXFileCodeGenerator accessor
/// over <c>SdkResources.resx</c> and its translations. Properties, never consts: a const crosses
/// assemblies by VALUE, and inlined call sites would keep announcing the build machine's language.
/// <para>
/// Localized on every target by the SAME mechanism an app's own strings use — the real
/// <c>ResourceManager</c> over satellite assemblies on server and native (D10), and eqc's accessor
/// rewrite into the culture catalog on the web (D2). An app with ZERO resx of its own still gets a
/// Checkbox that announces "Marcado" to a pt-BR screen reader, because the SDK's keys ride the
/// app's catalogs the moment a component that uses them is reachable.
/// </para>
/// </summary>
public static class SdkStrings
{
    // Toggle state announcements (Checkbox, Switch) — assistive-tech wording, not visible text.
    // Checked/Unchecked/PartlySelected/On/Off lived here while a check's STATE went into its
    // accessible NAME. The state rides aria-checked / SemanticNode.Checked now — the platform
    // announces it in the user's language, which no resx of ours could ever have matched.

    /// <summary>The scrim/affordance label every dismissible surface shares (Banner, Dialog,
    /// Drawer, BottomSheet) — one string, one casing, for all of them.</summary>
    public static string Dismiss => SdkResources.Dismiss;
    // CookieConsent — the question, the two answers and the policy link.
    public static string CookieConsentTitle => SdkResources.CookieConsentTitle;
    public static string CookieConsentBody => SdkResources.CookieConsentBody;
    public static string AcceptCookies => SdkResources.AcceptCookies;
    public static string RejectCookies => SdkResources.RejectCookies;
    public static string PrivacyPolicy => SdkResources.PrivacyPolicy;

    /// <summary>An Input chip's trailing remove affordance.</summary>
    public static string Remove => SdkResources.Remove;

    // SearchField.
    public static string SearchPlaceholder => SdkResources.SearchPlaceholder;
    public static string ClearSearch => SdkResources.ClearSearch;

    /// <summary>The code editor's accessible name when the app gives it no caption.</summary>
    public static string CodeEditor => SdkResources.CodeEditor;

    /// <summary>What a press on a gutter row acts on, for assistive tech: "Line 12". The culture is
    /// named: where no model binds the resource (an app's build reads this file as source), a
    /// template in first place could be a provider, and eqc refuses to guess which.</summary>
    public static string LineNumbered(int number) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.LineNumbered, number);

    // The code diff: a folded run of unchanged lines, the way through the changes, and its two sides.

    /// <summary>What a folded run says it hides: one line in the singular, any other count in the
    /// plural, which is the whole of the rule in the languages the SDK ships.</summary>
    public static string UnchangedLines(int count) =>
        count == 1 ? SdkResources.UnchangedLine : string.Format(CultureInfo.CurrentCulture, SdkResources.UnchangedLines, count);

    /// <summary>What a folded run is called when the view that folded it gave it no words: how many
    /// lines it holds. The row is a control, and a control with no name is one assistive tech cannot
    /// announce.</summary>
    public static string HiddenLines(int count) =>
        count == 1 ? SdkResources.HiddenLine : string.Format(CultureInfo.CurrentCulture, SdkResources.HiddenLines, count);

    public static string PreviousChange => SdkResources.PreviousChange;
    public static string NextChange => SdkResources.NextChange;
    public static string ShowInline => SdkResources.ShowInline;
    public static string ShowSideBySide => SdkResources.ShowSideBySide;

    /// <summary>The name of a diff's original side, when the app names no file.</summary>
    public static string DiffOriginal => SdkResources.DiffOriginal;

    /// <summary>The name of a diff's modified side, when the app names no file.</summary>
    public static string DiffModified => SdkResources.DiffModified;

    // The code editor's find bar.
    public static string Find => SdkResources.Find;
    public static string PreviousMatch => SdkResources.PreviousMatch;
    public static string NextMatch => SdkResources.NextMatch;
    public static string CloseFind => SdkResources.CloseFind;
    public static string MatchCase => SdkResources.MatchCase;
    public static string WholeWord => SdkResources.WholeWord;
    public static string UseRegex => SdkResources.UseRegex;
    public static string ToggleReplace => SdkResources.ToggleReplace;
    public static string Replace => SdkResources.Replace;
    public static string ReplaceAll => SdkResources.ReplaceAll;
    public static string NoMatches => SdkResources.NoMatches;

    /// <summary>Which match the selection is on, a question mark when it is on none, and how many there are.</summary>
    public static string MatchPosition(string index, string count) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.MatchPosition, index, count);

    // The code editor's go-to field (#1083): its name, how to start, what a line it reads says, and what its
    // symbols say when there are none to list.
    public static string GoTo => SdkResources.GoTo;
    public static string GoToStart => SdkResources.GoToStart;

    /// <summary>What the field says before a line is typed: the lines there are.</summary>
    public static string GoToLinePrompt(int lines) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.GoToLinePrompt, lines);

    /// <summary>What the field says of a line read with no column after it.</summary>
    public static string GoToLineOrColumn(int line) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.GoToLineOrColumn, line);

    /// <summary>What the field says of a line read with a column asked for and not typed yet.</summary>
    public static string GoToColumnPrompt(int line, int columns) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.GoToColumnPrompt, line, columns);

    /// <summary>What the field says of a line and a column read.</summary>
    public static string GoToPosition(int line, int column) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.GoToPosition, line, column);

    /// <summary>The heading over the symbols listed: how many.</summary>
    public static string SymbolsCount(int count) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.SymbolsCount, count);

    public static string NoSymbols => SdkResources.NoSymbols;
    public static string NoMatchingSymbols => SdkResources.NoMatchingSymbols;
    public static string NoSymbolProvider => SdkResources.NoSymbolProvider;
    public static string ReadingSymbols => SdkResources.ReadingSymbols;

    // The places a name is defined and used, listed or not found (#1084).
    public static string DefinitionsCount(int count) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.DefinitionsCount, count);
    public static string DeclarationsCount(int count) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.DeclarationsCount, count);
    public static string TypeDefinitionsCount(int count) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.TypeDefinitionsCount, count);
    public static string ImplementationsCount(int count) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.ImplementationsCount, count);
    public static string ReferencesCount(int count) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.ReferencesCount, count);
    public static string FilterPlaces => SdkResources.FilterPlaces;
    public static string NoMatchingPlaces => SdkResources.NoMatchingPlaces;
    public static string NoDefinitionFound(string word) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.NoDefinitionFound, word);
    public static string NoDefinition => SdkResources.NoDefinition;
    public static string NoDeclarationFound(string word) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.NoDeclarationFound, word);
    public static string NoDeclaration => SdkResources.NoDeclaration;
    public static string NoTypeDefinitionFound(string word) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.NoTypeDefinitionFound, word);
    public static string NoTypeDefinition => SdkResources.NoTypeDefinition;
    public static string NoImplementationFound(string word) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.NoImplementationFound, word);
    public static string NoImplementation => SdkResources.NoImplementation;
    public static string NoReferencesFound(string word) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.NoReferencesFound, word);
    public static string NoReferences => SdkResources.NoReferences;

    // The rename's field, and what is said when nothing was renamed and no provider said why (#1121).
    public static string NewName => SdkResources.NewName;
    public static string CannotRename => SdkResources.CannotRename;

    // The light bulb, and what ⌘. says where nothing can be done (#1122).
    public static string ShowCodeActions => SdkResources.ShowCodeActions;
    public static string NoCodeActions => SdkResources.NoCodeActions;

    // A region's chevron and a folded header's marker, named by the lines they fold (#1119).
    public static string FoldLines(int from, int to) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.FoldLines, from, to);
    public static string UnfoldLines(int from, int to) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UnfoldLines, from, to);

    /// <summary>A code block's copy button.</summary>
    public static string CopyCode => SdkResources.CopyCode;

    // The calendar's own chrome. The month and day NAMES are not here — those come from the
    // culture itself (Primitives.CalendarNames), the way .NET reads them, and no resx of ours
    // could keep up with every locale. What a resx owns is the wording AROUND them.

    /// <summary>The calendar's step-back affordance, announced to assistive tech.</summary>
    public static string PreviousMonth => SdkResources.PreviousMonth;

    /// <summary>The calendar's step-forward affordance.</summary>
    public static string NextMonth => SdkResources.NextMonth;

    // Pagination: the steps either side of the page list, and how a page announces itself (#1874).
    public static string PreviousPage => SdkResources.PreviousPage;
    public static string NextPage => SdkResources.NextPage;

    /// <summary>A page's accessible name: "Page 3". The culture is named, as <see cref="LineNumbered"/>
    /// says why.</summary>
    public static string PageNumbered(int page) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.PageNumbered, page);

    /// <summary>What today's cell is called beyond its date — the ring is paint, this is the word.</summary>
    public static string Today => SdkResources.Today;

    /// <summary>A date picker's accessible name when the app supplies none.</summary>
    public static string ChooseDate => SdkResources.ChooseDate;

    /// <summary>A time picker's accessible name when the app supplies none.</summary>
    public static string ChooseTime => SdkResources.ChooseTime;

    /// <summary>What a select's closed field shows before a choice, when the app hands no hint.</summary>
    public static string SelectHint => SdkResources.SelectHint;

    // MoneyInput and NumberInput: what the field wants, when what was typed is not it.

    /// <summary>What a money field says of text that is no amount, with one written as the field writes it.</summary>
    public static string AmountExpected(string example) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.AmountExpected, example);

    /// <summary>What a number field says of text that is no whole number, with one as the field writes it.</summary>
    public static string WholeNumberExpected(string example) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.WholeNumberExpected, example);

    /// <summary>What a field says of a value outside its range, its bounds written as the field writes them.</summary>
    public static string ValueBetween(string least, string most) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.ValueBetween, least, most);

    /// <summary>What a field with only a least value says of one under it.</summary>
    public static string ValueAtLeast(string least) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.ValueAtLeast, least);

    /// <summary>What a field with only a greatest value says of one over it.</summary>
    public static string ValueAtMost(string most) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.ValueAtMost, most);

    /// <summary>A field's accessible name with what is drawn beside its text: <c>Price (€)</c>.</summary>
    public static string NamedWithAffixes(string label, string affixes) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.NamedWithAffixes, label, affixes);

    /// <summary>A number with its unit, in the language's order: <c>30 days</c>.</summary>
    public static string ValueWithUnit(string number, string unit) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.ValueWithUnit, number, unit);

    /// <summary>
    /// What shape the typed row expects: <c>MM/DD/YYYY</c> in the United States,
    /// <c>DD/MM/AAAA</c> in Brazil, <c>YYYY-MM-DD</c> in Sweden.
    /// <para>
    /// Half derived, half translated, because the hint IS two facts. The ORDER and the separators
    /// belong to the culture's data — <see cref="CalendarNames.ShortDatePattern"/>, the same
    /// string the parser reads, so the hint can never ask for an order the field refuses. The
    /// LETTERS belong to the language: Portuguese writes the year AAAA, for ano.
    /// </para>
    /// </summary>
    public static string DateFormatHint => Hint(CalendarNames.ShortDatePattern, DateFormatLetters);

    /// <summary>The three letters this language stands the parts of a date on, in the fixed order
    /// day, month, year — "DMY" in English, "DMA" in Portuguese. Three characters rather than a
    /// finished hint, because the arrangement is the culture's job and not the translator's.
    /// </summary>
    public static string DateFormatLetters => SdkResources.DateFormatLetters;

    /// <summary>
    /// The pattern with each component widened to the shape people write placeholders in
    /// (<c>M</c> and <c>MM</c> both read MM) and everything else — separators, the era marker
    /// some calendars lead with — kept exactly as the culture has it.
    /// </summary>
    private static string Hint(string pattern, string letters)
    {
        var day = letters.Length > 0 ? letters[0] : 'D';
        var month = letters.Length > 1 ? letters[1] : 'M';
        var year = letters.Length > 2 ? letters[2] : 'Y';

        var hint = new StringBuilder();
        var i = 0;
        while (i < pattern.Length)
        {
            var letter = pattern[i];
            // A QUOTED literal is text, not a component: Bulgarian's short pattern ends in
            // `'г'.` for "година", and reading its letters would both mangle the word and leave
            // the quote marks standing in the hint.
            if (letter == '\'')
            {
                var close = pattern.IndexOf('\'', i + 1);
                if (close < 0)
                {
                    hint.Append(pattern.Substring(i + 1));
                    break;
                }
                hint.Append(pattern.Substring(i + 1, close - i - 1));
                i = close + 1;
                continue;
            }

            var run = 1;
            while (i + run < pattern.Length && pattern[i + run] == letter) run++;
            if (letter == 'd') hint.Append(day).Append(day);
            else if (letter == 'M') hint.Append(month).Append(month);
            else if (letter == 'y') hint.Append(year).Append(year).Append(year).Append(year);
            else hint.Append(pattern.Substring(i, run));
            i += run;
        }
        return hint.ToString();
    }

    /// <summary>The sheet surface's accessible name when the app supplies none.</summary>
    public static string Spreadsheet => SdkResources.Spreadsheet;

    /// <summary>The formula bar's accessible name.</summary>
    public static string FormulaBar => SdkResources.FormulaBar;

    /// <summary>The name box's accessible name.</summary>
    public static string NameBox => SdkResources.NameBox;

    /// <summary>What the name box says when Go To names nothing in the grid, as Excel's "Reference isn't valid"
    /// (#1078).</summary>
    public static string InvalidReference => SdkResources.InvalidReference;

    /// <summary>What a cell's entry says when its formula has something missing or out of place: the entry stays open
    /// and is marked invalid with these words (#989).</summary>
    public static string FormulaProblemMisplaced => SdkResources.FormulaProblemMisplaced;

    /// <summary>What a cell's entry says when the parentheses of its formula do not match.</summary>
    public static string FormulaProblemParentheses => SdkResources.FormulaProblemParentheses;

    /// <summary>What a cell's entry says when a text in its formula is never closed.</summary>
    public static string FormulaProblemText => SdkResources.FormulaProblemText;

    /// <summary>What a cell's entry says when its formula is longer or nested deeper than Excel allows.</summary>
    public static string FormulaProblemSize => SdkResources.FormulaProblemSize;

    /// <summary>The word a spreadsheet cell reads as true and shows for it, Excel's in the app's language ("TRUE",
    /// "VERDADEIRO") (#987).</summary>
    public static string SheetTrue => SdkResources.SheetTrue;

    /// <summary>The word a spreadsheet cell reads as false and shows for it ("FALSE", "FALSO").</summary>
    public static string SheetFalse => SdkResources.SheetFalse;

    /// <summary>The size of the range a drag is drawing, as the name box shows it while it lasts: rows by
    /// columns, in the letters Excel uses in the app's language ("5R x 3C").</summary>
    public static string RangeSize(int rows, int columns) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.RangeSize, rows, columns);

    /// <summary>What the grid announces when the active cell moves (#1081): its address and the text it
    /// holds, or the word for blank when it holds none ("B3, 14,02"; "C3, blank").</summary>
    public static string CellAnnouncement(string address, string text) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.CellAnnouncement, address,
            text.Length == 0 ? SdkResources.CellBlank : text);

    /// <summary>What the grid announces when the active range grows or shrinks around the active cell
    /// (#1081): its address and its size, the counts in the words of the app's language ("B3:C5, 3 rows by
    /// 2 columns").</summary>
    public static string RangeAnnouncement(string address, int rows, int columns) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.RangeAnnouncement, address,
            rows == 1 ? SdkResources.RangeOneRow : string.Format(CultureInfo.CurrentCulture, SdkResources.RangeRows, rows),
            columns == 1
                ? SdkResources.RangeOneColumn
                : string.Format(CultureInfo.CurrentCulture, SdkResources.RangeColumns, columns));

    /// <summary>The status bar's sum of the numbers selected, already written in the page's culture.</summary>
    public static string Sum(string value) => string.Format(CultureInfo.CurrentCulture, SdkResources.StatusSum, value);

    /// <summary>The status bar's average of the numbers selected, already written in the page's culture.</summary>
    public static string Average(string value) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.StatusAverage, value);

    /// <summary>The status bar's count of the cells in use selected.</summary>
    public static string Count(int count) => string.Format(CultureInfo.CurrentCulture, SdkResources.StatusCount, count);

    /// <summary>What the status bar says, and the sheet announces once, when a cell is on a circular reference: the
    /// address of one cell of the cycle.</summary>
    public static string CircularReference(string address) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.StatusCircular, address);

    /// <summary>What the status bar says while Excel's add mode (Shift+F8) is on.</summary>
    public static string AddToSelection => SdkResources.AddToSelection;

    // A data table's selection checkboxes (#2432): the header's, and each row's by its place among the rows.
    public static string SelectAllRows => SdkResources.SelectAllRows;

    public static string SelectRow(int row) => string.Format(CultureInfo.CurrentCulture, SdkResources.SelectRow, row);

    // ListDetail's compact pane: going back to the list, and the wide pane with nothing chosen.
    public static string Back => SdkResources.Back;
    public static string NothingSelected => SdkResources.NothingSelected;

    // A chart's footer: the switch to its table view (the WCAG twin of every chart) and back.
    public static string ShowAsTable => SdkResources.ShowAsTable;
    public static string ShowAsChart => SdkResources.ShowAsChart;

    // FileUpload: the area's invitation, what it accepts, each file's state, and what it announces.
    public static string UploadDropHere => SdkResources.UploadDropHere;
    public static string UploadDropOneHere => SdkResources.UploadDropOneHere;
    public static string UploadChooseFiles => SdkResources.UploadChooseFiles;
    public static string UploadChooseFile => SdkResources.UploadChooseFile;

    /// <summary>What an upload area accepts: "STL, OBJ, up to 250 MB".</summary>
    public static string UploadAccepts(string formats, string size) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadAccepts, formats, size);

    /// <summary>What an upload area without formats accepts: "Any file, up to 250 MB".</summary>
    public static string UploadAcceptsAny(string size) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadAcceptsAny, size);

    // TreeView — the item that stands under a node while its children load, and the one that stands
    // there when the load failed, whose press tries again (#1530).
    public static string TreeLoading => SdkResources.TreeLoading;
    public static string TreeLoadFailed => SdkResources.TreeLoadFailed;

    /// <summary>The name a tree's rename or new-item field is read by.</summary>
    public static string TreeItemName => SdkResources.TreeItemName;

    // DataTable — the name a heading that sorts is read by, the name of a column's resize handle, and
    // the name of the header row a person reorders the columns in (#1538).

    /// <summary>A heading that sorts: "Sort by Amount".</summary>
    public static string SortByColumn(string column) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.SortByColumn, column);

    /// <summary>A column's resize handle: "Resize Amount".</summary>
    public static string ResizeColumn(string column) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.ResizeColumn, column);

    /// <summary>The header row whose columns a person reorders, as the keyboard's steps name it.</summary>
    public static string TableColumns => SdkResources.TableColumns;

    /// <summary>What a reader hears while a sortable list's item is sorted by the keyboard, in the reader's
    /// culture: the words <c>UI.Sortable</c> gives a list when the app gives none (#1564).</summary>
    public static SortAnnouncements Sorting => new(
        SdkResources.SortInstructions,
        SdkResources.SortPickedUp,
        SdkResources.SortMoved,
        SdkResources.SortMovedInto,
        SdkResources.SortRefused,
        SdkResources.SortDropped,
        SdkResources.SortDroppedInto,
        SdkResources.SortCancelled);

    /// <summary>What a reader hears while an item is carried over a zone by the keyboard, in the reader's culture: the
    /// words <c>UI.DropZone</c> gives a zone when the app gives none (#2117).</summary>
    public static ZoneAnnouncements Zones => new(
        SdkResources.ZoneInstructions,
        SdkResources.ZonePickedUp,
        SdkResources.ZoneMoved,
        SdkResources.ZoneRefused,
        SdkResources.ZoneDropped,
        SdkResources.ZoneCancelled);

    /// <summary>What a reader calls the two steps of what two fingers scale, in the reader's culture: the words
    /// <c>UI.Scalable</c> gives when the app gives none (#1663).</summary>
    public static ZoomActions Zooming => new(SdkResources.ZoomIn, SdkResources.ZoomOut);

    public static string UploadWaiting => SdkResources.UploadWaiting;

    /// <summary>How far a file got: "3.2 MB of 12 MB".</summary>
    public static string UploadSending(string sent, string size) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadSending, sent, size);

    public static string UploadPaused => SdkResources.UploadPaused;
    public static string UploadCompleted => SdkResources.UploadCompleted;
    public static string UploadCancelled => SdkResources.UploadCancelled;
    public static string UploadPause => SdkResources.UploadPause;
    public static string UploadResume => SdkResources.UploadResume;
    public static string UploadCancel => SdkResources.UploadCancel;

    /// <summary>What a file's progress bar is for: "Uploading bracket.stl".</summary>
    public static string UploadProgress(string fileName) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadProgress, fileName);

    /// <summary>What an upload area announces when a file arrived: "bracket.stl uploaded."</summary>
    public static string UploadAnnounceCompleted(string fileName) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadAnnounceCompleted, fileName);

    /// <summary>What an upload area announces when a file did not arrive, with why.</summary>
    public static string UploadAnnounceFailed(string fileName, string reason) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadAnnounceFailed, fileName, reason);

    /// <summary>
    /// Why <paramref name="policy"/> refuses a file, in the page's culture: the formats it takes, named as
    /// the area's hint names them ("Only STL, OBJ files are accepted here."), or its largest size, in the
    /// hint's unit ("The file is larger than the 250 MB accepted here."). An upload area's row says it, and
    /// the server answers a refused file with the same words, in the culture the page names to it (#2026).
    /// </summary>
    public static string UploadRefused(UploadPolicy policy, UploadRefusal refusal) =>
        refusal == UploadRefusal.Size
            ? UploadRefusedSize(UploadSize(policy.MaxSize))
            : UploadRefusedFormat(UploadFormats(policy));

    /// <summary>A format refused: "Only STL, OBJ files are accepted here."</summary>
    public static string UploadRefusedFormat(string formats) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadRefusedFormat, formats);

    /// <summary>A size refused: "The file is larger than the 250 MB accepted here."</summary>
    public static string UploadRefusedSize(string size) =>
        string.Format(CultureInfo.CurrentCulture, SdkResources.UploadRefusedSize, size);

    /// <summary>The formats a policy takes, as an upload area names them: "STL, OBJ", each once, empty for
    /// a policy that takes any file.</summary>
    internal static string UploadFormats(UploadPolicy policy)
    {
        var formats = new List<string>();
        foreach (var filter in policy.Filters)
        {
            foreach (var extension in filter.Extensions)
            {
                var format = extension.TrimStart('.').ToUpperInvariant();
                if (format.Length > 0 && !formats.Contains(format)) formats.Add(format);
            }
        }

        return string.Join(", ", formats);
    }

    /// <summary>A size as a person reads it, in the page's culture: "512 B", "3.2 MB".</summary>
    internal static string UploadSize(long bytes)
    {
        if (bytes < 1024) return bytes.ToString(CultureInfo.CurrentCulture) + " B";
        var value = bytes / 1024.0;
        var unit = "KB";
        if (value >= 1024)
        {
            value /= 1024;
            unit = "MB";
        }

        if (value >= 1024)
        {
            value /= 1024;
            unit = "GB";
        }

        return value.ToString("0.#", CultureInfo.CurrentCulture) + " " + unit;
    }
}
