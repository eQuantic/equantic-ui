namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A member a setter of another marks, both on the wire, on <see cref="CrossingGivenPage"/>.</summary>
public sealed class CrossingProfile
{
    private string _name = "";

    public bool IsDirty { get; private set; }

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            IsDirty = true;
        }
    }

    public void Load(string name) => _name = name;

    public string Said() => $"{Name} {IsDirty}";
}
