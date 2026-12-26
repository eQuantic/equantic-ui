using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A rectangular array crosses as the length of each dimension beside its elements, in the order .NET enumerates
/// them (#2651). System.Text.Json refuses one, so a page's field of the type was left out of the document and a
/// Server Action that took or answered one failed.
/// </summary>
public class RectangularArrayWireTests
{
    private enum Hue { Red, DeepBlue }

    private sealed record Sheet(string Name, int[,]? Cells);

    public sealed class GridActions : StatelessComponent
    {
        [ServerAction]
        public Task<int[,]> Turn(int[,] grid)
        {
            var turned = new int[grid.GetLength(1), grid.GetLength(0)];
            for (var row = 0; row < grid.GetLength(0); row++)
                for (var column = 0; column < grid.GetLength(1); column++)
                    turned[column, row] = grid[row, column];
            return Task.FromResult(turned);
        }

        public override VisualNode Build(ComponentContext context) => new Column(gap: 0);
    }

    private static string Write<T>(T value) => JsonSerializer.Serialize(value, EqJson.Options);

    private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, EqJson.Options)!;

    [Fact]
    public void ItIsWritten_AsItsLengthsAndItsElements()
    {
        Write(new[,] { { 1, 2, 3 }, { 4, 5, 6 } }).Should().Be("""{"lengths":[2,3],"items":[1,2,3,4,5,6]}""");
        Write(new int[2, 0, 3]).Should().Be("""{"lengths":[2,0,3],"items":[]}""");
        Write<object>(new[,] { { true } }).Should().Be("""{"lengths":[1,1],"items":[true]}""");
        Write(new Sheet("a", null)).Should().Be("""{"name":"a","cells":null}""");
    }

    [Fact]
    public void AnElement_IsWrittenAsAValueOfItsType()
    {
        Write(new[,] { { 9007199254740993L } }).Should().Be("""{"lengths":[1,1],"items":["9007199254740993"]}""");
        Write(new[,] { { Hue.DeepBlue } }).Should().Be("""{"lengths":[1,1],"items":["deepBlue"]}""");
        Write(new[,] { { new[] { 1, 2 } } }).Should().Be("""{"lengths":[1,1],"items":[[1,2]]}""");
    }

    [Fact]
    public void ItIsReadBack_EveryElementInItsPlace()
    {
        var sheet = Read<Sheet>(Write(new Sheet("a", new[,] { { 1, 2, 3 }, { 4, 5, 6 } })));
        sheet.Cells.Should().BeEquivalentTo(new[,] { { 1, 2, 3 }, { 4, 5, 6 } });

        var cube = Read<decimal[,,]>("""{"lengths":[2,1,2],"items":["1.50",2,3,4]}""");
        cube[0, 0, 0].Should().Be(1.50m);
        cube[1, 0, 1].Should().Be(4m);
        Read<int[,]>("""{"items":[],"more":{"a":1},"lengths":[0,3]}""").GetLength(1).Should().Be(3);
        Read<int[,]?>("null").Should().BeNull();
    }

    /// <summary>What a browser may send and .NET would not create, or would answer with an error of its own: each is
    /// a payload that cannot be read, before an array of the size it names exists.</summary>
    [Theory]
    [InlineData("""[[1,2],[3,4]]""")]
    [InlineData("""{"items":[1]}""")]
    [InlineData("""{"lengths":[1,1]}""")]
    [InlineData("""{"lengths":null,"items":[1]}""")]
    [InlineData("""{"lengths":[1],"items":[1]}""")]
    [InlineData("""{"lengths":[1,1,1],"items":[1]}""")]
    [InlineData("""{"lengths":[2,2],"items":[1,2,3]}""")]
    [InlineData("""{"lengths":[1,1],"items":[1,2]}""")]
    [InlineData("""{"lengths":[-1,-1],"items":[1]}""")]
    [InlineData("""{"lengths":[2147483647,2147483647],"items":[]}""")]
    [InlineData("""{"lengths":[2147483647,0],"items":[]}""")]
    [InlineData("""{"lengths":[1,1],"items":["x"]}""")]
    public void APayloadThatIsNoArrayOfItsType_IsRefused(string json)
    {
        var read = () => Read<int[,]>(json);

        read.Should().Throw<JsonException>();
    }

    [Fact]
    public void ACountPastWhatDotNetCreates_IsRefused_ThoughALaterLengthIsZero()
    {
        // Array.CreateInstance multiplies the lengths in order, and refuses this one as out of memory.
        var read = () => Read<int[,,]>("""{"lengths":[100000,100000,0],"items":[]}""");

        read.Should().Throw<JsonException>();
    }

    [Fact]
    public async Task AServerAction_TakesOneAndAnswersOne()
    {
        var (status, body) = await ServerActionCall.InvokeAsync(typeof(GridActions), "Turn",
            """{"actionId":"eQuantic.UI.Server.Tests.RectangularArrayWireTests+GridActions/Turn","arguments":[{"lengths":[1,2],"items":[3,4]}]}""");

        status.Should().Be(StatusCodes.Status200OK, body);
        body.Should().Be("""{"success":true,"result":{"lengths":[2,1],"items":[3,4]}}""");
    }
}
