using System.Text.Json;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests;

public sealed class WireRecorderTests
{
    private static void Feed(WireRecorder recorder, string method, string json)
    {
        using var document = JsonDocument.Parse(json);
        recorder.Receive(method, document.RootElement.Clone());
    }

    [Fact]
    public void ARedirectHopIsRecordedWithItsOwnStatusAndSizeBeforeTheResponseItLedTo()
    {
        var recorder = new WireRecorder();

        Feed(recorder, "Network.requestWillBeSent", """
            {"requestId": "7", "type": "Document", "request": {"url": "https://app.localhost/old"}}
            """);
        Feed(recorder, "Network.requestWillBeSent", """
            {"requestId": "7", "type": "Document", "request": {"url": "https://app.localhost/"},
             "redirectResponse": {"status": 307, "protocol": "h2", "encodedDataLength": 180,
                                  "headers": {"location": "/", "Content-Encoding": "gzip"}}}
            """);
        Feed(recorder, "Network.responseReceived", """
            {"requestId": "7", "response": {"status": 200, "protocol": "h2", "headers": {"content-encoding": "br"}}}
            """);
        Feed(recorder, "Network.loadingFinished", """{"requestId": "7", "encodedDataLength": 5120}""");

        var (requests, webSocketBytes) = recorder.Snapshot();

        Assert.Equal(
            [
                new RequestRecord("https://app.localhost/old", 307, "gzip", "h2", 180, "Document"),
                new RequestRecord("https://app.localhost/", 200, "br", "h2", 5120, "Document"),
            ],
            requests);
        Assert.Equal(0, webSocketBytes);
    }

    [Fact]
    public void ARequestWithoutARedirectIsOneRecordOfTheBytesItsLoadingFinishedWith()
    {
        var recorder = new WireRecorder();

        Feed(recorder, "Network.requestWillBeSent", """
            {"requestId": "9", "type": "Script", "request": {"url": "https://app.localhost/app.js"}}
            """);
        Feed(recorder, "Network.responseReceived", """
            {"requestId": "9", "response": {"status": 200, "protocol": "h2", "headers": {}}}
            """);
        // Nothing is recorded before the load finishes: the encoded size is only known then.
        Assert.Empty(recorder.Snapshot().Requests);
        Feed(recorder, "Network.loadingFinished", """{"requestId": "9", "encodedDataLength": 2048}""");

        Assert.Equal([new RequestRecord("https://app.localhost/app.js", 200, null, "h2", 2048, "Script")], recorder.Snapshot().Requests);
    }
}
