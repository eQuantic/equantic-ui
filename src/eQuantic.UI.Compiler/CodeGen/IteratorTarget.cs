namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>What the <c>yield</c>s of the iterator being converted write to (<see cref="FunctionBody"/>).</summary>
/// <param name="Name">The array an iterator fills and returns, or the function an async one hands each item to.</param>
/// <param name="IsAsync">Whether it is that function, which a <c>yield return</c> waits on until the loop asks for the next item, or leaves (#2889).</param>
internal sealed record IteratorTarget(string Name, bool IsAsync);
