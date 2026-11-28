using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The walk a Server Action's arguments go through before it runs (#1984): a parameter's own attributes, every
/// attribute and <see cref="IValidatableObject"/> of a model, and the same for each model a property holds and
/// each element of a collection, keyed by its path from the argument as <c>Microsoft.Extensions.Validation</c>
/// keys it. .NET's <see cref="Validator"/> alone checks one object's own properties: the nested
/// <c>Address.PostalCode</c> is the error it never reports.
/// </summary>
public class ServerActionValidationTests
{
    public sealed class Patient
    {
        [Required] public string Name { get; set; } = "";
        [Range(0, 150)] public int Age { get; set; }
        public Address Address { get; set; } = new();
    }

    public sealed class Address
    {
        [RegularExpression("^[0-9]{8}$")] public string PostalCode { get; set; } = "";
    }

    public sealed class Order
    {
        public List<Item> Items { get; set; } = [];
    }

    public sealed class Item
    {
        [Required] public string Name { get; set; } = "";
    }

    public sealed class Booking : IValidatableObject
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (To < From) yield return new ValidationResult("The stay ends before it starts.", [nameof(To)]);
            if (From.Year < 2000) yield return new ValidationResult("The booking is too old.");
        }
    }

    public sealed class Node
    {
        [Required] public string Label { get; set; } = "";
        public Node? Next { get; set; }
    }

    private sealed class Actions
    {
        public void Save(Patient patient) { }
        public void Load([Range(1, 100)] int page) { }
        public void Place(Order order) { }
        public void Batch(List<Item> items) { }
        public void Book(Booking booking) { }
        public void Link(Node node) { }
        public void Untouched(string note, Patient? patient) { }
    }

    private static Dictionary<string, string[]> Validate(string action, params object?[] arguments) =>
        ServerActionArgumentValidator.Validate(typeof(Actions).GetMethod(action)!, arguments,
            type => type.Assembly == typeof(ServerActionValidationTests).Assembly && !typeof(System.Collections.IEnumerable).IsAssignableFrom(type),
            new ServiceCollection().BuildServiceProvider());

    [Fact]
    public void ANestedModel_IsReported_ByItsPathFromTheArgument()
    {
        var errors = Validate(nameof(Actions.Save),
            new Patient { Name = "", Age = 200, Address = new Address { PostalCode = "0131" } });

        errors.Keys.Should().BeEquivalentTo(["Name", "Age", "Address.PostalCode"]);
        errors["Address.PostalCode"].Should().ContainSingle().Which.Should().Contain("PostalCode");
    }

    [Fact]
    public void DotNetsValidatorAlone_NeverReportsTheNestedModel()
    {
        var patient = new Patient { Name = "Ana", Age = 30, Address = new Address { PostalCode = "0131" } };
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(patient, new ValidationContext(patient), results, validateAllProperties: true)
            .Should().BeTrue("Validator checks the object's own properties and never enters Address");
        Validate(nameof(Actions.Save), patient).Keys.Should().Equal("Address.PostalCode");
    }

    [Fact]
    public void AScalarParameter_IsReportedByItsName()
    {
        Validate(nameof(Actions.Load), 0).Keys.Should().Equal("page");
        Validate(nameof(Actions.Load), 7).Should().BeEmpty();
    }

    [Fact]
    public void ACollection_IsWalkedElementByElement()
    {
        var order = new Order { Items = [new Item { Name = "pen" }, new Item { Name = "" }] };

        Validate(nameof(Actions.Place), order).Keys.Should().Equal("Items[1].Name");
        Validate(nameof(Actions.Batch), new List<Item> { new() { Name = "" } }).Keys.Should().Equal("items[0].Name",
            "a collection argument is named by its parameter, as minimal APIs name it");
    }

    [Fact]
    public void AnIValidatableObject_IsAsked_ItsUnnamedResultKeyedByTheObjectsPath()
    {
        var errors = Validate(nameof(Actions.Book), new Booking { From = new DateOnly(1999, 5, 2), To = new DateOnly(1999, 5, 1) });

        errors.Keys.Should().BeEquivalentTo(["To", ""]);
        errors["To"].Should().Equal("The stay ends before it starts.");
    }

    [Fact]
    public void ACycleInTheGraph_EndsTheWalk_ReportingEachObjectOnce()
    {
        var first = new Node { Label = "" };
        first.Next = new Node { Label = "", Next = first };

        Validate(nameof(Actions.Link), first).Keys.Should().BeEquivalentTo(["Label", "Next.Label"]);
    }

    [Fact]
    public void AValidCall_HasNoErrors_AndANullArgumentWithNoRuleIsNoError()
    {
        Validate(nameof(Actions.Save), new Patient { Name = "Ana", Age = 30, Address = new Address { PostalCode = "01310100" } })
            .Should().BeEmpty();
        Validate(nameof(Actions.Untouched), null, null).Should().BeEmpty();
    }
}
