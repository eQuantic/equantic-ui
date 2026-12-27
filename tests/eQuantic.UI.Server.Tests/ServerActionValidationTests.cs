using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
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

    /// <summary>A graph that carries no rule anywhere, whose every model-holding property throws when read: a
    /// walk that reads it is a walk that costs something an unvalidated action never paid.</summary>
    public sealed class Plain
    {
        public string Note { get; set; } = "";
        public Untouchable Inner { get => throw new InvalidOperationException("the walk read a graph that holds no rule"); set { } }
        public List<Untouchable> Many { get => throw new InvalidOperationException("the walk read a graph that holds no rule"); set { } }
    }

    /// <summary>A dictionary class of the app's.</summary>
    public sealed class Shelf : Dictionary<string, Item>;

    public sealed class Untouchable
    {
        public string Text { get; set; } = "";
        public Untouchable? Next { get; set; }
    }

    /// <summary>Rules of its own, and beside them a graph that holds none, which the walk never reads.</summary>
    public sealed class Annotated
    {
        [Required] public string Name { get; set; } = "";
        public Untouchable Side { get => throw new InvalidOperationException("the walk read a graph that holds no rule"); set { } }
    }

    /// <summary>A getter that builds a new model on every read: no cycle the walk could see, and no end.</summary>
    public sealed class Endless
    {
        [Required] public string Label { get; set; } = "x";
        public Endless Next => new();
    }

    /// <summary>A model whose own rule counts the times it is asked: a rule that could be a query.</summary>
    public sealed class Counted : IValidatableObject
    {
        public static int Asked;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            Interlocked.Increment(ref Asked);
            yield return new ValidationResult("Refused.", ["Value"]);
        }
    }

    public struct Corner
    {
        [Range(0, 10)] public int X { get; set; }
    }

    public sealed class Frame
    {
        public Corner? Origin { get; set; }
    }

    public sealed class Grid
    {
        public List<Item[]> Rows { get; set; } = [];
    }

    public class Entity
    {
        [Required] public virtual string Name { get; set; } = "";
    }

    /// <summary>An override that carries no attribute of its own: the base's [Required] is still its rule.</summary>
    public sealed class Renamed : Entity
    {
        public override string Name { get; set; } = "";
    }

    [JsonDerivedType(typeof(Circle), "circle")]
    public class Shape;

    public sealed class Circle : Shape
    {
        [Range(0, 10)] public int Radius { get; set; }
    }

    /// <summary>A property declared as a base with no rules, which the deserializer fills with a derived type.</summary>
    public sealed class Sketch
    {
        public Shape Shape { get; set; } = new();
    }

    private sealed class Actions
    {
        public void Group(List<List<Item>> groups) { }
        public void Lay(Grid grid) { }
        public void Loop(object[] items) { }
        public void Rename(Renamed entity) { }
        public void Paint(Sketch sketch) { }
        public void Count(List<Counted> counted) { }
        public void Draw(Frame frame) { }
        public void Note(Plain plain, List<Untouchable> many, Untouchable one) { }
        public void Mixed(Annotated annotated) { }
        public void Forever(Endless endless) { }
        public void Save(Patient patient) { }
        public void Load([Range(1, 100)] int page) { }
        public void Place(Order order) { }
        public void Batch(List<Item> items) { }
        public void Book(Booking booking) { }
        public void Link(Node node) { }
        public void Untouched(string note, Patient? patient) { }
        public void Move((Item What, int To) asked, List<(int, KeyValuePair<string, Item>)> rest) { }
        public void Tally((Untouchable, int) one, Dictionary<string, Item> named, Shelf kept) { }
    }

    /// <summary>The models of this assembly, as the middleware names the app's: a class or a struct that is no
    /// collection.</summary>
    private static bool IsModel(Type type) =>
        (type.IsClass || type.IsValueType) && !type.IsPrimitive && !type.IsEnum
        && !typeof(System.Collections.IEnumerable).IsAssignableFrom(type)
        && type.Assembly == typeof(ServerActionValidationTests).Assembly;

    private static readonly ServerActionArgumentValidator Walker = new(IsModel);

    private static Dictionary<string, string[]> Validate(string action, params object?[] arguments) =>
        Walker.Validate(typeof(Actions).GetMethod(action)!, arguments, new ServiceCollection().BuildServiceProvider());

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
        Validate(nameof(Actions.Batch), new List<Item> { new() { Name = "" } }).Keys.Should().Equal(new[] { "items[0].Name" },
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

    [Fact]
    public void AnArgumentWithNoDataAnnotations_IsNeverRead_SoItRunsAsBefore()
    {
        var errors = Validate(nameof(Actions.Note), new Plain(), new List<Untouchable> { new(), new() { Next = new() } }, new Untouchable());

        errors.Should().BeEmpty("a graph that carries no rule is never entered, so nothing of it is read or refused");
    }

    [Fact]
    public void BesideItsRules_AModelsRulelessGraph_IsNeverRead()
    {
        Validate(nameof(Actions.Mixed), new Annotated { Name = "" }).Keys.Should().Equal("Name");
    }

    [Fact]
    public void AGraphDeeperThanTheWalkGoes_FailsBounded()
    {
        var walking = () => Validate(nameof(Actions.Forever), new Endless());

        walking.Should().Throw<InvalidOperationException>().WithMessage($"*deeper than {ServerActionArgumentValidator.MaxDepth} levels*");
    }

    /// <summary>A caller's collection of empty models is answered with the first errors, and the rest's rules never
    /// run: the refusal stops where MVC's stops.</summary>
    [Fact]
    public void TheWalk_StopsAtTheErrorsARefusalCarries()
    {
        Counted.Asked = 0;
        var errors = Validate(nameof(Actions.Count), Enumerable.Range(0, 1000).Select(_ => new Counted()).ToList());

        errors.Values.Sum(messages => messages.Length).Should().Be(ServerActionArgumentValidator.MaxErrors);
        Counted.Asked.Should().Be(ServerActionArgumentValidator.MaxErrors, "a model past the cap is never asked");
        errors.Keys.Should().StartWith(["counted[0].Value", "counted[1].Value"]);
    }

    [Fact]
    public void ACollectionOfCollections_IsWalkedToItsModels()
    {
        Validate(nameof(Actions.Group), new List<List<Item>> { new() { new() { Name = "pen" } }, new() { new() { Name = "" } } })
            .Keys.Should().Equal("groups[1][0].Name");
        Validate(nameof(Actions.Lay), new Grid { Rows = [[new Item { Name = "pen" }, new Item { Name = "" }]] })
            .Keys.Should().Equal("Rows[0][1].Name");
    }

    /// <summary>What a tuple or a pair holds is checked as what a list does, each item by the name .NET gives it (#3110).</summary>
    [Fact]
    public void ATupleAndAPair_AreWalkedItemByItem()
    {
        Validate(nameof(Actions.Move), (new Item { Name = "" }, 2), new List<(int, KeyValuePair<string, Item>)>
            { (1, new("a", new Item { Name = "pen" })), (2, new("b", new Item { Name = "" })) })
            .Keys.Should().BeEquivalentTo(["Item1.Name", "rest[1].Item2.Value.Name"]);
        Validate(nameof(Actions.Tally), (new Untouchable(), 1), new Dictionary<string, Item> { ["a"] = new() { Name = "" } }, new Shelf { ["b"] = new() { Name = "" } })
            .Should().BeEmpty("a tuple that holds no rule is not entered, and a dictionary never is");
    }

    [Fact]
    public void ACollectionThatHoldsItself_EndsTheWalk()
    {
        var loop = new object[2];
        loop[0] = loop;
        loop[1] = new Item { Name = "" };

        Validate(nameof(Actions.Loop), new object?[] { loop }).Keys.Should().Equal("items[1].Name");
    }

    [Fact]
    public void AnOverride_KeepsItsBasesRule()
    {
        Validate(nameof(Actions.Rename), new Renamed { Name = "" }).Keys.Should().Equal("Name");
    }

    [Fact]
    public void ADerivedTypeTheDeserializerMayHand_IsWalked_ByItsOwnRules()
    {
        Validate(nameof(Actions.Paint), new Sketch { Shape = new Circle { Radius = 20 } }).Keys.Should().Equal("Shape.Radius");
        Validate(nameof(Actions.Paint), new Sketch()).Should().BeEmpty();
    }

    [Fact]
    public void ANullableStructModel_IsWalked()
    {
        Validate(nameof(Actions.Draw), new Frame { Origin = new Corner { X = 20 } }).Keys.Should().Equal("Origin.X");
        Validate(nameof(Actions.Draw), new Frame()).Should().BeEmpty();
    }
}
