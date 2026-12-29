using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What a line of code is drawn with, gathered from its start and put in its row: ONE text, whose runs say only the
/// colour that is theirs, with the weight and the slant of a heading or of emphasised text, and between two of them what stands on cells of its own, a wide letter's box or a folded header's
/// marker.
/// <para>
/// <em>How does Flutter solve it?</em> A paragraph of many colours is one <c>RichText</c>, whose spans carry what differs
/// from the text around them. A text for each token said its size, its face and its whole style again for each word, in
/// every row of a page of code (#3157).
/// </para>
/// <para>
/// A paragraph is also what the letters of Hebrew and Arabic are ordered in, and the columns of a line are counted from its
/// left whatever it says, so a stretch that reads right to left is a text of its own.
/// </para>
/// </summary>
internal sealed class CodeLineText
{
    private readonly Row _row;
    private readonly ColorToken _ink;
    private readonly TypeStyle _style;
    private List<TextRun> _runs = [];
    private string _text = "";
    private string _run = "";
    private ColorToken _color;
    private TypeStyle _drawn;

    public CodeLineText(Row row, ColorToken ink, TypeStyle style)
    {
        _row = row;
        _ink = ink;
        _style = style;
        _color = ink;
        _drawn = style;
    }

    /// <summary>Writes <paramref name="text"/> after what is there, in <paramref name="color"/> and <paramref name="style"/>,
    /// the code's own or one as wide that is bold or slanted. A space shows neither, so it goes with what is beside it, and two
    /// words of one colour and one style are one run. A stretch that can turn the order of a
    /// paragraph is a text by itself, whose order stays inside it: two strings of Hebrew in one text are read right to left
    /// with the comma between them, so the second was drawn before the first, away from its columns.</summary>
    public void Write(string text, ColorToken color, TypeStyle style)
    {
        if (text.Length == 0) return;
        if (TurnsTheOrder(text))
        {
            Place(TextOf(text, color, style));
            return;
        }
        if (string.IsNullOrWhiteSpace(_run)) Take(color, style);
        else if ((color != _color || style != _drawn) && !string.IsNullOrWhiteSpace(text))
        {
            EndRun();
            Take(color, style);
        }
        _run += text;
    }

    /// <summary>Puts <paramref name="part"/> after what is there, on cells of its own.</summary>
    public void Place(VisualNode part)
    {
        End();
        _row.Add(part);
    }

    /// <summary>Puts what was written since the last part in the row, as one text.</summary>
    public void End()
    {
        // One colour in one style is a text of them, with nothing to say inside it.
        if (_runs.Count == 0)
        {
            if (_run.Length > 0) _row.Add(TextOf(_run, _color, _drawn));
        }
        else
        {
            EndRun();
            _row.Add(new Text(_text, TypeRole.LabelSmall, _ink, maxLines: 1, spans: _runs)
            {
                Mono = true,
                StyleOverride = _style,
            });
            _runs = [];
        }
        _text = "";
        _run = "";
        Take(_ink, _style);
    }

    /// <summary>A text of one colour, in the code's own type.</summary>
    public static VisualNode TextOf(string content, ColorToken color, TypeStyle style) =>
        new Text(content, TypeRole.LabelSmall, color, maxLines: 1)
        {
            Mono = true,
            StyleOverride = style,
        };

    /// <summary>Whether <paramref name="text"/> holds a letter that reads right to left, or one of the marks that say which
    /// way what follows them reads (UAX #9).</summary>
    private static bool TurnsTheOrder(string text)
    {
        foreach (var letter in text)
        {
            if (letter < '\u0590') continue;
            if (letter <= '\u08FF') return true;
            if (letter == '\u200F' || (letter >= '\u202A' && letter <= '\u202E') || (letter >= '\u2066' && letter <= '\u2069')) return true;
            // The first halves of the pairs that write the two right-to-left blocks past U+FFFF.
            if (letter == '\uD802' || letter == '\uD803' || letter == '\uD83A' || letter == '\uD83B') return true;
            if ((letter >= '\uFB1D' && letter <= '\uFDFF') || (letter >= '\uFE70' && letter <= '\uFEFE')) return true;
        }
        return false;
    }

    private void Take(ColorToken color, TypeStyle style)
    {
        _color = color;
        _drawn = style;
    }

    private void EndRun()
    {
        if (_run.Length == 0) return;
        _runs.Add(new TextRun(_run, _color == _ink ? null : _color)
        {
            Weight = _drawn.Weight == _style.Weight ? null : _drawn.Weight,
            Italic = _drawn.Italic,
        });
        _text += _run;
        _run = "";
    }
}
