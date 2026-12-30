using eQuantic.UI.Components;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE LOOK CENSUS READS A FIELD WHOSE SLOT PLACES ITS LABEL (#815). Where the label sits changes the shape of the field, and
/// so does a part a moved theme states where none was (the indicator), so under a theme that moves every member nothing has a
/// partner to be compared with, and every look the field wears read as one no slot moves. The census asks once more for each
/// choice the slot states, moving only what is stated, all but that choice. The whole census runs in
/// <c>CatalogLookTests</c>; this asks it about the field alone, whose looks no slot moves are its anatomy: its hint going
/// once the control holds text, and a label inside or cut out travelling to its place.
/// </summary>
public class TheCensusReadsAFieldWherePlacementMovesItTests
{
    [Fact]
    public void TheFieldsLooks_AreMovedByTheSlot_AllButItsAnatomy()
    {
        var census = new LookCensus(ControlMatrix.Of([typeof(Field)]).Where(control => control.Unbuilt is null),
            ThemeSlot.OfTheTheme());

        census.Unmoved().Should().Equal("Field  Box.Populated.Opacity  0", "Field  Box.Transform.ScaleX  1",
            "Field  Box.Transform.ScaleY  1", "Field  Box.Transform.TranslateFractionY  -0.5");
    }
}
