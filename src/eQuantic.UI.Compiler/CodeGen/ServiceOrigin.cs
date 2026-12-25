namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>Where a value that stands in a service's place can come from (<see cref="ServiceOrigins"/>): each of them, where the
/// code gives it more than one.</summary>
[Flags]
internal enum ServiceOrigin
{
    /// <summary>Nowhere: code that gives no value, as a <c>throw</c> does.</summary>
    None = 0,

    /// <summary>Null, which hands no service over.</summary>
    Null = 1,

    /// <summary>The container handed it, for this very service.</summary>
    Container = 2,

    /// <summary>The build cannot tell: a public method's parameter, a member another type may write.</summary>
    Unknown = 4,

    /// <summary>The code made it, or the container handed it for another service, which is another object.</summary>
    Other = 8,
}
