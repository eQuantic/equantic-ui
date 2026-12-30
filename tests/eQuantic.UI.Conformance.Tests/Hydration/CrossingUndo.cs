using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>The steps a page may take back, the last one on top, and the ones it took back (#3183).</summary>
public sealed record CrossingUndo(Stack<string> Steps, List<Stack<int>> Taken);
