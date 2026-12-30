namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// What generic code does with the values of a type parameter that takes their type to do as .NET does it (<see cref="GenericCode"/>).
/// It compares two by the contract of the value, as items of a tuple, which .NET orders each by its type's default comparer, an enum's
/// member and a null among them, or by that comparer as they are. It writes as text one it was handed as a value, which was told its text
/// where it was handed (<see cref="Boxing.HeldAsAParameter"/>), or one nothing told: what a function answers, what a sequence holds, a
/// variable lent by reference. A format is asked of the value, and a number answers it as its type does.
/// </summary>
[Flags]
internal enum Does
{
    Nothing = 0,
    ComparesAlone = 1,
    ComparesInATuple = 2,
    ComparesByDefault = 4,
    WritesOneTold = 8,
    WritesOneUntold = 16,
    WritesFormatted = 32,
    Compares = ComparesAlone | ComparesInATuple | ComparesByDefault,
    Writes = WritesOneTold | WritesOneUntold | WritesFormatted,
}
