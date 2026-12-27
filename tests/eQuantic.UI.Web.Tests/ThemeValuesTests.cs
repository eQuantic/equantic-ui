using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A theme carries records of its own (#2464): <see cref="ThemeValues"/> holds one of each type in the order
/// given, and <see cref="AppThemeExtensions.Value{T}"/> reads one or says which theme lacks which record.
/// </summary>
public class ThemeValuesTests
{
    private sealed record Inks
    {
        public ColorToken Forest { get; init; } = new(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB));
        public ColorToken Paper { get; init; } = new(Color.White, Color.FromRgb(0x1C, 0x17, 0x15));
    }

    private sealed record Type
    {
        public TypeStyle Lead { get; init; } = new(21, 30, FontWeight.Regular, 0, TypeScaling.Linear(1, 1.3f), Italic: true);
    }

    private readonly record struct Ratio(float Value);

    [Fact]
    public void ATheme_ThatDeclaresNone_CarriesNone()
    {
        ((IAppTheme)PhotonTheme.Instance).Values.Should().BeSameAs(ThemeValues.None);
        ThemeValues.None.All.Should().BeEmpty();
        ThemeValues.None.Get<Inks>().Should().BeNull();
    }

    [Fact]
    public void Of_KeepsTheOrderGiven_AndFindsEachByItsType()
    {
        var inks = new Inks();
        var type = new Type();

        var values = ThemeValues.Of(type, inks);

        values.All.Should().Equal([type, inks], "the order given is the order the bridge writes and the checks walk");
        values.Get<Inks>().Should().BeSameAs(inks);
        values.Get<Type>().Should().BeSameAs(type);
    }

    [Fact]
    public void Of_RefusesTwoRecordsOfOneType_NamingIt()
    {
        var twice = () => ThemeValues.Of(new Inks(), new Type(), new Inks());

        twice.Should().Throw<ArgumentException>().WithMessage("*Inks*twice*");
    }

    [Fact]
    public void Of_RefusesANull_AndAValueType()
    {
        var nothing = () => ThemeValues.Of(new Inks(), null!);
        var value = () => ThemeValues.Of(new Ratio(1.5f));

        nothing.Should().Throw<ArgumentException>().WithMessage("*position 1*null*");
        value.Should().Throw<ArgumentException>().WithMessage("*Ratio*value type*");
    }

    [Fact]
    public void With_ReplacesTheRecordOfItsTypeWhereItStood_AndAddsANewOneAfter()
    {
        var inks = new Inks();
        var type = new Type();
        var values = ThemeValues.Of(inks, type);
        var other = inks with { Paper = new ColorToken(Color.FromRgb(1, 2, 3)) };
        var extra = new Rgb(7);

        var laid = values.With(extra, other);

        laid.All.Should().Equal([other, type, extra]);
        values.All.Should().Equal([inks, type], "a set never changes: With answers a new one");
        var repeated = () => values.With(other, other);
        repeated.Should().Throw<ArgumentException>().WithMessage("*Inks*twice*");
    }

    private sealed record Rgb(int Channel);

    [Fact]
    public void Value_AnswersTheRecordTheThemeCarries()
    {
        var inks = new Inks();
        var theme = PhotonTheme.Instance.With(values: [inks]);

        theme.Value<Inks>().Should().BeSameAs(inks);
    }

    /// <summary>A record read under a theme that carries none names both, the theme as the app chose it and not
    /// the override a subtree laid over it.</summary>
    [Fact]
    public void Value_UnderAThemeWithout_ThrowsNamingTheRecordAndTheTheme()
    {
        var photon = () => PhotonTheme.Instance.Value<Inks>();
        var material = () => MaterialTheme.Instance.With(values: [new Type()]).Value<Inks>();

        photon.Should().Throw<InvalidOperationException>().WithMessage("The theme PhotonTheme carries no Inks.*");
        material.Should().Throw<InvalidOperationException>().WithMessage("The theme MaterialTheme carries no Inks.*");
        ((IAppTheme)PhotonTheme.Instance).Values.Get<Inks>().Should().BeNull("a caller that asks reads Get, which answers null");
    }
}
