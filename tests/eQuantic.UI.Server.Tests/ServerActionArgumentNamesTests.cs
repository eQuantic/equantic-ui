using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The members of an action's argument, read by the name their twin has, in whatever case a client of the app's own writes
/// it, and letter for letter where the case is all that tells two members apart (#2988).
/// </summary>
public class ServerActionArgumentNamesTests
{
    public sealed class Tag
    {
        public string Name { get; set; } = "";
    }

    public sealed class Bill
    {
        public long ID { get; set; }
        [JsonPropertyName("legacy_id")] public int Id { get; set; }
        public Tag? Tag { get; set; }
    }

    public sealed class Batch
    {
        public string Name { get; set; } = "";
        public List<Bill> Bills { get; set; } = [];
    }

    [JsonDerivedType(typeof(Invoice), "invoice"), JsonDerivedType(typeof(Letter), "letter")]
    public abstract class Paper
    {
        public string Title { get; set; } = "";
    }

    public sealed class Invoice : Paper
    {
        public long ID { get; set; }
        [JsonPropertyName("legacy_id")] public int Id { get; set; }
    }

    public sealed class Letter : Paper;

    public class Numbered
    {
        [JsonInclude, JsonPropertyName("legacy_id")] private int id { get; set; }
        public int Legacy() => id;
    }

    public sealed class Receipt : Numbered
    {
        public int ID { get; set; }
        public UploadedFile? Scan { get; set; }
    }

    public sealed class Actions : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("actions", TypeRole.BodyM);

        [ServerAction]
        public Task<string> Named(Tag tag) => Task.FromResult(tag.Name);

        [ServerAction]
        public Task<string> Billed(Bill bill) => Task.FromResult($"{bill.ID} {bill.Id} {bill.Tag?.Name}");

        [ServerAction]
        public Task<string> Filed(Paper paper) => Task.FromResult(paper is Invoice invoice ? $"{invoice.Title} {invoice.ID} {invoice.Id}" : paper.Title);

        [ServerAction]
        public Task<string> Received(Receipt receipt) => Task.FromResult($"{receipt.ID} {receipt.Legacy()}");

        [ServerAction]
        public Task<string> Batched(Batch batch) => Task.FromResult($"{batch.Name}: {string.Join(", ", batch.Bills.Select(bill => $"{bill.ID} {bill.Id}"))}");
    }

    [Theory]
    [InlineData("Named", """{"name":"tea"}""", "tea")]
    [InlineData("Named", """{"Name":"tea"}""", "tea")]
    [InlineData("Billed", """{"iD":"9007199254740993","id":7,"tag":{"name":"tea"}}""", "9007199254740993 7 tea")]
    [InlineData("Billed", """{"id":7,"iD":"9007199254740993","legacy_id":1}""", "9007199254740993 7 ")]
    [InlineData("Batched", """{"NAME":"a","bills":[{"iD":"3","id":4},{"iD":"5","id":6}]}""", "a: 3 4, 5 6")]
    [InlineData("Filed", """{"$type":"invoice","title":"a","iD":"5","id":6}""", "a 5 6")]
    [InlineData("Filed", """{"$type":"letter","title":"b"}""", "b")]
    [InlineData("Received", """{"iD":5,"id":6}""", "5 6")]
    public async Task AnArgumentsMember_IsReadByItsTwinsName(string action, string argument, string answer)
    {
        var (status, body) = await ServerActionCall.InvokeAsync(typeof(Actions), action,
            $$"""{"actionId":"{{typeof(Actions).FullName}}/{{action}}","arguments":[{{argument}}]}""");

        status.Should().Be(200, body);
        body.Should().Contain($"\"{answer}\"");
    }

    /// <summary>A file is a parameter of its own and never a member, read letter for letter or not (#1291).</summary>
    [Fact]
    public async Task AFileInsideAnArgument_IsRefusedThereToo()
    {
        var (status, _) = await ServerActionCall.InvokeAsync(typeof(Actions), nameof(Actions.Received),
            $$"""{"actionId":"{{typeof(Actions).FullName}}/{{nameof(Actions.Received)}}","arguments":[{"iD":5,"id":6,"scan":{"name":"a.png"} }]}""");

        status.Should().Be(400);
    }
}
