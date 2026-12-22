namespace eQuantic.UI.Tests;

/// <summary>
/// A value the member of a path took, refused by a value ABOVE it on the path (#2527): <c>BoxStyle.Collapsed</c> refuses
/// a diff that sets a border width or a gradient, which the diff itself takes. No app can write the member there, so the
/// suite asks no realizer about it.
/// </summary>
internal sealed class OwnerRefusedException(string owner, ArgumentException refusal)
    : ArgumentException($"{owner} refuses it: {refusal.Message}", refusal)
{
    /// <summary>The member above that refused the value.</summary>
    public string Owner { get; } = owner;
}
