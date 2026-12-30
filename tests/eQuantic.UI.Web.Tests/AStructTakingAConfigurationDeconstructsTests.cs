using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A vocabulary struct whose constructor takes arguments and whose members an initializer can set deconstructs (#712).
/// eqc hands a hand-written twin an initializer's members as a trailing configuration where the C# type has no
/// <c>Deconstruct</c> and has a public parameterless constructor, which every struct has, so a twin that takes its
/// arguments alone read the configuration as the next argument and the member was lost without a word:
/// <c>new ThemeBorder(1, color) { Overlay = true }</c> gave <c>Overlay</c> to <c>line</c>. A struct that deconstructs is
/// built from its arguments, and what the initializer sets is laid over the built value.
/// </summary>
public class AStructTakingAConfigurationDeconstructsTests
{
    private static bool TakesArguments(Type type) =>
        type.GetConstructors().Any(constructor => constructor.GetParameters().Length > 0);

    private static bool AnInitializerCanSet(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Any(property => property.SetMethod is { IsPublic: true })
        || type.GetFields(BindingFlags.Public | BindingFlags.Instance).Any(field => !field.IsInitOnly);

    [Fact]
    public void EveryVocabularyStruct_WithArgumentsAndSettableMembers_Deconstructs()
    {
        var structs = typeof(Border).Assembly.GetExportedTypes()
            .Where(type => type is { IsValueType: true, IsEnum: false } && TakesArguments(type) && AnInitializerCanSet(type))
            .ToList();

        // The set is read off the assembly, and holds what it is for.
        structs.Should().Contain([typeof(Border), typeof(ThemeBorder), typeof(BorderSide)]);
        structs.Where(type => !type.GetMethods(BindingFlags.Public | BindingFlags.Instance).Any(method => method.Name == "Deconstruct"))
            .Select(type => type.FullName)
            .Should().BeEmpty("eqc hands such a struct's twin its initializer as a configuration it does not take");
    }
}
