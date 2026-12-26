namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>What a value loses on the wire (<see cref="KeptState"/>).</summary>
internal enum KeptReason
{
    /// <summary>Its type is of the app's source, and keeps fields nothing it shows answers with.</summary>
    Hides,

    /// <summary>It is held as an interface or an abstract class of the app's, and the wire does not say which class it is.</summary>
    Unnamed,

    /// <summary>It is held as a class others derive from and override, and the wire does not say which of them it is.</summary>
    Derived,

    /// <summary>It is a collection of the app's own, which the wire carries as the list of its items.</summary>
    Listed,
}
