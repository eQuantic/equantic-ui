using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// An order somebody fills in while the page's module is still on its way (#2874): what the page heard is written beside
/// the fields, and a button renders the page. The note's field stands in a part built on the width of its words, which
/// the server does not measure, so the client draws that part again.
/// <c>tests/e2e/tests/fields-before-live.spec.ts</c> opens it.
/// </summary>
[Page("/order")]
public sealed class OrderPage : StatefulComponent
{
    private string _name = "";
    private string _city = "";
    private string _note = "";
    private int _count;

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S4, children: [
            TextInput(_name, value => SetState(() => _name = value), "Name"),
            TextInput(_city, value => SetState(() => _city = value), "City"),
            new NoteToTheCourier(_note, value => SetState(() => _note = value)),
            Text($"The page holds: {_name}, {_city}, {_note}."),
            Button($"Count {_count}", onPressed: () => SetState(() => _count++)),
        ]);
}
