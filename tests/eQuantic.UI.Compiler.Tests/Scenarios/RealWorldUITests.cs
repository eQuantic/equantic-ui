using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Scenarios;

/// <summary>
/// Real-world UI scenarios that combine multiple features
/// to validate complex code generation
/// </summary>
public class RealWorldUITests
{
    // ============ Form Validation Scenarios ============

    [Fact]
    public void FormValidation_WithNullCoalescingAndNameof_GeneratesCorrectly()
    {
        // Common pattern: validate form field and use nameof for error messages
        var code = @"
            var errors = new List<string>();
            name ??= """";
            if (string.IsNullOrWhiteSpace(name))
                errors.Add($""Field {nameof(name)} is required"");
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("this.name ?? (this.name = '')");
        result.Should().Contain("'name'");
        result.Should().Contain("(!$eq.text.hasNonWhiteSpace(this.name))");
    }

    [Fact]
    public void FormValidation_WithMultipleChecks_GeneratesCorrectly()
    {
        // Pattern: chain multiple validations
        var code = @"
            var email = user.Email?.Trim().ToLower() ?? default(string);
            var isValid = !string.IsNullOrEmpty(email) && email.Contains(""@"");
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        // Trim is .NET's through the runtime, so the chain is guarded by binding its receiver once,
        // to a temporary its statement declares, rather than by `?.`, which only reads a JavaScript
        // member (#539).
        result.Should().Contain("let $n0;");
        result.Should().Contain("let email = (($n0 = this.user.email) == null ? null : $eq.text.toLower($eq.text.trim($n0))) ?? null;");
        result.Should().Contain("?? null");
        result.Should().Contain("includes('@')");
    }

    // ============ Data Processing Scenarios ============

    [Fact]
    public void DataProcessing_FilterMapReduce_GeneratesCorrectly()
    {
        // Common pattern: LINQ chain for data transformation
        var code = @"
            var total = items
                .Where(x => x.IsActive)
                .Select(x => x.Price)
                .Sum();
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        // Where and Select are the runtime's lazy queries, which Sum walks (#685).
        result.Should().Contain("$eq.query.where(this.items, (x) => x.isActive)");
        result.Should().Contain("$eq.query.select(");
        result.Should().Contain("reduce");
        // `Price` is a DECIMAL, and a decimal is a runtime Decimal rather than a JS number, so
        // `_a + _b` here would concatenate their text instead of adding them. This assertion used
        // to demand exactly that, which is how a payments total reached the browser reading
        // "R$ 01240.50640.00". The elements ARE Decimals (typed world): the method applies direct.
        result.Should().Contain("$a.add($b)");
        result.Should().Contain("$eq.num.dec(0)");
    }

    [Fact]
    public void DataProcessing_GroupingAndAggregation_GeneratesCorrectly()
    {
        // Pattern: group by and aggregate
        var code = @"
            var grouped = orders
                .Where(o => o.Status != default(OrderStatus))
                .OrderBy(o => o.Date)
                .Take(10);
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("$eq.query.where(");
        // default(OrderStatus) is its zero member, New (#380). This asserted `!== undefined`, which
        // every status passes, so the filter kept the orders C# drops.
        result.Should().Contain("!== 'new'");
        result.Should().Contain("$eq.query.orderBy(");
        result.Should().Contain("$eq.query.take(").And.Contain("(o) => o.date, $eq.collections.order('comparable', 'comparable')), 10)");
    }

    // ============ Null Safety Scenarios ============

    [Fact]
    public void NullSafety_ChainedConditionalAccess_GeneratesCorrectly()
    {
        // Pattern: deep null-safe navigation
        var code = @"
            var city = user?.Address?.City?.Trim()?.ToUpper() ?? ""Unknown"";
        ";

        var result = TestHelper.ConvertExpression(code);

        result.Should().Contain("?.");
        result.Should().MatchRegex("(T|t)rim");  // May be Trim or trim
        result.Should().MatchRegex("(T|t)oUpper");
        result.Should().Contain("??");
    }

    [Fact]
    public void NullSafety_NullCoalescingWithDefault_GeneratesCorrectly()
    {
        // Pattern: multiple fallback levels
        var code = @"
            var count = cachedCount ??= items?.Count() ?? default(int);
        ";

        var result = TestHelper.ConvertExpression(code);

        result.Should().Contain("??");
        // Count() might be converted to count() or length - accept either
        result.Should().MatchRegex("(length|count\\(\\))");
    }

    // ============ Collection Manipulation ============

    [Fact]
    public void CollectionManipulation_AddRemoveUpdate_GeneratesCorrectly()
    {
        // Pattern: modify collection based on conditions
        var code = @"
            if (!items.Any(x => x.Id == newItem.Id))
            {
                items.Add(newItem);
                items = items.OrderBy(x => x.Name).ToList();
            }
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("$eq.query.any(this.items, (x) => x.id === this.newItem.id)");
        result.Should().Contain("$eq.collections.listAdd(this.items, this.newItem)");
        result.Should().Contain("$eq.query.orderBy(");
    }

    [Fact]
    public void CollectionManipulation_SetOperations_GeneratesCorrectly()
    {
        // Pattern: combine multiple collections
        var code = @"
            var combined = list1
                .Union(list2)
                .Except(excludeList)
                .Distinct();
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("new Set");
        result.Should().Contain("filter(($x) => !$1.includes($x))");
        result.Should().Contain("includes");
    }

    // ============ String Formatting Scenarios ============

    [Fact]
    public void StringFormatting_InterpolationWithMethods_GeneratesCorrectly()
    {
        // Pattern: complex string interpolation
        var code = @"
            var message = $""User {user.Name.ToUpper()} has {items.Count()} items"";
        ";

        var result = TestHelper.ConvertExpression(code);

        result.Should().Contain("$eq.text.toUpper(this.user.name)");
        result.Should().Contain("length");
        result.Should().Contain("`");
        result.Should().Contain("${");
    }

    [Fact]
    public void StringFormatting_ComplexManipulation_GeneratesCorrectly()
    {
        // Pattern: chain string operations
        var code = @"
            var normalized = input
                ?.Trim()
                .ToLower()
                .Replace("" "", ""-"")
                ?? default(string);
        ";

        var result = TestHelper.ConvertExpression(code);

        // Trim and Replace are .NET's through the runtime, so the chain is guarded by binding its
        // receiver once, to a temporary its statement declares, rather than by `?.`, which only
        // reads a JavaScript member (#539).
        result.Should().Contain("let $n0;");
        result.Should().Contain("let normalized = (($n0 = this.input) == null ? null : $eq.text.replace($eq.text.toLower($eq.text.trim($n0)), ' ', '-', 'ordinal')) ?? null;");
        result.Should().Contain("?? null");
    }

    // ============ Enum and Dictionary Scenarios ============

    [Fact]
    public void EnumHandling_ParseAndValidate_GeneratesCorrectly()
    {
        // Pattern: parse enum from user input
        var code = @"
            if (Enum.TryParse<Status>(input, out var status))
            {
                var allStatuses = Enum.GetValues<Status>();
                var statusName = nameof(status);
            }
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        // The enum's shape travels with each call: `Object.values(Status)` named an object no module
        // declares (#480).
        result.Should().Contain("$eq.enums.tryParse(");
        result.Should().Contain("!== undefined");
        result.Should().Contain("$eq.enums.values({ names: ['Active', 'Pending', 'Inactive']");
        result.Should().NotContain("Object.values");
        result.Should().Contain("'status'");
    }

    [Fact]
    public void DictionaryHandling_TryGetAndAdd_GeneratesCorrectly()
    {
        // Pattern: cache pattern with dictionary
        var code = @"
            if (!cache.ContainsKey(key))
            {
                cache.Add(key, FetchData());
            }
            var value = cache.TryGetValue(key, out var result) ? result : default(string);
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        // The dictionary class answers for its own keys, "constructor" among them.
        result.Should().Contain("!this.cache.has(this.key)");
        result.Should().Contain("this.cache.add(this.key, this.fetchData())");
        // TryGetValue names the receiver and the key twice, and both are properties here: each is
        // bound once, and a miss writes default(string) to the out.
        result.Should().Contain(
            "(($0, $1) => ($0.has($1) ? ((result = $0.get($1)), true) : ((result = null), false)))(this.cache, this.key)");
    }

    // ============ Array Static Methods in Loops ============

    [Fact]
    public void ArrayOperations_StaticMethodsWithPredicates_GeneratesCorrectly()
    {
        // Pattern: use Array static methods in complex logic
        var code = @"
            var itemArray = items.ToArray();
            if (Array.Exists(itemArray, x => x.IsActive))
            {
                Array.Sort(itemArray, (a, b) => a.Priority - b.Priority);
                var first = Array.Find(itemArray, x => x.Priority > 5);
            }
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("some");
        // A sort and a find answer as .NET's (#488): its introspective sort, and the element type's
        // default where nothing matches.
        result.Should().Contain("$eq.collections.arraySortBy(itemArray, (a, b) => a.priority - b.priority");
        result.Should().Contain("$eq.collections.arrayFind(itemArray, (x) => x.priority > 5, null)");
    }

    // ============ Complex Conditional Logic ============

    [Fact]
    public void ConditionalLogic_NestedTernaryWithNullCoalescing_GeneratesCorrectly()
    {
        // Pattern: complex conditional assignment
        var code = @"
            var displayName = user?.FullName ??
                             (user?.FirstName != null ? user.FirstName : ""Guest"");
        ";

        var result = TestHelper.ConvertExpression(code);

        result.Should().Contain("?.");
        result.Should().Contain("??");
        result.Should().Contain("!= null");
    }

    [Fact]
    public void ConditionalLogic_PatternMatchingWithDefault_GeneratesCorrectly()
    {
        // Pattern: switch with default values
        var code = @"
            var result = status switch
            {
                Status.Active => ""Active"",
                Status.Pending => ""Pending"",
                _ => default(string)
            };
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        // Switch expressions compile to if-else chains or switch statements
        result.Should().MatchRegex("(case|if.*===)");
        result.Should().Contain("null");
    }

    // ============ Performance-Critical Scenarios ============

    [Fact]
    public void Performance_LinqVsForLoop_GeneratesCorrectly()
    {
        // Pattern: when LINQ is used vs manual loop
        var code = @"
            var linqResult = items.Where(x => x.IsActive).Select(x => x.Id);
            var manualResult = new List<int>();
            foreach (var item in items)
            {
                if (item.IsActive)
                    manualResult.Add(item.Id);
            }
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        // LINQ should be concise: the runtime's lazy queries (#685)
        result.Should().Contain("$eq.query.where(");
        result.Should().Contain("$eq.query.select(");

        // Manual loop should remain explicit, the list's Add moving its version (#863)
        result.Should().Contain("for");
        result.Should().Contain("$eq.collections.listAdd(manualResult, item.id)");
    }

    // ============ Type Casting and Filtering ============

    [Fact]
    public void TypeFiltering_OfTypeWithAdditionalFilters_GeneratesCorrectly()
    {
        // Pattern: filter by type then by property
        var code = @"
            var activeUsers = items
                .Cast<object>()
                .OfType<User>()
                .Where(u => u.IsActive)
                .OrderBy(u => u.Name);
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("$eq.query.where(this.items, ($x) => $x instanceof User)");
        result.Should().Contain("$eq.query.where(").And.Contain(", (u) => u.isActive)");
        result.Should().Contain("$eq.query.orderBy(");
    }

    // ============ Error-Prone Edge Cases ============

    [Fact]
    public void EdgeCase_EmptyCollectionHandling_GeneratesCorrectly()
    {
        // Pattern: safe handling of empty collections
        var code = @"
            var firstOrNull = items.FirstOrDefault();
            var lastOrNull = items.LastOrDefault();
            var hasAny = items.Any();
            var count = items?.Count() ?? 0;
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("[0]");
        result.Should().Contain("($0[$0.length - 1] ?? null))(this.items)");
        result.Should().Contain("$eq.query.any(this.items)");
        result.Should().Contain("?? 0");
    }

    [Fact]
    public void EdgeCase_ChainedNullCoalescingAssignment_GeneratesCorrectly()
    {
        // Pattern: multiple levels of null-coalescing assignment
        var code = @"
            cache ??= new Dictionary<string, string>();
            cache[key] ??= FetchValue(key);
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        // A plain target keeps the `a ?? (a = b)` shape: named twice, evaluated once.
        result.Should().Contain("this.cache ?? (this.cache =");
        // A DICTIONARY entry does not. `m[k] ??= v` reads the entry first, and .NET throws for a
        // key that is not there, so the read goes through the guard, and the entry is written only
        // where that read is null, as C# calls the setter only then: the guarded read is not a target,
        // so it cannot be written as `a ?? (a = b)`. The receiver and the key are each bound once, so
        // neither is evaluated twice.
        result.Should().Contain("this.cache ?? (this.cache = $eq.collections.dictionary())");
        result.Should().Contain("$eq.mapGet($0, $1) ?? $eq.mapSet($0, $1, this.fetchValue(this.key))");
        result.Should().Contain("{ const $0 = this.cache, $1 = this.key; (");
    }

    // ============ Real Component State Management ============

    [Fact]
    public void ComponentState_InitializationPattern_GeneratesCorrectly()
    {
        // Pattern: typical component initialization
        var code = @"
            items ??= new List<Item>();
            selectedItem ??= items.FirstOrDefault();
            filterText ??= default(string);
            var filtered = items.Where(x => string.IsNullOrEmpty(filterText) ||
                                           x.Name.Contains(filterText));
        ";

        var result = TestHelper.ConvertCodeBlock(code);

        result.Should().Contain("??");
        result.Should().Contain("includes");
        result.Should().Contain("filter");
    }
}
