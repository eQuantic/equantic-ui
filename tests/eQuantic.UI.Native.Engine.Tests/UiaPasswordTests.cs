using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Shell.Windows.Accessibility;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

// Pure C# over the semantics tree, read on every OS; the COM layer is UiaClientTests', on Windows.
#pragma warning disable CA1416

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A reader is told a field is a password's (#2256): the node says it, UI Automation answers <c>IsPassword</c>, and a
/// field whose dots are shown and hidden again tells a reader it changed.
/// </summary>
public class UiaPasswordTests
{
    [Fact]
    public void APasswordsField_SaysItIsOne_AndNoOtherFieldDoes()
    {
        var page = new Column(gap: 8);
        page.Add(new TextEntry("Ada", _ => { }) { Label = "Name" });
        page.Add(new TextEntry("1234", _ => { }) { Label = "PIN", Obscure = true });
        var host = new PhotonHost(page, PhotonTheme.Instance, ThemeMode.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        var nodes = host.Semantics();

        var pin = nodes.Single(node => node.Label == "PIN");
        var name = nodes.Single(node => node.Label == "Name");
        pin.Obscured.Should().BeTrue();
        name.Obscured.Should().BeFalse();
        new UiaNode(pin).Property(UiaProperty.IsPassword, false).Should().Be(UiaValue.Of(true));
        new UiaNode(name).Property(UiaProperty.IsPassword, false).Should().Be(UiaValue.Empty,
            "a field that is no password's says nothing, which UI Automation reads as false");
    }

    [Fact]
    public void AFieldWhoseDotsAreShown_TellsAReaderItIsNoLongerAPasswords_AsTheSameElement()
    {
        var page = new Revealing();
        var host = new PhotonHost(page, PhotonTheme.Instance, ThemeMode.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        var tree = new UiaTree(host, () => new UiaScreen(0, 0, 1));
        tree.Read();
        var id = host.Semantics().Single(node => node.Label == "PIN").Id;
        var element = tree.Find(id)!;
        element.Connected = true;   // a reader holds it

        page.Reveal();
        host.RenderFrame(new DisplayListBuilder());
        tree.FrameDrawn();
        var changes = tree.TakeChanges();

        tree.Find(id).Should().BeSameAs(element, "showing the dots changes no pattern the element offers");
        changes.Should().Contain(new UiaChange(element, UiaProperty.IsPassword, UiaValue.Of(true), UiaValue.Empty));
        changes.Should().Contain(change => change.Property == UiaProperty.ValueValue && change.New == UiaValue.Of("1234"),
            "the value is the secret once the field shows it");
    }

    /// <summary>A password's field with a button that shows what it holds, as a sign-in page has.</summary>
    private sealed class Revealing : StatefulComponent
    {
        private bool _shown;

        public void Reveal() => SetState(() => _shown = true);

        public override VisualNode Build(ComponentContext context) =>
            new TextEntry("1234", _ => { }) { Label = "PIN", Obscure = !_shown };
    }
}
