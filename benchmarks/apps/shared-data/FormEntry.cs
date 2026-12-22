namespace BenchBoard.Data;

/// <summary>What the form on <c>/form</c> holds: seven text fields and the terms checkbox.</summary>
public sealed record FormEntry(
    string Name,
    string Email,
    string Age,
    string City,
    string Country,
    string Company,
    string Message,
    bool Terms);
