using Xunit;

namespace eQuantic.UI.Testing.Tests;

/// <summary>
/// The classes that draw <c>tests/HydrationSite</c> draw one page at a time (#2283). Each class starts a site of its own,
/// and the first page a cold site serves on a Windows runner took about 10 seconds alone; two cold sites drawing at
/// once took the first draw of each past HydrationAssert's minute, measured on the runner (the page 22 to 26 seconds,
/// each module about 11), while the same class drawing alone passed. Draws run in sequence, as each one's deadline
/// assumes.
/// </summary>
[CollectionDefinition(nameof(HydrationSiteDrawsCollection))]
public sealed class HydrationSiteDrawsCollection;
