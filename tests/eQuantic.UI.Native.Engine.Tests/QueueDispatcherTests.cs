using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

public sealed class QueueDispatcherTests
{
    [Fact]
    public async Task WhatIsPostedWhileItDrains_RunsOnce()
    {
        const int posters = 4, each = 50_000;
        var dispatcher = new QueueDispatcher();
        var ran = 0;
        var posting = Task.WhenAll(Enumerable.Range(0, posters).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < each; i++) dispatcher.Post(() => ran++);
        })));

        while (!posting.IsCompleted) dispatcher.Drain();
        await posting;
        dispatcher.Drain();

        ran.Should().Be(posters * each);
        dispatcher.Count.Should().Be(0);
    }
}
