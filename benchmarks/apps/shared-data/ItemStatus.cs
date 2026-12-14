namespace BenchBoard.Data;

/// <summary>Where an item of the list stands. A toggle moves it to the next one, and the last wraps to the first.</summary>
public enum ItemStatus
{
    Todo,
    Doing,
    Done,
}
