using System.Globalization;
using eQuantic.UI.Native.Hosting;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A place in the person's map (#916): the links each system's map answers, composed from typed
/// values, and the rule every shell applies to them, written once in <see cref="MapLauncher"/>. The
/// system half is each shell's <see cref="SystemLinks"/>, proved on each system; here it is a door
/// that records what reached it and claims the schemes the test says.
/// </summary>
public class MapLauncherTests
{
    [Fact]
    public async Task Android_SearchesWithGeo_ThenGoogleMapsOnTheWeb()
    {
        var door = new Door("geo", "https");

        (await new AndroidMaps(door).SearchAsync("Praça do Comércio, Lisboa")).Should().BeTrue();

        door.Asked.Should().Equal("geo:0,0?q=Pra%C3%A7a%20do%20Com%C3%A9rcio%2C%20Lisboa");
        door.Handed.Should().Equal("geo:0,0?q=Pra%C3%A7a%20do%20Com%C3%A9rcio%2C%20Lisboa");
    }

    [Fact]
    public async Task AnAndroidWithNoMapApp_OpensGoogleMapsOnTheWeb()
    {
        var door = new Door("https");
        var maps = new AndroidMaps(door);

        await maps.SearchAsync("Lisbon");
        await maps.ShowAsync(38.7077, -9.1365, "Shop");

        door.Handed.Should().Equal(
            "https://www.google.com/maps/search/?api=1&query=Lisbon",
            "https://www.google.com/maps/search/?api=1&query=38.7077,-9.1365");
    }

    /// <summary>A point within metres of the equator or of Greenwich is written in plain decimals: .NET's
    /// round-trip format writes 0.00005 as 5E-05, which no map link reads.</summary>
    [Fact]
    public async Task APointBesideTheEquator_IsWrittenInPlainDecimals()
    {
        var door = new Door("geo");

        await new AndroidMaps(door).ShowAsync(0.00005, -0.0);

        door.Handed.Should().Equal("geo:0.00005,0?q=0.00005,0");
    }

    [Fact]
    public async Task Android_ShowsAPoint_NamedInParentheses()
    {
        var door = new Door("geo");

        await new AndroidMaps(door).ShowAsync(38.7077, -9.1365, "Café (Baixa)");

        door.Handed.Should().Equal("geo:38.7077,-9.1365?q=38.7077,-9.1365(Caf%C3%A9%20%28Baixa%29)");
    }

    [Fact]
    public async Task Windows_SearchesWithTheMapsApp_AndPinsAPoint()
    {
        var door = new Door("bingmaps");
        var maps = new WindowsMaps(door);

        await maps.SearchAsync("Lisbon");
        await maps.ShowAsync(38.7077, -9.1365, "Shop_7");

        door.Handed.Should().Equal(
            "bingmaps:?q=Lisbon",
            // The title's own underscore would end the pin's fields at it, and a URL reads it back escaped.
            "bingmaps:?cp=38.7077~-9.1365&lvl=16&collection=point.38.7077_-9.1365_Shop%207");
    }

    [Fact]
    public async Task Apple_SearchesAndShows_OnMapsAppleCom()
    {
        var door = new Door("https");
        var maps = new AppleMaps(door);

        await maps.SearchAsync("Lisbon");
        await maps.ShowAsync(38.7077, -9.1365, "Shop");
        await maps.ShowAsync(38.7077, -9.1365);

        door.Handed.Should().Equal(
            "https://maps.apple.com/?q=Lisbon",
            "https://maps.apple.com/?ll=38.7077,-9.1365&q=Shop",
            "https://maps.apple.com/?ll=38.7077,-9.1365&q=38.7077,-9.1365");
    }

    /// <summary>A device without the system's map app opens the same place on a map's web page, and the
    /// app's link is asked about first, in the query form, so the missing app costs no dialog.</summary>
    [Fact]
    public async Task WithoutTheMapApp_TheWebPageOpens()
    {
        var door = new Door("https");

        (await new WindowsMaps(door).ShowAsync(38.7077, -9.1365, "Shop")).Should().BeTrue();

        door.Asked.Should().HaveCount(2);
        door.Asked[0].Should().StartWith("bingmaps:");
        door.Handed.Should().Equal(
            "https://www.bing.com/maps?cp=38.7077~-9.1365&lvl=16&sp=point.38.7077_-9.1365_Shop");
    }

    [Fact]
    public async Task NothingClaimsAnyLink_TheAnswerIsFalse_AndNothingIsHanded()
    {
        var door = new Door();
        var maps = new AndroidMaps(door);

        (await maps.SearchAsync("Lisbon")).Should().BeFalse();
        maps.IsAvailable.Should().BeFalse();

        door.Handed.Should().BeEmpty();
    }

    [Fact]
    public void IsAvailable_AsksWithoutOpening()
    {
        var door = new Door("geo");

        new AndroidMaps(door).IsAvailable.Should().BeTrue();

        door.Asked.Should().NotBeEmpty();
        door.Handed.Should().BeEmpty();
    }

    /// <summary>A coordinate is written with a point whatever the person's culture writes: Portuguese
    /// writes 38,7077, which every map reads as two numbers.</summary>
    [Fact]
    public async Task Coordinates_AreWrittenWithAPoint_InEveryCulture()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
            var door = new Door("geo");

            await new AndroidMaps(door).ShowAsync(-23.5505, -46.6333);

            door.Handed.Should().Equal("geo:-23.5505,-46.6333?q=-23.5505,-46.6333");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    /// <summary>A blank search and a point that is not on Earth are the caller's mistakes, said at the
    /// call, and the system is never asked.</summary>
    [Fact]
    public async Task TheCallersMistakes_Throw_AndNothingIsAsked()
    {
        var door = new Door("geo", "https");
        var maps = new AndroidMaps(door);

        await maps.Invoking(m => m.SearchAsync("  ").AsTask()).Should().ThrowAsync<ArgumentException>();
        await maps.Invoking(m => m.SearchAsync(null!).AsTask()).Should().ThrowAsync<ArgumentNullException>();
        await maps.Invoking(m => m.ShowAsync(91, 0).AsTask()).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await maps.Invoking(m => m.ShowAsync(0, -180.5).AsTask()).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await maps.Invoking(m => m.ShowAsync(double.NaN, 0).AsTask()).Should().ThrowAsync<ArgumentOutOfRangeException>();
        await maps.Invoking(m => m.ShowAsync(0, double.PositiveInfinity).AsTask())
            .Should().ThrowAsync<ArgumentOutOfRangeException>();

        door.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task ABlankLabel_IsNoLabel()
    {
        var door = new Door("https");

        await new AppleMaps(door).ShowAsync(90, 180, "   ");

        door.Handed.Should().Equal("https://maps.apple.com/?ll=90,180&q=90,180");
    }

    /// <summary>A system's door that claims the schemes it was given and records what reached it.</summary>
    private sealed class Door(params string[] claimed) : SystemLinks
    {
        public List<string> Asked { get; } = [];

        public List<string> Handed { get; } = [];

        protected internal override ValueTask<bool> Hand(Uri url)
        {
            Handed.Add(url.AbsoluteUri);
            return new(true);
        }

        protected internal override bool Claimed(Uri url)
        {
            Asked.Add(url.AbsoluteUri);
            return claimed.Contains(url.Scheme);
        }
    }
}
