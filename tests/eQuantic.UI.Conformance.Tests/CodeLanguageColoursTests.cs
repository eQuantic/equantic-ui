using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What the languages written with braces colour (#3087), read under .NET and by the twin in the bundle the Server serves.
/// Each case is a few lines of a language and what its tokens say of them, one line for each: the kind, and the text it
/// covers. Operators, punctuation and plain names are left out of what is written here, and compared all the same.
/// </summary>
public class CodeLanguageColoursTests
{
    /// <summary>A few lines of a language, and the tokens they hold, line by line.</summary>
    public sealed record Sample(string Language, string Says, string[] Lines, string[] Tokens)
    {
        public override string ToString() => $"{Language}: {Says}";
    }

    private static readonly Sample[] Samples =
    [
        new("java", "annotations, types and calls",
            ["@Override public String name(int n) { return null; }", "public @interface Kept { }"],
            ["Attribute @Override | Keyword public | Type String | Function name | Type int | Keyword return | Constant null",
             "Keyword public | Keyword @interface | Type Kept"]),
        new("java", "a text block goes on over its lines, and a backslash escapes its quotes",
            ["var s = \"\"\"", "  a \"quoted\" \\\"\"\" word", "  \"\"\"; return 1_000L;"],
            ["Type var | String \"\"\"", "String   a \"quoted\" \\\"\"\" word", "String   \"\"\" | Keyword return | Number 1_000L"]),
        new("java", "a block comment ends at its first close",
            ["/* a /* b */ int c;"],
            ["Comment /* a /* b */ | Type int"]),

        new("kotlin", "a comment inside a comment needs its own close",
            ["/* a /* b */ still", "/* c */ */ val x = true"],
            ["Comment /* a /* b */ still", "Comment /* c */ */ | Keyword val | Constant true"]),
        new("kotlin", "a raw string ends at the last quotes of a run, over the lines it takes",
            ["val s = \"\"\"a \\", "b\"\"\"\" + 1", "val `is` = 'c'"],
            ["Keyword val | String \"\"\"a \\", "String b\"\"\"\" | Number 1", "Keyword val | String 'c'"]),
        new("kotlin", "an empty raw string, and one of quotes on a line",
            ["f(\"\"\"\"\"\", \"\"\"x\"\"\")"],
            ["Function f | String \"\"\"\"\"\" | String \"\"\"x\"\"\""]),

        new("kotlin", "a soft word is a name where no other word follows it",
            ["data class A(val data: Int)", "data.open(value = value)"],
            ["Keyword data | Keyword class | Function A | Keyword val | Type Int", "Function open"]),
        new("java", "a soft word is a name where no other word follows it",
            ["public sealed interface S permits A { }", "when(file.open()); record.to = 1;"],
            ["Keyword public | Keyword sealed | Keyword interface | Type S | Keyword permits | Type A",
             "Function when | Function open | Number 1"]),

        new("go", "a string between backticks takes any number of lines, and nothing escapes one",
            ["func main() { s := `a \\", "b\\` ; x := nil }"],
            ["Keyword func | Function main | String `a \\", "String b\\` | Constant nil"]),
        new("go", "a rune, a number and a type",
            ["var r rune = '\\'' ; return 0x1F"],
            ["Keyword var | Type rune | String '\\'' | Keyword return | Number 0x1F"]),

        new("rust", "a raw string closes with as many hashes as opened it, over the lines it takes",
            ["let a = r#\"x \"y\" z\"#; let b = r\"\\\";", "let c = br##\"one \"# two", "three\"##; let d = 1;"],
            ["Keyword let | String r#\"x \"y\" z\"# | Keyword let | String r\"\\\"",
             "Keyword let | String br##\"one \"# two", "String three\"## | Keyword let | Number 1"]),
        new("rust", "a plain string goes on over its lines, and an escaped quote does not end it",
            ["let a = \"one \\", "two \\\" three\"; let b = b'x';"],
            ["Keyword let | String \"one \\", "String two \\\" three\" | Keyword let | String b'x'"]),
        new("rust", "a lifetime is no character",
            ["fn f<'a>(x: &'a str) -> char { '\\'' }", "let c = 'a'; let d: &'static str;"],
            ["Keyword fn | Type 'a | Type 'a | Type str | Type char | String '\\''",
             "Keyword let | String 'a' | Keyword let | Type 'static | Type str"]),
        new("rust", "attributes, macros and raw names",
            ["#[cfg(feature = \"a]b\")] fn f() {}", "#![no_std]", "println!(\"{}\", r#type); a != (b)"],
            ["Attribute #[cfg(feature = \"a]b\")] | Keyword fn | Function f", "Attribute #![no_std]",
             "Function println | String \"{}\""]),
        new("typescript", "a slash that opens no regular expression, and none after it on its line does",
            ["x = /[a(; y = /b/", "y = /b/"],
            ["Function a", "String /b/"]),
        new("rust", "an attribute that goes on over lines is no attribute, and none after it on its line is",
            ["#[cfg( #[x] a", "#[test] fn f() {}"],
            ["Function cfg", "Attribute #[test] | Keyword fn | Function f"]),
        new("php", "an attribute that goes on over lines is no attribute, and none after it on its line is",
            ["$a = 1; #[Route( #[X] $b", "#[X] $c = 2;"],
            ["Number 1 | Function Route | Type X", "Attribute #[X] | Number 2"]),
        new("php", "what closes nowhere on a line is looked for once, however many tags the line has",
            ["<?= #[ ?><?= #[X] ?>", "<?= \"{$\" ?><?= \"{$a[\"b\"]}\" ?>", "<?= \"{$a[\"b\"]}\" ?>"],
            ["Attribute <?= | Attribute ?><?= | Type X | Attribute ?>",
             "Attribute <?= | String \"{$\" | Attribute ?><?= | String \" | String \"b\" | String \" | Attribute ?>",
             "Attribute <?= | String \" | String \"b\" | String \" | Attribute ?>"]),
        new("rust", "comments inside comments, three deep",
            ["/* 1 /* 2 /* 3", "*/ */ x", "*/ let"],
            ["Comment /* 1 /* 2 /* 3", "Comment */ */ x", "Comment */ | Keyword let"]),

        new("c", "a directive is a word at the head of its line, and a header is a string",
            ["#include <stdio.h>", "  #  define MAX 10", "#include \"a.h\"", "int a = b < c; int d = e > f;"],
            ["Keyword #include | String <stdio.h>", "Keyword #  define | Type MAX | Number 10", "Keyword #include | String \"a.h\"",
             "Type int | Type int"]),
        new("c", "the prefixes and the separators of its literals",
            ["wchar_t *s = L\"a\" u8\"b\"; char c = L'x'; long n = 1'000'000L;", "u8 = U + u;"],
            ["Type wchar_t | String L\"a\" | String u8\"b\" | Type char | String L'x' | Type long | Number 1'000'000L", "Type U"]),
        new("c", "a number beside a character",
            ["f(1,'a')"],
            ["Function f | Number 1 | String 'a'"]),
        new("c++", "a raw string closes with its own delimiter, over the lines it takes",
            ["auto q = R\"sql(select \")\" from", "t )sq\" )sql\"; auto r = u8R\"(x)\"; return 1;"],
            ["Keyword auto | String R\"sql(select \")\" from",
             "String t )sq\" )sql\" | Keyword auto | String u8R\"(x)\" | Keyword return | Number 1"]),
        new("c++", "attributes and the words it adds to C",
            ["[[nodiscard]] constexpr auto f() noexcept;", "a[b[0]] = nullptr;"],
            ["Attribute [[nodiscard]] | Keyword constexpr | Keyword auto | Function f | Keyword noexcept",
             "Number 0 | Constant nullptr"]),

        new("swift", "a string between hashes, where an escape takes them too",
            ["let a = #\"x \"y\" \\\" z\"#; let b = #\"\\#\"#\"#"],
            ["Keyword let | String #\"x \"y\" \\\" z\"# | Keyword let | String #\"\\#\"#\"#"]),
        new("swift", "three quotes go on over lines, and one does not",
            ["let a = \"\"\"", "b \"c\" \"\" \\\"\"\"", "\"\"\"; let d = \"open", "let e = 1"],
            ["Keyword let | String \"\"\"", "String b \"c\" \"\" \\\"\"\"", "String \"\"\" | Keyword let | String \"open", "Keyword let | Number 1"]),
        new("swift", "hashes and three quotes together, over lines",
            ["let a = ##\"\"\"", "\"\"\" \"\"\"#", "\"\"\"## + nil"],
            ["Keyword let | String ##\"\"\"", "String \"\"\" \"\"\"#", "String \"\"\"## | Constant nil"]),
        new("swift", "attributes, directives and names between backticks",
            ["@MainActor func `default`() {", "#if DEBUG", "/* a /* b */ c */ self"],
            ["Attribute @MainActor | Keyword func | Function `default`", "Keyword #if | Type DEBUG", "Comment /* a /* b */ c */ | Keyword self"]),

        new("php", "a page's markup, and the code between its tags",
            ["<p class=\"a\"><?= $name ?></p>", "<?php if ($a): ?>", "<b>x</b>", "<?php endif; // done ?> <i>"],
            ["Keyword p | Property class | String \"a\" | Attribute <?= | Attribute ?> | Keyword p",
             "Attribute <?php | Keyword if | Attribute ?>", "Keyword b | Keyword b",
             "Attribute <?php | Keyword endif | Comment // done  | Attribute ?> | Keyword i"]),
        new("php", "a snippet with no tag is code",
            ["$user = new User(name: 'a'); # why", "#[Route('/x')] function f(): ?string { return TRUE; }"],
            ["Keyword new | Function User | String 'a' | Comment # why",
             "Attribute #[Route('/x')] | Keyword function | Function f | Type string | Keyword return | Constant TRUE"]),
        new("php", "a here-document runs to its own word",
            ["$a = <<<SQL", "select 'it", "  SQLite ?> x", "  SQL; $b = 1;", "$c = <<<'EOT'", "EOT;"],
            ["String <<<SQL", "String select 'it", "String   SQLite ?> x", "String   SQL | Number 1", "String <<<'EOT'", "String EOT"]),
        new("php", "a string goes on over its lines, and a closing tag in it is text",
            ["$a = 'one ?>", "two' . 1 << 2;"],
            ["String 'one ?>", "String two' | Number 1 | Number 2"]),
        new("php", "a comment of the page goes on over its lines",
            ["<!-- a", "<?php echo 1 ?> b", "c --> <br>"],
            ["Comment <!-- a", "Attribute <?php | Keyword echo | Number 1 | Attribute ?> | Comment  b", "Comment c --> | Keyword br"]),

        new("php", "a here-document inside a comment of the page gives the comment back",
            ["<!-- <?php $a = <<<X", "X; ?> b", "--><p>"],
            ["Comment <!--  | Attribute <?php | String <<<X", "String X | Attribute ?> | Comment  b", "Comment --> | Keyword p"]),
        new("php", "a member called like a word of the language",
            ["$a->list($a->class); list($b) = $c;"],
            ["Function list | Keyword list"]),

        new("swift", "a string in an expression of a string is its own, over lines too",
            ["let a = \"\\(names.joined(separator: \", \"))\"; f()", "let b = \"\"\"", "\\(x[\"a\"]) \"\"\"; g()", "let c = \"\\(d", "let e = 1"],
            ["Keyword let | String \" | Function joined | String \", \" | String \" | Function f",
             "Keyword let | String \"\"\"",
             "String \"a\" | String  \"\"\" | Function g",
             "Keyword let | String \"",
             "Keyword let | Number 1"]),
        new("swift", "a quote between hashes is one string, and what follows it is code",
            ["let q = #\"\"\"#", "let r = 1"],
            ["Keyword let | String #\"\"\"#", "Keyword let | Number 1"]),
        new("swift", "a member called like a word, and an initializer",
            ["defaults.set(1); super.init(); get { x }"],
            ["Function set | Number 1 | Keyword super | Keyword init | Keyword get"]),
        new("kotlin", "a string in an expression of a string is its own",
            ["val a = \"${names.joinToString(\", \") { \"<${it.name}>\" }}\"; f()", "val b = \"\"\"${m[\"\"\"k\"\"\"]} \"\"\"; val c = \"\\${\"; g()"],
            ["Keyword val | String \" | Function joinToString | String \", \" | String \"< | String >\" | String \" | Function f",
             "Keyword val | String \"\"\" | String \"\"\"k\"\"\" | String  \"\"\" | Keyword val | String \"\\${\" | Function g"]),
        new("kotlin", "a soft word before an operator, and a member called like a word, are names",
            ["if (value is String || data in seen) cache.get(value)", "for (i in 0..get(data as Int)) value class B(val n: Int)"],
            ["Keyword if | Keyword is | Type String | Keyword in | Function get",
             "Keyword for | Keyword in | Number 0 | Keyword get | Keyword as | Type Int | Keyword value | Keyword class | Function B | Keyword val | Type Int"]),
        new("java", "a soft word before an operator is a name",
            ["if (record instanceof Item) return;"],
            ["Keyword if | Keyword instanceof | Type Item | Keyword return"]),
        new("php", "a string in an expression of a string is its own",
            ["$a = \"<b>{$row[\"name\"]}</b>\"; $b = '{$row'; f();"],
            ["String \"<b> | String \"name\" | String </b>\" | String '{$row' | Function f"]),
        new("typescript", "a template in an expression of a template is its own",
            ["const a = `x ${b ? `y ${c['`']}` : ''} z`; map.delete(a);"],
            ["Keyword const | String `x  | String `y  | String '`' | String ` | String '' | String  z` | Function delete"]),
        new("typescript", "a template whose expression holds a quote in a regular expression or a comment still ends",
            ["const a = `x=\"${v.replace(/\"/g, '&quot;')}\"`; f();", "const b = `x ${v /* it's */} y`;", "const c = 1;"],
            ["Keyword const | String `x=\" | Function replace | String /\"/g | String '&quot;' | String \"` | Function f",
             "Keyword const | String `x  | Comment /* it's */ | String  y`",
             "Keyword const | Number 1"]),
        new("typescript", "what follows a template that holds another over lines is code",
            ["const a = `<ul>${b.map(i => `", "<li>${i}</li>`).join('')}", "</ul>`; const c = 1;"],
            ["Keyword const | String `<ul> | Function map | String `",
             "String <li> | String </li>` | Function join | String ''",
             "String </ul>` | Keyword const | Number 1"]),
        new("kotlin", "a string whose expression goes on over lines ends where its quotes do",
            ["val a = \"\"\"x ${b.map {", "\"it\" }} y\"\"\"; f()", "val c = 1"],
            ["Keyword val | String \"\"\"x ", "String \"it\" | String  y\"\"\" | Function f", "Keyword val | Number 1"]),
        new("c", "a string goes on after a backslash that ends its line, and no other does",
            ["char *s = \"one \\", "two\"; int x = 'a;", "int y = 1;"],
            ["Type char | String \"one \\", "String two\" | Type int | String 'a;", "Type int | Number 1"]),
        new("c", "a header is a string after its directive alone",
            ["#import <a.h>", "#if a <b", "#define A <b"],
            ["Keyword #import | String <a.h>", "Keyword #if", "Keyword #define | Type A"]),

        new("csharp", "a list that starts a line is no attribute, and one that names its target is",
            ["[new Row(1), rows[0]];", "[.. rows]", "[return: NotNull]"],
            ["Keyword new | Function Row | Number 1 | Number 0", "", "Attribute [return: NotNull]"]),
        new("typescript", "a quote in a template that goes on over lines is text",
            ["const a = `<div", "  class=\"card\"> \\` 'x", "</div>`; return 1;"],
            ["Keyword const | String `<div", "String   class=\"card\"> \\` 'x", "String </div>` | Keyword return | Number 1"]),
        new("csharp", "an attribute whose string holds a bracket is one attribute",
            ["[Page(\"/a]b\")] public int X;", "/* a /* b */ var s = $\"\"\"x\"\"\";"],
            ["Attribute [Page(\"/a]b\")] | Keyword public | Type int | Type X", "Comment /* a /* b */ | Type var | String $\"\"\"x\"\"\""]),
        new("typescript", "two divisions are no regular expression, and one after them is",
            ["f(total! / (a / b)); c.replace(/[(]/g, d);", "/ (a + b) / 2;", "x = range.from / a / b; y = !/a/.test(b);", "if(a)!/[(]/.test(b);"],
            ["Function f | Function replace | String /[(]/g", "Number 2", "Keyword from | String /a/ | Function test", "Keyword if | String /[(]/ | Function test"]),
        new("csharp", "what a region is called is a text",
            ["#region 1) Setup, and what isn't", "  # endregion (one", "int region = a;"],
            ["String 1) Setup, and what isn't", "String (one", "Type int"]),
        new("c", "what an error of the preprocessor says is a text",
            ["#error Not (yet", "#define error (a", "#error Not \\", "(yet) \"/*\" /* a", "(b */ int c;"],
            ["Keyword #error | String Not (yet", "Keyword #define | Function error", "Keyword #error | String Not \\",
                "String (yet) \"/*\"  | Comment /* a", "Comment (b */ | Type int"]),

        new("css", "selectors, properties and values",
            ["a:hover, .card > #menu::before { color: red; --gap: 1.5rem }",
             ".x { background: url(data:image/png;base64,AA==) no-repeat; width: calc(100% - var(--gap)) }"],
            ["Keyword a | Function :hover | Type .card | Constant #menu | Function ::before | Property color | Constant red | Property --gap | Number 1.5rem",
             "Type .x | Property background | Function url | String data:image/png;base64,AA== | Constant no-repeat | Property width | Function calc | Number 100% | Function var | Property --gap"]),
        new("css", "a declaration over lines, and rules in rules",
            [".a {",
             "  font-family: \"Fira Code\",",
             "    monospace;",
             "  &:hover { color: #fff !important; }",
             "  a:hover,",
             "  b { margin: 0 -1px }",
             "}"],
            ["Type .a",
             "Property font-family | String \"Fira Code\"",
             "Constant monospace",
             "Function :hover | Property color | Number #fff | Keyword !important",
             "Keyword a | Function :hover",
             "Keyword b | Property margin | Number 0 | Number -1px",
             ""]),
        new("css", "a rule of the language, and a comment over lines",
            ["@media (min-width: 40em) and (hover: hover) {", "  /* a: b;", "     c */ p { color: blue }", "}", "@import url(\"a.css\");"],
            ["Keyword @media | Property min-width | Number 40em | Keyword and | Property hover",
             "Comment /* a: b;",
             "Comment      c */ | Keyword p | Property color | Constant blue",
             "",
             "Keyword @import | Function url | String \"a.css\""]),
        new("css", "an attribute selector and a percentage",
            ["input[type=\"text\"]:not(.b) { inset: 50% }", "from { opacity: 0 } 50% { opacity: .5 }"],
            ["Keyword input | Property type | String \"text\" | Function :not | Type .b | Property inset | Number 50%",
             "Keyword from | Property opacity | Number 0 | Number 50% | Property opacity | Number .5"]),
        new("html", "a page, its style and its script",
            ["<!DOCTYPE html>",
             "<style>",
             "  p { color: red }",
             "</style>",
             "<script type=\"module\">",
             "  const a = `</p>`; // x",
             "</script><p class=big disabled>Tom &amp; \"Jerry\"</p>"],
            ["Keyword DOCTYPE | Property html",
             "Keyword style",
             "Keyword p | Property color | Constant red",
             "Keyword style",
             "Keyword script | Property type | String \"module\"",
             "Keyword const | String `</p>` | Comment // x",
             "Keyword script | Keyword p | Property class | String big | Property disabled | Constant &amp; | Keyword p"]),
        new("html", "data and a template in a script",
            ["<script type=\"application/json\">{\"a\": true}</script>",
             "<script type=\"text/x-template\"><b>{a}</b></script>",
             "<script src=\"a.js\"></script>"],
            ["Keyword script | Property type | String \"application/json\" | Property \"a\" | Constant true | Keyword script",
             "Keyword script | Property type | String \"text/x-template\" | Keyword script",
             "Keyword script | Property src | String \"a.js\" | Keyword script"]),
        new("html", "a tag and a comment over lines",
            ["<a", "  href=\"x", "  y\">z</a> <!-- a", "  b --> c"],
            ["Keyword a", "Property href | String \"x", "String   y\" | Keyword a | Comment <!-- a", "Comment   b -->"]),
        new("html", "a script closed inside a comment of its own",
            ["<script>/* a", "</script> <b>x</b>"],
            ["Keyword script | Comment /* a", "Keyword script | Keyword b | Keyword b"]),
        new("xml", "an element, a section and an instruction",
            ["<?xml version=\"1.0\"?>", "<a b=\"c\"><![CDATA[ <d> ", "x ]]></a>"],
            ["Keyword xml | Property version | String \"1.0\"",
             "Keyword a | Property b | String \"c\" | String  <d> ",
             "String x ]]> | Keyword a"]),
        new("markdown", "headings, emphasis and code",
            ["# One *two*", "Some **strong** and *soft* and `code **x**` text_with_under _it_", "***both*** a * b * c \\*no\\*"],
            ["Heading # One *two*", "Strong **strong** | Emphasis *soft* | String `code **x**` | Emphasis _it_", "Strong ***both***"]),
        new("markdown", "lists, a quote and a rule",
            ["- [ ] a", "  - [x] b", "3. c", "> - d **e**", "---", "Title", "==="],
            ["Keyword - | Constant [ ]", "Keyword - | Constant [x]", "Keyword 3.", "Keyword - | Strong **e**", "", "", ""]),
        new("markdown", "links, addresses and tags",
            ["[a](b \"c\") ![i][r] <https://x.y> https://z.w/q?a=1 <b class=\"k\">t</b>", "[r]: https://a.b", "a [x] b"],
            ["Function a | String b \"c\" | Function i | String r | String <https://x.y> | String https://z.w/q?a=1 | Keyword b | Property class | String \"k\" | Keyword b",
             "Function r | String https://a.b",
             ""]),
        new("markdown", "a fence in the language it names",
            ["```csharp title=\"a\"", "var a = \"x\"; /* open", "still", "```", "back `to` text"],
            ["Attribute csharp title=\"a\"", "Type var | String \"x\" | Comment /* open", "Comment still", "", "String `to`"]),
        new("markdown", "a fence of four marks, and one of tildes",
            ["````md", "```js", "let a = 1", "```", "````", "~~~ {.python}", "def f(): pass", "~~~"],
            ["Attribute md",
             "Attribute js",
             "Keyword let | Number 1",
             "",
             "",
             "Attribute {.python}",
             "Keyword def | Function f | Keyword pass",
             ""]),
        new("markdown", "front matter, a table and a comment",
            ["---", "title: x", "---", "| a | b |", "|---|:-:|", "<!-- a", "b --> **c**"],
            ["", "", "", "", "", "Comment <!-- a", "Comment b --> | Strong **c**"]),
        new("php", "a script and a style with code in them",
            ["<script>",
             "  const a = \"<?= $id ?>\"; let b;",
             "  /* <?php echo 1; // x ?> */ let c;",
             "</script>",
             "<style>p { color: <?= $c ?>; }</style>"],
            ["Keyword script",
             "Keyword const | String \" | Attribute <?= | Attribute ?> | String \" | Keyword let",
             "Comment /*  | Attribute <?php | Keyword echo | Number 1 | Comment // x  | Attribute ?> | Comment  */ | Keyword let",
             "Keyword script",
             "Keyword style | Keyword p | Property color | Attribute <?= | Attribute ?> | Keyword style"]),
        new("php", "an attribute with code in it",
            ["<p class=\"a <?= $b ?> c\" id=x>t</p>", "<?php if ($x) { ?>", "<b>y</b>", "<?php } ?>"],
            ["Keyword p | Property class | String \"a  | Attribute <?= | Attribute ?> | String  c\" | Property id | String x | Keyword p",
             "Attribute <?php | Keyword if | Attribute ?>",
             "Keyword b | Keyword b",
             "Attribute <?php | Attribute ?>"]),
        new("csharp", "expressions in strings",
            ["var a = $\"x {b + \"c\"} {d:N2} {{e}} {f(g ? 1 : 2)} {(h ? 1 : 2):X}\";",
             "var i = $@\"a {j} \"\"k\"\"",
             "{l} {{ m\";",
             "var n = $$\"\"\"a {b} {{c}} {{{d}}}\"\"\";",
             "var o = $\"\"\"",
             "  {p.Q(\"r\")} s",
             "  \"\"\";"],
            ["Type var | String $\"x  | String \"c\" | String   | String :N2 | String  {{e}}  | Function f | Number 1 | Number 2 | String   | Number 1 | Number 2 | String :X | String \"",
             "Type var | String $@\"a  | String  \"\"k\"\"",
             "String  {{ m\"",
             "Type var | String $$\"\"\"a {b}  | String  { | String }\"\"\"",
             "Type var | String $\"\"\"",
             "String    | Function Q | String \"r\" | String  s",
             "String   \"\"\""]),
        new("csharp", "an expression that closes nowhere",
            ["var a = $\"x {b", "var c = 1;", "var d = $\"{", "e}\"; f();"],
            ["Type var | String $\"x ", "Type var | Number 1", "Type var | String $\"", "String \"; f();"]),
        new("typescript", "a template over lines",
            ["const a = `<ul>${b.map(i => {", "  return `<li>${i /* } */}</li>`; // `", "}).join(\"`\")} x`; let c = 1;"],
            ["Keyword const | String `<ul> | Function map",
             "Keyword return | String `<li> | Comment /* } */ | String </li>` | Comment // `",
             "Function join | String \"`\" | String  x` | Keyword let | Number 1"]),
        new("typescript", "a template whose expression holds a quote",
            ["const a = `x=\"${v.replace(/\"/g, '&quot;')}\"`; f();"],
            ["Keyword const | String `x=\" | Function replace | String /\"/g | String '&quot;' | String \"` | Function f"]),
        new("swift", "expressions",
            ["let a = \"\\(names.joined(separator: \", \")) b\"; f()", "let b = #\"\\(no) \\#(yes(1)) c\"#", "let c = \"\\(d", "let e = 1"],
            ["Keyword let | String \" | Function joined | String \", \" | String  b\" | Function f",
             "Keyword let | String #\"\\(no)  | Function yes | Number 1 | String  c\"#",
             "Keyword let | String \"",
             "Keyword let | Number 1"]),
        new("kotlin", "expressions",
            ["val a = \"${names.joinToString(\", \") { \"<${it.name}>\" }} b\"; f()",
             "val b = \"\"\"x ${c.map {",
             "  \"it\" }} y\"\"\"; g()"],
            ["Keyword val | String \" | Function joinToString | String \", \" | String \"< | String >\" | String  b\" | Function f",
             "Keyword val | String \"\"\"x ",
             "String \"it\" | String  y\"\"\" | Function g"]),
        new("php", "expressions",
            ["$a = \"<b>{$row[\"name\"]}</b> $x\"; f();", "$b = <<<A", "x {$y->z(\"w\")} \\{$no}", "A;", "$c = <<<'B'", "{$plain}", "B;"],
            ["String \"<b> | String \"name\" | String </b> $x\" | Function f",
             "String <<<A",
             "String x  | Function z | String \"w\" | String  \\{$no}",
             "String A",
             "String <<<'B'",
             "String {$plain}",
             "String B"]),

        new("html", "what closes a script, in any case, and what does not",
            ["<SCRIPT>let a = '</scripted>'; /* b </Script>", "<script>/* c</script> <script>let d</script> <script src=\"d.js\"/> let e"],
            ["Keyword SCRIPT | Keyword let | String '</scripted>' | Comment /* b  | Keyword Script",
             "Keyword script | Comment /* c | Keyword script | Keyword script | Keyword let | Keyword script | Keyword script | Property src | String \"d.js\""]),
        new("markdown", "a fence closes with its own mark, and a rule later in the text opens no front matter",
            ["```js", "~~~", "let a", "```", "a", "---", "b **c**"],
            ["Attribute js", "", "Keyword let", "", "", "", "Strong **c**"]),
    ];

    public static TheoryData<Sample> Cases()
    {
        var cases = new TheoryData<Sample>();
        foreach (var sample in Samples) cases.Add(sample);
        return cases;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ALanguage_ColoursWhatItsOwnGrammarSays(Sample sample)
    {
        var lines = OnDotNet(sample);
        var told = lines.Zip(sample.Lines, (tokens, line) => string.Join(" | ",
            tokens.Where(token => Tells((CodeTokenKind)token[2]))
                .Select(token => $"{(CodeTokenKind)token[2]} {line.Substring(token[0], token[1])}")));

        told.Should().Equal(sample.Tokens);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryTokenOfALine_FollowsTheOneBefore_AndStaysInTheLine(Sample sample)
    {
        foreach (var (tokens, line) in OnDotNet(sample).Zip(sample.Lines))
        {
            var at = 0;
            foreach (var token in tokens)
            {
                token[0].Should().BeGreaterThanOrEqualTo(at);
                token[1].Should().BePositive();
                at = token[0] + token[1];
            }
            at.Should().BeLessThanOrEqualTo(line.Length);
        }
    }

    [SkippableFact]
    public void TheTokens_AreTheSameInTheBrowser()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var program = $$"""
            import { CodeDocument, CodeHighlighter, CodeLanguages } from '{{runtime}}';
            const samples = {{JsonSerializer.Serialize(Samples)}};
            for (const sample of samples) {
              const highlighter = new CodeHighlighter(CodeLanguages.for(sample.Language));
              const document = CodeDocument.fromText(sample.Lines.join('\n'));
              const lines = sample.Lines.map((_, line) => highlighter.tokensFor(document, line).map((t) => [t.start, t.length, t.kind]));
              console.log('=' + JSON.stringify(lines));
            }
            """;
        var web = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n').Where(line => line.StartsWith('=')).ToList();

        web.Should().HaveCount(Samples.Length);
        for (var i = 0; i < Samples.Length; i++)
        {
            var twin = JsonSerializer.Deserialize<JsonElement[][][]>(web[i][1..])!
                .Select(line => string.Join(" ", line.Select(token => $"{token[0]}+{token[1]}:{token[2].ToString().ToLowerInvariant()}")));
            var here = OnDotNet(Samples[i])
                .Select(line => string.Join(" ", line.Select(token => $"{token[0]}+{token[1]}:{((CodeTokenKind)token[2]).ToString().ToLowerInvariant()}")));
            twin.Should().Equal(here, Samples[i].ToString());
        }
    }

    private static bool Tells(CodeTokenKind kind) =>
        kind is not (CodeTokenKind.Operator or CodeTokenKind.Punctuation or CodeTokenKind.Plain);

    /// <summary>The start, the length and the kind of each token, line by line.</summary>
    private static int[][][] OnDotNet(Sample sample)
    {
        var highlighter = new CodeHighlighter(CodeLanguages.For(sample.Language));
        var document = CodeDocument.FromText(string.Join("\n", sample.Lines));
        return [.. sample.Lines.Select((_, line) =>
            highlighter.TokensFor(document, line).Select(token => new[] { token.Start, token.Length, (int)token.Kind }).ToArray())];
    }
}
