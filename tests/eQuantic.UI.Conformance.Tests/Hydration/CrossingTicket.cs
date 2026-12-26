using System;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class each construction of which draws a key of its own, on <see cref="CrossingTicketPage"/>.</summary>
public sealed class CrossingTicket
{
    private int _seen;

    public Guid Id { get; } = Guid.NewGuid();

    public void See() => _seen++;

    public string Said() => $"{Id} {_seen}";
}
