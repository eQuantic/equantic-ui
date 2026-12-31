using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A page waits for an upload's end with an await (#3388). It heard an upload's changes through a listener
/// alone, which client code cannot turn into something to await, so an app asked for the state ten times a
/// second until it moved.
/// <para>
/// The wait is written once, in the vocabulary, over the state and the subscription each target realizes, and
/// this holds it over a target that moves when it is told. The browser's twin answers the same in
/// <c>upload.spec.ts</c>, and a page of the sample awaits one in <c>uploads.spec.ts</c>.
/// </para>
/// </summary>
public sealed class UploadWaitForEndTests
{
    private static readonly UploadPolicy Models = new("models", [new FileFilter("3D models", "stl")], 1024);

    [Fact]
    public async Task ACompletedUpload_AnswersTheUploadedFile()
    {
        var upload = new ToldUpload();
        var waiting = upload.WaitForEndAsync();
        upload.Become(UploadState.Sending);
        waiting.IsCompleted.Should().BeFalse();

        upload.Become(UploadState.Completed);
        (await waiting).Should().BeSameAs(upload.Result).And.NotBeNull();
        upload.Listeners.Should().Be(0, "the wait hears nothing more of an upload that has ended");
    }

    [Theory]
    [InlineData(UploadState.Failed)]
    [InlineData(UploadState.Cancelled)]
    public async Task AnUploadThatEndedOtherwise_AnswersNull(UploadState end)
    {
        var upload = new ToldUpload();
        var waiting = upload.WaitForEndAsync();
        upload.Become(end);
        (await waiting).Should().BeNull();
    }

    [Fact]
    public async Task APausedUpload_HasNotEnded()
    {
        var upload = new ToldUpload();
        var waiting = upload.WaitForEndAsync();
        upload.Become(UploadState.Paused);
        await Task.Delay(20);
        waiting.IsCompleted.Should().BeFalse();

        upload.Become(UploadState.Sending);
        upload.Become(UploadState.Completed);
        (await waiting).Should().NotBeNull();
    }

    [Fact]
    public async Task TheToken_EndsTheWait_AndNotTheUpload()
    {
        var upload = new ToldUpload();
        using var source = new CancellationTokenSource();
        var waiting = upload.WaitForEndAsync(source.Token);
        await source.CancelAsync();

        await waiting.Invoking(task => task).Should().ThrowAsync<OperationCanceledException>();
        upload.State.Should().Be(UploadState.Waiting);
        upload.Listeners.Should().Be(0);
    }

    [Fact]
    public async Task AnUploadThatHasEnded_AnswersAtOnce_WhateverTheTokenSays()
    {
        var upload = new ToldUpload();
        upload.Become(UploadState.Completed);
        (await upload.WaitForEndAsync(new CancellationToken(canceled: true))).Should().BeSameAs(upload.Result);
    }

    /// <summary>A target that sends on a thread of its own can end between the state the wait reads and the
    /// listener it adds, which hears only what comes after it.</summary>
    [Fact]
    public async Task AnUploadThatEndsAsTheWaitBegins_IsNotWaitedForForever()
    {
        var upload = new ToldUpload { EndsWhenListenedTo = true };
        (await upload.WaitForEndAsync().WaitAsync(TimeSpan.FromSeconds(10))).Should().NotBeNull();
    }

    private sealed class ToldUpload() : Upload(new Model(), Models)
    {
        private readonly List<Action<Upload>> _listeners = [];
        private readonly UploadedFile _uploaded = new("id", "bracket.stl", "model/stl", 3, "models");
        private UploadState _state = UploadState.Waiting;

        public bool EndsWhenListenedTo { get; init; }

        public int Listeners => _listeners.Count;

        public override UploadState State => _state;

        public override long Sent => 0;

        public override string? Error => null;

        public override UploadedFile? Result => _state == UploadState.Completed ? _uploaded : null;

        public void Become(UploadState state)
        {
            _state = state;
            foreach (var listener in _listeners.ToArray()) listener(this);
        }

        public override void Pause() => Become(UploadState.Paused);

        public override void Resume() => Become(UploadState.Sending);

        public override void Cancel() => Become(UploadState.Cancelled);

        public override IDisposable Subscribe(Action<Upload> onChanged)
        {
            if (EndsWhenListenedTo) _state = UploadState.Completed;
            _listeners.Add(onChanged);
            return new Subscription(() => _listeners.Remove(onChanged));
        }
    }

    private sealed class Subscription(Action end) : IDisposable
    {
        public void Dispose() => end();
    }

    private sealed class Model() : PickedFile("bracket.stl", "model/stl", 3)
    {
        public override ValueTask<byte[]> ReadAllBytesAsync(CancellationToken cancellationToken = default) => new([1, 2, 3]);

        public override ValueTask<string> ReadAllTextAsync(CancellationToken cancellationToken = default) => new("");
    }
}
