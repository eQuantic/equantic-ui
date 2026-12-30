namespace eQuantic.UI.Code;

/// <summary>
/// Where the places around an edit go, with what that takes from its text worked out once: where the text it inserted
/// ends. An edit carries one place at a time (<see cref="CodeEdit.Carry"/>), and whoever carries many through the same
/// one makes this first. A replacement of thousands of matches is one edit over the stretch they span, and each of the
/// document's folds read the whole of its text again to know where it had gone: five thousand of them took thirteen
/// seconds (#1120).
/// </summary>
internal sealed class CodeShift
{
    private readonly CodeRange _range;
    private readonly CodePosition _inserted;
    private readonly bool _beginsWithBreak;

    internal CodeShift(CodeEdit edit)
    {
        _range = edit.Range;
        _inserted = edit.InsertedRange.End;
        _beginsWithBreak = edit.BeginsWithBreak;
    }

    /// <summary>Where the text the edit inserted ends.</summary>
    internal CodePosition End => _inserted;

    /// <summary>How many lines a line after the edit moves down, or up when it is negative. An edit inside one line
    /// that writes no line break moves none.</summary>
    internal int Lines => _inserted.Line - _range.End.Line;

    /// <summary>As <see cref="CodeEdit.Carry"/>.</summary>
    internal CodeRange Carry(CodeRange range)
    {
        var start = CarryStart(range.Start);
        var end = CarryEnd(range.End);
        return new CodeRange(start, end < start ? start : end);
    }

    /// <summary>As <see cref="CodeEdit.CarryProblem"/>.</summary>
    internal CodeRange CarryProblem(CodeRange range) =>
        range.IsEmpty && _range.IsEmpty && range.Start == _range.Start && _beginsWithBreak ? range : Carry(range);

    /// <summary>Where a range's start goes: past text inserted right at it, and to the start of a
    /// replacement it stood inside.</summary>
    private CodePosition CarryStart(CodePosition position)
    {
        if (position < _range.Start) return position;
        if (position == _range.Start && _range.IsEmpty) return Shifted(position);
        if (position < _range.End) return _range.Start;
        return Shifted(position);
    }

    /// <summary>Where a range's end goes: before text inserted right at it, and to the end of a
    /// replacement it stood inside.</summary>
    internal CodePosition CarryEnd(CodePosition position)
    {
        if (position <= _range.Start) return position;
        if (position <= _range.End) return _inserted;
        return Shifted(position);
    }

    /// <summary>As <see cref="CodeEdit.CarryReach"/>.</summary>
    internal CodePosition CarryReach(CodePosition position) =>
        position == _range.Start && _range.IsEmpty ? _inserted : CarryEnd(position);

    /// <summary>A position at or after the replaced text's end, moved by what the edit did there: on the
    /// line the replaced text ended on, after the inserted text's end; on a later line, by the lines the
    /// edit added or took away.</summary>
    private CodePosition Shifted(CodePosition position) =>
        position.Line == _range.End.Line
            ? new CodePosition(_inserted.Line, _inserted.Column + position.Column - _range.End.Column)
            : new CodePosition(position.Line + _inserted.Line - _range.End.Line, position.Column);
}
