namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where the code being converted runs, which says how it reads a primary constructor's parameter. C# keeps one
/// that a member reads as state of the instance, and every other one only while the constructor runs.
/// </summary>
internal enum ConstructorPhase
{
    /// <summary>In a member's body: the parameter is the state the instance holds, <c>this.name</c>.</summary>
    None,

    /// <summary>In the constructor before its base's, where JavaScript has no <c>this</c> to read: the parameter
    /// itself, which the constructor stores once the base returns.</summary>
    BeforeTheBase,

    /// <summary>In the constructor where the instance stands: the state it holds, so an initializer that steps the
    /// parameter steps what the members read, and the parameter itself where no member reads it.</summary>
    OnTheInstance,
}
