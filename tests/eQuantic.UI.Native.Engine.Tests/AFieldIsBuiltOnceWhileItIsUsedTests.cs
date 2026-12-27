using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using ButtonComponent = eQuantic.UI.Components.Button;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A FIELD IS NOT BUILT AGAIN FOR ITS FOCUS OR ITS TEXT (#815): what its parts show of either is the theme's rules, so
/// focusing it, typing three keys and leaving it draws the field it first built. Each build of a field reads the theme's
/// fields once, which is what is counted, through a proxy of the theme (<see cref="DispatchProxy"/>).
/// </summary>
public class AFieldIsBuiltOnceWhileItIsUsedTests
{
    [Fact]
    public void FocusingTypingAndLeaving_ReadTheFieldsOfTheThemeNoMore()
    {
        var theme = DispatchProxy.Create<IAppTheme, CountingTheme>();
        var counted = (CountingTheme)(object)theme;
        counted.Inner = PhotonTheme.Instance;

        var form = new Column(gap: 8);
        form.Add(new TextInput("", _ => { }, title: "Name"));
        form.Add(new ButtonComponent("Save"));
        var host = new PhotonHost(form, theme, TestSettings.Light, 400, 300);
        void Frame() => host.RenderFrame(new DisplayListBuilder());
        Frame();
        var built = counted.FieldsRead;
        built.Should().BePositive("the field was built");

        host.FocusNext();
        Frame();
        foreach (var key in new[] { "A", "d", "a" })
        {
            host.TextInput(key);
            Frame();
        }
        host.FocusNext();
        Frame();

        host.Semantics().Single(stop => stop.Role == SemanticRole.TextField).Value.Should().Be("Ada", "the keys landed");
        counted.FieldsRead.Should().Be(built);
    }

    /// <summary>A theme that answers what another does and counts the reads of its fields' slot.</summary>
    public class CountingTheme : DispatchProxy
    {
        public IAppTheme? Inner { get; set; }

        public int FieldsRead { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name == "get_" + nameof(IAppTheme.Input)) FieldsRead++;
            return targetMethod.Invoke(Inner, args);
        }
    }
}
