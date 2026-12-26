using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members a component's own code writes on the SERVER, so what the document says of one is what was
/// loaded, and not what the component's parent handed it.
/// <para>
/// That code is its prefetch, any other method that stays on the server (<see cref="PlainClassModule.IsServerOnly"/>), and the methods of the component they
/// call (<see cref="MemberWrites"/>). A prefetch declared where the compilation holds no source may write
/// any member.
/// </para>
/// </summary>
internal sealed class ServerWrites
{
    private const string Prefetch = "PrefetchAsync";

    private readonly MemberWrites _writes;

    /// <param name="chain">The component and its app-declared bases.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public ServerWrites(ComponentChain chain, Compilation compilation)
    {
        _writes = new MemberWrites(chain, compilation);
        var onTheServer = chain.Types.SelectMany(type => type.GetMembers()).OfType<IMethodSymbol>()
            .Where(method => IsPrefetch(method) || PlainClassModule.IsServerOnly(method)).ToList();
        foreach (var method in onTheServer) _writes.Read(method);
        _writes.MayWriteAny |= !onTheServer.Any(IsPrefetch);
    }

    /// <summary>What the code that was read does to the objects the component's members hold.</summary>
    public IReadOnlyList<HeldWork> Work => _writes.Work;

    /// <summary>Whether the component is handed on to code that was not read, which may do anything to what it holds.</summary>
    public bool MayWriteAny => _writes.MayWriteAny;

    /// <summary>Whether the code that was read writes <paramref name="member"/>.</summary>
    public bool Writes(ISymbol member) => _writes.Writes(member);

    /// <summary>Whether <paramref name="member"/> is written, or may be by code that was not read.</summary>
    public bool MayWrite(ISymbol member) => _writes.MayWrite(member);

    /// <summary>Whether <paramref name="method"/> is the prefetch, which the server alone runs.</summary>
    internal static bool IsPrefetch(IMethodSymbol method) =>
        method.Name == Prefetch || method.ExplicitInterfaceImplementations.Any(contract => contract.Name == Prefetch);
}
