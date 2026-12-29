namespace eQuantic.UI.Web;

/// <summary>
/// The declarations the theme's stylesheet selects an element by: a rule of its own says what a column, a grid or what is as
/// wide as what it holds is to what stands in it, and an element says it is one by the class of its declaration (#2912).
/// <para>
/// Each has the name its hash proposes, owned before a page names anything, as a class written by hand is
/// (<see cref="HandWrittenClasses"/>). A name goes to the first declaration that asks for it, so an image's address that
/// hashes to the name of <c>width:100%</c> and is drawn first would be selected as what fills its width, and what does fill
/// it would not be (#1947). The name is <see cref="StyleSink.ClassOf"/>'s to give, and the TypeScript twin of this list is
/// <c>SELECTED_DECLARATIONS</c>.
/// </para>
/// </summary>
internal static class SelectedDeclarations
{
    public static readonly string[] All =
    [
        "align-items:center", "align-items:flex-end", "align-items:flex-start", "align-items:stretch", "align-self:center",
        "align-self:flex-end", "align-self:flex-start", "align-self:stretch", "display:contents", "display:flex",
        "display:grid", "display:inline-block", "flex-direction:column", "flex-direction:row", "flex-wrap:wrap",
        "flex:1 0 max-content", "grid-area:1 / 1", "justify-self:start", "max-width:100%", "min-width:0",
        "position:absolute", "position:fixed", "width:100%", "width:fit-content",
    ];
}
