using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What a pattern-matching operation runs beside its tests: .NET reads each part of the value once and tests what it read,
/// so what the operation itself writes meanwhile changes no later test (#3063).
/// </summary>
/// <param name="Writes">Whether something that may write runs between two reads of the operation: a guard with a pattern
/// that reads after it, or a member the patterns read. What is read is then kept, and an access written at each mention
/// would not do.</param>
/// <param name="ReadsWrite">Whether a member the patterns read may write. When each is read is then seen too, so one a
/// pattern only names is read where it stands, and not after the tests, with the names.</param>
internal readonly record struct MatchEffects(bool Writes, bool ReadsWrite)
{
    /// <summary>The effects of the operation <paramref name="match"/>, an <c>is</c>, a switch expression or a switch
    /// statement. None where no model can be asked.</summary>
    public static MatchEffects Of(IOperation? match, Compilation? compilation)
    {
        if (match is null || compilation is null) return default;
        var arms = ArmsOf(match).ToList();
        var reads = arms.Any(arm => Effects.MayWrite(arm.Pattern, compilation));
        return new MatchEffects(reads || arms.Where((arm, i) => arm.Guard is { ConstantValue.HasValue: false } guard
            && arms.Skip(i + 1).Any(later => ReadsParts(later.Pattern)) && Effects.MayWrite(guard, compilation)).Any(), reads);
    }

    /// <summary>The patterns of the operation, in their order, each with the guard that runs once it matched.</summary>
    public static IEnumerable<(IPatternOperation Pattern, IOperation? Guard)> ArmsOf(IOperation match) => match switch
    {
        IIsPatternOperation test => [(test.Pattern, null)],
        ISwitchExpressionOperation choice => choice.Arms.Select(arm => (arm.Pattern, arm.Guard)),
        ISwitchOperation choice => choice.Cases.SelectMany(section => section.Clauses).OfType<IPatternCaseClauseOperation>()
            .Select(clause => (clause.Pattern, clause.Guard)),
        _ => [],
    };

    /// <summary>Whether a pattern reads anything of the value but the value itself.</summary>
    private static bool ReadsParts(IPatternOperation pattern) => pattern.DescendantsAndSelf()
        .Any(part => part is IPropertySubpatternOperation or IListPatternOperation or IRecursivePatternOperation { DeconstructionSubpatterns.Length: > 0 });
}
