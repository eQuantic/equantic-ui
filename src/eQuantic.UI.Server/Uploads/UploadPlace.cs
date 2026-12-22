using System.Net;

namespace eQuantic.UI.Server;

/// <summary>
/// What weighing a creation answered: the place it holds, or the status and the reason it is refused
/// with. Closed: these two are every answer there is, and nothing outside this assembly adds a third.
/// One record with a nullable reservation beside a nullable refusal could hold both, or neither, and
/// its reader trusted the refusal to be there with a <c>!</c>.
/// </summary>
internal closed record UploadPlace
{
    /// <summary>The place the creation holds, counted against every limit until it is given back.</summary>
    public sealed record Held(UploadReservation Reservation) : UploadPlace;

    /// <summary>A limit the creation would pass: the status and the reason it is refused with, and whether
    /// the limit frees itself (the owner's unfinished uploads), so a page may wait for it instead of failing.</summary>
    public sealed record Refused(HttpStatusCode Status, string Reason, bool FreesItself = false) : UploadPlace;
}
