namespace eQuantic.UI.Design.Operations;

/// <summary>The engine's own operations, in the order the protocol lists them.</summary>
internal static class BuiltInOperations
{
    public static readonly Type[] Types =
    [
        typeof(InitializeOperation),
        typeof(DiagnoseOperation),
        typeof(CompileOperation),
        typeof(ClassifyOperation),
        typeof(InspectOperation),
        typeof(SetPropertyOperation),
        typeof(UnsetPropertyOperation),
        typeof(PaletteOperation),
        typeof(MoveChildOperation),
        typeof(ReorderChildOperation),
        typeof(MoveAcrossOperation),
        typeof(RemoveAtOperation),
        typeof(DuplicateChildOperation),
        typeof(RemoveChildOperation),
        typeof(InsertChildOperation),
        typeof(RenderNativeOperation),
        typeof(ThemeOperation),
    ];
}
