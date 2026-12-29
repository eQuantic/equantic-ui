using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What a line of code is drawn with, gathered from its start and put in its row: ONE text, whose runs say only the
/// colour that is theirs, and between two of them what stands on cells of its own, a wide letter's box or a folded header's
/// marker.
/// <para>
/// <em>How does Flutter solve it?</em> A paragraph of many colours is one <c>RichText</c>, whose spans carry what differs
/// from the text around them. A text for each token said its size, its face and its whole style again for each word, in
/// every row of a page of code (#3157).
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

    public CodeLineText(Row row, ColorToken ink, TypeStyle style)
    {
        _row = row;
        _ink = ink;
        _style = style;
        _color = ink;
    }

    /// <summary>Writes <paramref name="text"/> after what is there, in <paramref name="color"/>. A space shows no colour, so
    /// it goes with what is beside it, and two words of one colour are one run.</summary>
    public void Write(string text, ColorToken color)
    {
        if (text.Length == 0) return;
        if (string.IsNullOrWhiteSpace(_run)) _color = color;
        else if (color != _color && !string.IsNullOrWhiteSpace(text))
        {
            EndRun();
            _color = color;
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
        // One colour is a text of that colour, with nothing to say inside it.
        if (_runs.Count == 0)
        {
            if (_run.Length > 0) _row.Add(TextOf(_run, _color, _style));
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
        _color = _ink;
    }

    /// <summary>A text of one colour, in the code's own type.</summary>
    public static VisualNode TextOf(string content, ColorToken color, TypeStyle style) =>
        new Text(content, TypeRole.LabelSmall, color, maxLines: 1)
        {
            Mono = true,
            StyleOverride = style,
        };

    private void EndRun()
    {
        if (_run.Length == 0) return;
        _runs.Add(new TextRun(_run, _color == _ink ? null : _color));
        _text += _run;
        _run = "";
    }
}
