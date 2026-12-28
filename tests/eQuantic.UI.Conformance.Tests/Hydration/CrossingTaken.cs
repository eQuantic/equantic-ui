using System;
using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>What <see cref="CrossingTakenPage"/>'s action was handed, answered as it came.</summary>
public sealed record CrossingTaken(DateOnly Day, TimeOnly At, HashSet<DateOnly> Off, SortedSet<int> Ranks, Queue<long> Waiting,
    LinkedList<string> Walk, SortedDictionary<string, decimal> Prices, IReadOnlyList<DateOnly> Days, IReadOnlyDictionary<int, string> Names,
    int[,] Grid, ISet<int> Seats, IReadOnlyCollection<long> Some, SortedList<string, TimeSpan> Places, Uri Home, Version Running);
