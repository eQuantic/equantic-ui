namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// The questions the corpus asks .NET (#1968): the masks a field takes in Brazil and elsewhere (the CPF plain and
/// escaped, a mobile and a landline, the CEP, a date in three cultures, money in three, a plate with its case
/// conversion), every character class and escape of the language, each option alone, a password character, the
/// separators of fi-FI and de-DE, and the digits and letters outside ASCII and outside the Basic Multilingual Plane.
/// The first layer asks the provider; the second asks <c>MaskedTextBox</c>'s editing. Drafted from the measurement
/// that decided the design (<c>measure/measure.cs</c>, 71 cases on .NET 10.0.9), whose answers the corpus keeps.
/// </summary>
public static class MaskCorpusCases
{
    private const string Cpf = "000.000.000-00";
    private const string EscapedCpf = @"000\.000\.000-00";
    private const string Mobile = "(00) 00000-0000";
    private const string Land = "(99) 9999-9999";
    private const string Cep = "00000-000";
    private const string Date = "00/00/0000";
    private const string Money = "$999,999.00";
    private const string Plate = ">LL-0000";

    private static MaskProviderCase P(string name, string mask, string culture, string[] operations, MaskOptions? options = null) =>
        new(name, mask, culture, operations, options ?? MaskOptions.None);

