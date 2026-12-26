namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose setter works out another field from the value it takes, on <see cref="CrossingKeptPage"/>.</summary>
public sealed class CrossingDraft
{
    private string _owner = "";
    private bool _isDirty;

    public string Owner
    {
        get => _owner;
        set
        {
            _owner = value;
            _isDirty = value.Length > 0;
        }
    }

    public bool NeedsSave() => _isDirty;
}
