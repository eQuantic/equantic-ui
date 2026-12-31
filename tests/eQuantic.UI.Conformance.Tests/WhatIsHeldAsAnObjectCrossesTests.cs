using System.Net;
using eQuantic.UI.Conformance.Tests.Held;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A value a page holds as an <c>object</c>, or as an interface or a type parameter that says no more of it, is in the browser what it is in
/// .NET: its text, its type, what it equals and what a cast to its type reads (#3165). JSON has no place for its type, so a long arrived as a
/// text, an enum's member as its name in another casing and a pair as an array.
/// </summary>
public sealed class WhatIsHeldAsAnObjectCrossesTests(HeldApp app) : IClassFixture<HeldApp>
{
    public static TheoryData<string> Pages => [.. HeldRows.Pages.Keys, "Feeds", "Dogs"];

    [SkippableTheory]
    [MemberData(nameof(Pages))]
    public async Task AHeldValue_IsInTheBrowserWhatItIsInDotNet(string page)
    {
        JsExecutor.RequireBun();

        var (server, loaded, navigated) = await app.DrawnAsync(page);

        server.Should().HaveCount(HeldRows.Pages.TryGetValue(page, out var rows) ? rows.Sum(row => row.Lines.Count()) : server.Length, "the server draws every line")
            .And.NotBeEmpty();
        string.Join('\n', loaded).Should().Be(string.Join('\n', server), "a page that is loaded draws what the server drew");
        string.Join('\n', navigated).Should().Be(string.Join('\n', server), "and so does one a link leads to");
    }

    /// <summary>The list an action's argument is checked by is the list a held value's name is written from, so a value that joins it
    /// has its row here.</summary>
    [Fact]
    public void EachOfDotNetsValues_HasItsRow() =>
        HeldRows.Pages["Values"].Select(row => row.Name.ToLowerInvariant()).Should().BeEquivalentTo(
            ActionTypes.Values.Select(type => type switch
            {
                _ when type == typeof(long) => "long",
                _ when type == typeof(ulong) => "ulong",
                _ when type == typeof(int) => "int",
                _ when type == typeof(uint) => "uint",
                _ when type == typeof(short) => "short",
                _ when type == typeof(ushort) => "ushort",
                _ when type == typeof(float) => "float",
                _ when type == typeof(bool) => "bool",
                _ => type.Name.ToLowerInvariant(),
            }));

    [SkippableFact]
    public async Task WhatAnActionAnswersAsAnObject_IsWhatItIsInDotNet()
    {
        JsExecutor.RequireBun();

        app.DrawnAfter("Asked", "askOne", (await app.AnsweredAsync("Asked", "One")).Body).Should().Contain("one=[a, 9007199254740993] 9007199254740994");
        app.DrawnAfter("Asked", "askBag", (await app.AnsweredAsync("Asked", "Bag")).Body).Should().Contain("bag=2027 9007199254740994 System.Int64");
    }

    /// <summary>A type no code of the page names: the member stays out of the page and the log says which it is, whose name no visitor
    /// is sent.</summary>
    [SkippableFact]
    public async Task ATypeNoCodeOfThePageNames_StaysOnTheServer_AndSoDoesItsName()
    {
        JsExecutor.RequireBun();

        var (html, loaded, navigated) = await app.ServedAsync("Shut");
        var (status, body) = await app.AnsweredAsync("Asked", "Shut");

        html.Should().Contain("team.text=core");
        loaded.Should().Contain("core").And.NotContain("kept");
        status.Should().Be(HttpStatusCode.InternalServerError);
        foreach (var sent in new[] { html, loaded, navigated, body }) sent.Should().NotContain("Sealed").And.NotContain("oolong");
        app.Logged.Should().Contain(line => line.Contains("Shut._kept") && line.Contains("App.Sealed"))
            .And.Contain(line => line.Contains("App.Asked") && line.Contains("App.Sealed"));
    }
}