    public static readonly MaskProviderCase[] Provider =
    [
        P("cpf typed digit by digit", Cpf, "pt-BR", ["add:1", "add:2", "add:3", "add:4", "add:5", "add:6", "add:7", "add:8", "add:9", "add:0", "add:1", "add:2"]),
        P("cpf takes its literals as typed", Cpf, "pt-BR", ["addS:123.456.789-01"]),
        P("cpf refuses a letter", Cpf, "pt-BR", ["add:a", "insertAt:0:a", "addS:12a"]),
        P("cpf set raw and formatted", Cpf, "pt-BR", ["set:12345678901", "set:123.456.789-01", "set:123", "set:123.4", "set:1234567890123", "set:"]),
        P("cpf insertAt a literal shifts right", Cpf, "pt-BR", ["set:12345678901", "removeAt:0", "insertAt:0:9", "insertAt:3:8", "insertAt:14:1"]),
        P("cpf removeAt over a literal", Cpf, "pt-BR", ["set:12345678901", "removeAt:3", "removeAt:2", "removeRange:2:5", "removeRange:3:3", "remove"]),
        P("cpf replace char and range", Cpf, "pt-BR", ["set:12345678901", "replace:3:9", "replace:0:9", "replaceR:0:6:7", "replaceS:4:55", "replaceSR:0:13:1", "replaceS:12:999"]),
        P("cpf escaped", EscapedCpf, "pt-BR", ["addS:12345678901", "set:123.456.789-01", "removeAt:3", "removeAt:2"]),
        P("mobile with prompts", Mobile, "pt-BR", ["addS:11987654321", "removeAt:5", "insertAt:1:0", "set:(11) 98765-4321", "set:119876"]),
        P("landline optional digits", Land, "pt-BR", ["add:1", "insertAt:5:2", "addS:345", "removeAt:1", "set:1 2345678", "set:12345678"]),
        P("landline completed without its optional", Land, "pt-BR", ["set:", "insertAt:5:1", "insertAt:6:2", "insertAt:7:3", "insertAt:8:4", "insertAt:10:5", "insertAt:11:6", "insertAt:12:7", "insertAt:13:8"]),
        P("cep", Cep, "pt-BR", ["addS:01310100", "removeRange:0:8", "addS:01310-100"]),
        P("date pt-BR", Date, "pt-BR", ["addS:28112026", "set:28/11/2026", "set:28-11-2026"]),
        P("date en-US", Date, "en-US", ["addS:11282026", "set:11/28/2026"]),
        P("date de-DE separator", Date, "de-DE", ["addS:28112026", "set:28.11.2026", "set:28/11/2026"]),
        P("money en-US", Money, "en-US", ["addS:12345678", "set:$123,456.78", "set:12345678"]),
        P("money pt-BR", Money, "pt-BR", ["addS:12345678", "set:R$123.456,78"]),
        P("money de-DE", Money, "de-DE", ["addS:12345678"]),
        P("plate case conversion", Plate, "pt-BR", ["add:a", "add:b", "add:1", "addS:234", "set:xyz9876", "set:XY-9876"]),
        P("lower then none", "<LL|LL>LL", "en-US", ["addS:AbCdEf"]),
        P("escapes", @"\0\L-000", "en-US", ["add:1", "addS:0L-12", "set:0L-123", "set:123"]),
        P("escaped backslash", @"00\\00", "en-US", ["addS:1234", "set:12\\34"]),
        P("optional letters and any", "?? &&& CC aa A", "en-US", ["addS:ab", "addS:x", "add: ", "addS:\u00E9", "set:ab cde fg hi j"]),
        P("signed digits", "####", "en-US", ["add:+", "add:-", "add:1", "add:a", "set:+1 -", "set:1a"]),
        P("ascii only refuses \u00E9", "LLLL", "en-US", ["add:\u00E9", "add:a", "add:\u00E7"], new MaskOptions(AsciiOnly: true)),
        P("ascii only in every class", "L?&CAa", "en-US", ["set:aB1\u00E9", "set:ab~!c1", "set:ab\u00E7d\u00E91"], new MaskOptions(AsciiOnly: true)),
        // Casing is the culture's: in tr-TR an i upper-cases to a dotted capital and an I lower-cases to a dotless i.
        P("casing in Turkish", ">LL<LL", "tr-TR", ["addS:iI", "addS:iI", "set:\u0131\u0130iI"]),
        P("letters accept \u00E9 without ascii", "LLLL", "pt-BR", ["add:\u00E9", "add:\u00E7", "add:a", "add:1"]),
        // A position is a UTF-16 unit, so a letter outside the plane is two halves, each refused. Written as pairs
        // only: JSON cannot carry a lone half through the pinned file.
        P("letters outside the basic plane", "LLLL", "en-US", ["addS:\uD801\uDC00", "insertAtS:0:\uD801\uDC28", "addS:ab", "set:\uD801\uDC28b"]),
        P("any character outside the basic plane", "&&&", "en-US", ["addS:\uD83D\uDE00", "set:a\uD83D\uDE00", "replaceS:0:\uD801\uDC00"]),
        P("a combining mark is no letter", "LLLL", "en-US", ["addS:a\u0301", "set:e\u0301", "addS:\u00E9"]),
        P("prompt as input allowed", Cep, "pt-BR", ["add:_", "add:1", "set:1_3"]),
        P("prompt as input refused", Cep, "pt-BR", ["add:_", "add:1", "set:1_3"], new MaskOptions(AllowPromptAsInput: false)),
        P("reset on prompt off", Cep, "pt-BR", ["addS:123", "replace:1:_", "set:1_3"], new MaskOptions(ResetOnPrompt: false)),
        P("reset on space on and off", Cep, "pt-BR", ["addS:123", "replace:1: ", "set:1 3"]),
        P("reset on space off", Cep, "pt-BR", ["addS:123", "replace:1: ", "set:1 3"], new MaskOptions(ResetOnSpace: false)),
        P("skip literals off", Cpf, "pt-BR", ["addS:123.456", "set:123.456", "set:123,456"], new MaskOptions(SkipLiterals: false)),
        P("include literals off", Cpf, "pt-BR", ["addS:12345"], new MaskOptions(IncludeLiterals: false)),
        P("include prompt on", Cpf, "pt-BR", ["addS:12345"], new MaskOptions(IncludePrompt: true)),
        P("another prompt char", Cpf, "pt-BR", ["addS:12345", "add: ", "set:1 3"], new MaskOptions(PromptChar: ' ')),
        P("password char", "0000-0000", "en-US", ["addS:12345", "removeAt:0", "clear"], new MaskOptions(PasswordChar: '*')),
        P("time separator", "00:00", "en-US", ["addS:1230"]),
        P("time separator fi-FI", "00:00", "fi-FI", ["addS:1230", "set:12.30", "set:12:30"]),
        P("invalid mask", "", "en-US", []),
        P("a mask with a control character", "00\t00", "en-US", []),
        P("mask with only literals", "--", "en-US", ["add:1", "set:--", "removeAt:0", "remove", "clear"]),
        P("card expiry", "00/00", "pt-BR", ["addS:1227"]),
        P("dangling escape", @"00\", "en-US", ["addS:12"]),
        P("full-width digits", Cep, "ja-JP", ["add:\uFF11", "addS:\uFF12\uFF13", "add:\u0661"]),
        P("full-width digits ascii only", Cep, "ja-JP", ["add:\uFF11", "add:1"], new MaskOptions(AsciiOnly: true)),
        P("arabic-indic digits", Date, "pt-BR", ["addS:\u0662\u0668\u0661\u0661\u0662\u0660\u0662\u0666"]),
        P("prompt refused, reset off", Cep, "pt-BR", ["add:_", "addS:12", "set:1_3"], new MaskOptions(AllowPromptAsInput: false, ResetOnPrompt: false)),
        P("verify a submitted cpf", Cpf, "pt-BR", ["set:123,456,789-01", "set:12345678901", "set:1234567890", "set:123.456.789-01"]),
        P("invariant culture cpf", Cpf, "", ["set:123.456.789-01", "set:12345678901"]),
        P("set clears what it does not reach", Cpf, "pt-BR", ["set:12345678901", "set:99"]),
        P("optional only, mid gap raw", Land, "pt-BR", ["insertAt:5:1", "addS:2345678"]),
        P("positions out of range", Cep, "pt-BR", ["insertAt:-1:1", "insertAt:9:1", "replace:9:1", "replaceR:3:9:1", "replaceR:4:2:1", "removeRange:-1:2", "removeRange:3:9", "replaceS:9:12", "replaceSR:2:1:12", "insertAtS:0:"]),
        P("a range replaced by more and by less", Cep, "pt-BR", ["set:12345678", "replaceSR:0:1:999", "replaceSR:0:4:7", "replaceSR:6:8:", "replaceR:2:7:5"]),
    ];

    private static MaskEditingCase E(string name, string mask, string culture, params MaskEditStep[] steps) => new(name, mask, culture, steps);
    private static MaskEditStep S(string op, int start, int length, string? text = null) => new(op, start, length, text);

    public static readonly MaskEditingCase[] Editing =
    [
        // The caret skips a literal: three digits leave the caret BEFORE the dot, and the fourth lands after it.
        E("cpf typed", Cpf, "pt-BR", S("type", 0, 0, "1"), S("type", 1, 0, "2"), S("type", 2, 0, "3"), S("type", 3, 0, "4"), S("type", 5, 0, "5")),
        E("cpf typed at a literal", Cpf, "pt-BR", S("setText", 0, 0, "123"), S("type", 3, 0, "4"), S("type", 4, 0, "x")),
        E("cpf backspace over a literal, nothing after", Cpf, "pt-BR", S("setText", 0, 0, "1234"), S("back", 5, 0), S("back", 4, 0), S("back", 3, 0)),
        E("cpf backspace over a literal, digits after", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("back", 4, 0), S("back", 3, 0), S("back", 0, 0)),
        E("cpf backspace a selection", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("back", 2, 6), S("back", 3, 1)),
        E("cpf delete at a literal", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("delete", 3, 0), S("delete", 14, 0), S("delete", 0, 0)),
        E("cpf delete a selection across literals", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("delete", 2, 6)),
        E("cpf delete where nothing follows", Cpf, "pt-BR", S("setText", 0, 0, "123"), S("delete", 3, 0), S("delete", 5, 0)),
        E("cpf type over a selection", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("type", 2, 6, "9")),
        E("cpf paste formatted", Cpf, "pt-BR", S("paste", 0, 0, "123.456.789-01")),
        E("cpf paste raw", Cpf, "pt-BR", S("paste", 0, 0, "12345678901")),
        E("cpf paste with stray characters", Cpf, "pt-BR", S("paste", 0, 0, "123 456 789/01")),
        E("cpf paste too long", Cpf, "pt-BR", S("paste", 0, 0, "1234567890199")),
        E("cpf paste in the middle", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("paste", 4, 0, "99")),
        E("cpf paste over a selection", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("paste", 0, 7, "99")),
        E("cpf paste empty", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("paste", 0, 3, "")),
        E("cpf escaped typed and pasted", EscapedCpf, "pt-BR", S("type", 0, 0, "1"), S("type", 1, 0, "2"), S("type", 2, 0, "3"), S("type", 3, 0, "4"), S("paste", 0, 14, "123.456.789-01")),
        E("mobile typed and pasted", Mobile, "pt-BR", S("type", 0, 0, "1"), S("type", 2, 0, "1"), S("type", 3, 0, "9"), S("paste", 0, 15, "(11) 98765-4321"), S("paste", 0, 15, "+55 11 98765-4321")),
        E("landline optional", Land, "pt-BR", S("setText", 0, 0, "1 2345678"), S("back", 2, 0), S("setText", 0, 0, "12345678")),
        E("date pt-BR typed", Date, "pt-BR", S("type", 0, 0, "2"), S("type", 1, 0, "8"), S("type", 2, 0, "1"), S("type", 4, 0, "1"), S("type", 5, 0, "2")),
        E("date pt-BR typed separator", Date, "pt-BR", S("type", 0, 0, "2"), S("type", 1, 0, "8"), S("type", 2, 0, "/"), S("type", 3, 0, "1")),
        E("date de-DE typed separator", Date, "de-DE", S("type", 0, 0, "2"), S("type", 1, 0, "8"), S("type", 2, 0, "."), S("type", 3, 0, "1"), S("type", 4, 0, "/")),
        E("plate typed", Plate, "pt-BR", S("type", 0, 0, "a"), S("type", 1, 0, "b"), S("type", 2, 0, "1"), S("paste", 0, 7, "xy9876")),
        E("money pt-BR typed", Money, "pt-BR", S("type", 0, 0, "1"), S("type", 3, 0, "2"), S("paste", 0, 0, "123456,78")),
        E("setText formatted and raw", Cpf, "pt-BR", S("setText", 0, 0, "123.456.789-01"), S("setText", 0, 0, "12345678901"), S("setText", 0, 0, "")),
        E("overwrite over digits and a literal", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("overtype", 0, 0, "9"), S("overtype", 3, 0, "8"), S("overtype", 13, 0, "7"), S("overtype", 14, 0, "6")),
        E("overwrite into empty positions", Date, "pt-BR", S("setText", 0, 0, "28"), S("overtype", 1, 0, "9"), S("overtype", 2, 0, "1"), S("overtype", 4, 0, "1")),
        E("overwrite with a selection", Cpf, "pt-BR", S("setText", 0, 0, "12345678901"), S("overtype", 2, 6, "9")),
        E("full field refuses", Cep, "pt-BR", S("setText", 0, 0, "12345678"), S("type", 9, 0, "9"), S("type", 0, 0, "9")),
    ];
}
