namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>A value that hands itself by reference, and takes one that may be itself (#2652).</summary>
public struct EmittedMeter
{
    public int Value;
    public int Seen;

    public EmittedMeter(int value) { Value = value; Seen = 0; }

    public void Deconstruct(out int value, out int next) { value = Value; next = Value + 1; }

    public void Both(ref EmittedMeter other) { Value++; other.Value += 10; Value++; }

    public void Refill() => EmittedReferences.Fill(out this);

    public int Raise() => EmittedReferences.Raise(ref this, Value++) + Value;
}
