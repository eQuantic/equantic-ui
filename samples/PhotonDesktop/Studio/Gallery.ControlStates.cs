using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>
/// What a control's state reaches (#2569, #2602): the same <see cref="ControlStatesScreen"/> the web dashboard serves
/// at <c>/control-states</c>, one file compiled into both samples.
/// </summary>
public static partial class Gallery
{
    private static VisualNode ControlStatesSection(IAppTheme theme)
    {
        var column = Column(Space.S3);
        column.Add(Caption(theme,
            "Press the switch and its handle grows where it stands; press the button and its corners turn. Focus the "
            + "field's entry and its label, box and line follow, while the button beside it stays a control of its own."));
        column.Add(new ControlStatesScreen());
        return Section(theme, "States", column);
    }
}
