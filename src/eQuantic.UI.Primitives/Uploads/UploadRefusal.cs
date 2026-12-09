namespace eQuantic.UI.Primitives;

/// <summary>
/// The rule of an <see cref="UploadPolicy"/> that refuses a file, as <see cref="UploadPolicy.RefusalOf"/>
/// answers it: a value, never a sentence. Whoever shows it says it in the page's culture, from the SDK's
/// catalogue (<c>SdkStrings.UploadRefused</c>), and the server answers a refused file with the same words,
/// so a policy is declared without a word of any language (#2026).
/// </summary>
public enum UploadRefusal
{
    /// <summary>The file's name ends in none of the extensions the policy names.</summary>
    Format,

    /// <summary>The file is larger than the policy's <see cref="UploadPolicy.MaxSize"/>.</summary>
    Size,
}
