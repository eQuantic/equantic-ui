namespace BenchBoard.Data;

/// <summary>One entry of the list on <c>/</c>.</summary>
public sealed record Item(int Id, string Name, ItemStatus Status)
{
    /// <summary>The same item, one step further: Todo, Doing, Done, then Todo again.</summary>
    public Item Toggled()
    {
        var next = Status == ItemStatus.Todo ? ItemStatus.Doing : Status == ItemStatus.Doing ? ItemStatus.Done : ItemStatus.Todo;
        return new Item(Id, Name, next);
    }
}
