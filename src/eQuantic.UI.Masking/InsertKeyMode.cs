namespace eQuantic.UI.Masking;

/// <summary>
/// Whether a masked field inserts what is typed or types over what follows the caret: .NET's
/// <c>System.Windows.Forms.InsertKeyMode</c>, by its names (#1972). A phone has no Insert key, so a field that must be
/// overtyped there (a date) says <see cref="Overwrite"/>.
/// </summary>
public enum InsertKeyMode : byte
{
    /// <summary>Inserts, and the overwrite command switches it to overwrite and back.</summary>
    Default = 0,

    /// <summary>Always inserts, and refuses the overwrite command.</summary>
    Insert = 1,

    /// <summary>Always types over what follows the caret, and refuses the overwrite command.</summary>
    Overwrite = 2,
}
