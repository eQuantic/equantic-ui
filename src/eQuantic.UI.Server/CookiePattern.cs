namespace eQuantic.UI.Server;

/// <summary>
/// A cookie's name, or a family of names when it ends in <c>*</c> (<c>"_ga_*"</c> covers <c>_ga_ABC123</c>). Cookie names
/// are compared as written, case and all, as browsers send them back (RFC 6265, section 5.4).
/// </summary>
internal readonly record struct CookiePattern(string Text)
{
    private bool IsFamily => Text.EndsWith('*');

    private string Stem => IsFamily ? Text[..^1] : Text;

    /// <summary>Whether a cookie named <paramref name="name"/> is this one, or one of this family.</summary>
    public bool Covers(string name) =>
        IsFamily ? name.StartsWith(Stem, StringComparison.Ordinal) : name.Equals(Text, StringComparison.Ordinal);

    /// <summary>Whether some cookie's name is covered by both this and <paramref name="other"/>.</summary>
    public bool Overlaps(CookiePattern other) => (IsFamily, other.IsFamily) switch
    {
        (false, false) => Text.Equals(other.Text, StringComparison.Ordinal),
        (false, true) => other.Covers(Text),
        (true, false) => Covers(other.Text),
        (true, true) => Stem.StartsWith(other.Stem, StringComparison.Ordinal)
            || other.Stem.StartsWith(Stem, StringComparison.Ordinal),
    };

    public override string ToString() => Text;
}
