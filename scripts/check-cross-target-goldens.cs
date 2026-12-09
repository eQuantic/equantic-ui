// The web and Photon draw Cura's azulejo alike (#1938): one golden, two targets.
//
// The scenes are written once, in samples/DefaultUIDashboard/Screens/Azulejo.cs. The native tests draw them through
// Photon's Reference backend into PNGs at a scale of 2 (AzulejoGoldenTests), and Photon is held to those PNGs as to
// every golden. This holds the BROWSER to the same PNGs: it serves the dashboard, opens /azulejo in a headless Chrome
// over the DevTools protocol at a device scale of 2, photographs each scene by its id, and compares.
//
//   fade-probe    a white box under every kind of mask, radial masks centred outside their box included. The page
//                 draws it over black, so the browser's red channel is the mask (the browsers blend sRGB-encoded
//                 values, so white at a over black is a), and the PNG, drawn on nothing, holds it as alpha. Compared at every pixel within 2/255: the browsers draw the
//                 geometry within 0.5 and the stop rules within 0.95 (measured), the Reference within 1.
//   azulejo-hero  the hero's field over Cura's cream, every channel. Within 4/255 at 99% of pixels, the bound the
//                 design recorded while Photon still blended in linear light (#1953): both targets blend the encoded
//                 values now, and Chrome is 0.07% of the pixels beyond 4 and 0.22% beyond 2. At any pixel within the
//                 edge bound below, measured on the antialiased edges of the tile's circles, where two rasterizers
//                 differ.
//   the slabs     azulejo-quote, azulejo-pre-registration and azulejo-get-started, each on the cream, every channel, as
//                 the hero: a faint white over a dark ground, which both targets blend in the same space (#1953). The
//                 goldens Photon drew while it blended in linear light were up to 55/255 from Chrome, 7% to 29% of the
//                 pixels beyond 4. At any pixel within the slab's edge bound, measured on the arc of a slab's rounded
//                 corner.
//
// A scene that does not match fails the run, naming the scene, its worst pixel and where the browser's picture and an
// amplified diff were written.
//
// usage: dotnet run scripts/check-cross-target-goldens.cs [-- --out <dir>] [--url <base>]
//   --url    compare a dashboard already served there instead of starting one
//   --out    where the pictures go on a failure (default obj/cross-target-goldens)
// Needs Google Chrome (EQ_CHROME names another one) and the dashboard built (dotnet build samples/DefaultUIDashboard).
#:property PublishAot=false
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

// The device scale both targets draw the scenes at.
const int DeviceScale = 2;
// fade-probe: the mask, at every pixel.
const int ProbeTolerance = 2;
// azulejo-hero: the blending spaces' 3 and the PNG's 1, at 99% of pixels...
const int HeroTolerance = 4;
const double HeroShare = 0.99;
// ...and at any pixel, the antialiased edges of the tile's circles, where two rasterizers differ: the worst measured on
// the first run was 7/255 in Chrome 157 and 5/255 in Firefox 159, on Apple silicon, so 8 leaves one step of rounding to
// the next browser (the design allowed up to 24).
const int HeroEdge = 8;
// ...and a slab's, the arc of its rounded corner, where Chrome's coverage and Photon's differ most near 45 degrees: the
// worst measured was 10/255 in Chrome 157, on the quote's top end corner, so 11 leaves one step of rounding.
const int SlabEdge = 11;
// A viewport tall enough for the whole page, so no scroller moves a scene and every scene is on the surface the capture
// reads: a scene past its bottom is photographed as the page's ground, so that is a failure of its own.
const int ViewportWidth = 1600;
const int ViewportHeight = 4000;
// The slabs, each held as the hero is, with its own edge bound.
string[] Slabs = ["azulejo-quote", "azulejo-pre-registration", "azulejo-get-started"];

string? url = null;
string? outDir = null;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--url" when i + 1 < args.Length: url = args[++i].TrimEnd('/'); break;
        case "--out" when i + 1 < args.Length: outDir = Path.GetFullPath(args[++i]); break;
        default:
            Console.Error.WriteLine($"check-cross-target-goldens: unknown argument {args[i]}");
            return 2;
    }
}

var root = Environment.CurrentDirectory;
while (!File.Exists(Path.Combine(root, "eQuantic.UI.sln")))
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("run this from inside the repository");
outDir ??= Path.Combine(root, "obj", "cross-target-goldens");
var goldens = Path.Combine(root, "tests", "eQuantic.UI.Native.Engine.Tests", "Goldens");

var scratch = Directory.CreateTempSubdirectory("cross-target-").FullName;
var serverSaid = new ConcurrentQueue<string>();
Process? server = null;
Process? chrome = null;
Cdp? page = null;
var failures = new List<string>();

try
{
    if (url is null)
    {
        var port = FreePort();
        url = $"http://127.0.0.1:{port}";
        server = Serve(port);
    }
    await WaitForAnswer($"{url}/azulejo", TimeSpan.FromMinutes(3));

    (chrome, page) = await OpenBrowser();
    // The viewport, at the device scale the PNGs were drawn at.
    await page.Send("Emulation.setDeviceMetricsOverride", new { width = ViewportWidth, height = ViewportHeight, deviceScaleFactor = DeviceScale, mobile = false });
    await page.Send("Page.enable");
    await page.Send("Page.navigate", new { url = $"{url}/azulejo" });
    var scenes = string.Join(" && ", new[] { "fade-probe", "azulejo-hero" }.Concat(Slabs)
        .Select(scene => $"!!document.getElementById('{scene}')"));
    await Until(async () => await page.Evaluate($"document.readyState === 'complete' && {scenes}")
        is JsonValue loaded && loaded.GetValue<bool>(), TimeSpan.FromMinutes(1), "/azulejo did not load");
    // Two frames after the load, so what the page drew is on the surface the capture reads.
    await page.Evaluate("new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done(true))))", awaitPromise: true);

    var probe = await Photograph(page, "fade-probe");
    Compare("fade-probe", probe, Golden("fade-probe"), alpha: true, edge: ProbeTolerance);
    var hero = await Photograph(page, "azulejo-hero");
    Compare("azulejo-hero", hero, Golden("azulejo-hero"), alpha: false, edge: HeroEdge);
    foreach (var slab in Slabs)
        Compare(slab, await Photograph(page, slab), Golden(slab), alpha: false, edge: SlabEdge);
}
catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or HttpRequestException)
{
    failures.Add(ex.Message + (serverSaid.IsEmpty ? "" : $" The server said: {string.Join(" | ", serverSaid.TakeLast(8))}"));
}
finally
{
    if (page is not null) await page.DisposeAsync();
    Stop(chrome);
    Stop(server);
    try { Directory.Delete(scratch, recursive: true); } catch (IOException) { }
}

if (failures.Count == 0) return 0;
foreach (var failure in failures) Console.WriteLine($"::error::{failure}");
return 1;

// ---- the comparison --------------------------------------------------------------------------

Image Golden(string scene)
{
    var path = Path.Combine(goldens, scene + ".png");
    if (!File.Exists(path))
        throw new InvalidOperationException($"{scene}: no golden at {path}. AzulejoGoldenTests writes it (EQ_UPDATE_GOLDENS=1).");
    return Png.Decode(File.ReadAllBytes(path));
}

// The scene's element, photographed at its own rectangle. A scene placed on a fraction of a pixel would be compared
// half a pixel off, which says nothing about the mask, so that is a failure of its own.
async Task<Image> Photograph(Cdp cdp, string scene)
{
    var box = (await cdp.Evaluate($"(() => {{ const r = document.getElementById('{scene}').getBoundingClientRect(); return [r.x, r.y, r.width, r.height]; }})()"))!
        .AsArray().Select(v => v!.GetValue<double>()).ToArray();
    if (box.Any(v => Math.Abs(v - Math.Round(v)) > 1e-6))
        throw new InvalidOperationException($"{scene}: the page placed it at ({string.Join(", ", box)}), not on whole pixels");
    if (box[0] < 0 || box[1] < 0 || box[0] + box[2] > ViewportWidth || box[1] + box[3] > ViewportHeight)
        throw new InvalidOperationException($"{scene}: the page placed it at ({string.Join(", ", box)}), past the "
            + $"{ViewportWidth}x{ViewportHeight} viewport the capture reads");
    var shot = await cdp.Send("Page.captureScreenshot", new
    {
        format = "png",
        fromSurface = true,
        clip = new { x = box[0], y = box[1], width = box[2], height = box[3], scale = 1 },
    });
    return Png.Decode(Convert.FromBase64String(shot["data"]!.GetValue<string>()));
}

void Compare(string scene, Image web, Image golden, bool alpha, int edge)
{
    if ((web.Width, web.Height) != (golden.Width, golden.Height))
    {
        failures.Add($"{scene}: the browser drew {web.Width}x{web.Height}, the golden is {golden.Width}x{golden.Height}");
        return;
    }

    var worst = 0;
    var worstAt = 0;
    var beyond = 0;
    var diff = new byte[web.Rgba.Length];
    for (var i = 0; i < web.Rgba.Length; i += 4)
    {
        var d = 0;
        if (alpha)
            d = Math.Abs(web.Rgba[i] - golden.Rgba[i + 3]);
        else
            for (var c = 0; c < 3; c++) d = Math.Max(d, Math.Abs(web.Rgba[i + c] - golden.Rgba[i + c]));
        if (d > worst) (worst, worstAt) = (d, i / 4);
        if (d > (alpha ? ProbeTolerance : HeroTolerance)) beyond++;
        var shown = (byte)Math.Min(255, d * 8);
        (diff[i], diff[i + 1], diff[i + 2], diff[i + 3]) = (shown, shown, shown, 255);
    }

    var pixels = web.Rgba.Length / 4;
    var share = beyond / (double)pixels;
    var (x, y) = (worstAt % web.Width, worstAt / web.Width);
    var said = alpha
        ? $"the mask {web.Rgba[worstAt * 4]} in the browser, {golden.Rgba[worstAt * 4 + 3]} in the golden"
        : $"rgb({web.Rgba[worstAt * 4]}, {web.Rgba[worstAt * 4 + 1]}, {web.Rgba[worstAt * 4 + 2]}) in the browser, "
          + $"rgb({golden.Rgba[worstAt * 4]}, {golden.Rgba[worstAt * 4 + 1]}, {golden.Rgba[worstAt * 4 + 2]}) in the golden";
    var measured = $"{scene}: worst {worst}/255 at ({x}, {y}), {said}; {beyond} of {pixels} pixels ({share:P2}) beyond "
        + $"{(alpha ? ProbeTolerance : HeroTolerance)}/255";

    var fails = alpha ? worst > ProbeTolerance : share > 1 - HeroShare || worst > edge;
    if (!fails)
    {
        Console.WriteLine(measured);
        return;
    }

    Directory.CreateDirectory(outDir);
    var webPath = Path.Combine(outDir, scene + ".browser.png");
    var diffPath = Path.Combine(outDir, scene + ".diff.png");
    File.WriteAllBytes(webPath, Png.Encode(web.Width, web.Height, web.Rgba));
    File.WriteAllBytes(diffPath, Png.Encode(web.Width, web.Height, diff));
    var bound = alpha
        ? $"the mask within {ProbeTolerance}/255 at every pixel"
        : $"within {HeroTolerance}/255 at {HeroShare:P0} of pixels and {edge}/255 at any";
    failures.Add($"{measured}, where it must be {bound}. The browser's picture: {webPath}; the diff (x8): {diffPath}");
}

// ---- the server and the browser ---------------------------------------------------------------

Process Serve(int port)
{
    var start = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = root,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    foreach (var argument in new[] { "run", "--project", "samples/DefaultUIDashboard", "--no-build", "--no-launch-profile" })
        start.ArgumentList.Add(argument);
    // As it ships: no hot reload, whose stream would keep the page busy.
    start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
    start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
    var process = Process.Start(start) ?? throw new InvalidOperationException("the dashboard did not start");
    process.OutputDataReceived += (_, e) => { if (e.Data is { } text) serverSaid.Enqueue(text); };
    process.ErrorDataReceived += (_, e) => { if (e.Data is { } text) serverSaid.Enqueue(text); };
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    return process;
}

async Task WaitForAnswer(string address, TimeSpan limit)
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    await Until(async () =>
    {
        if (server is { HasExited: true })
            throw new InvalidOperationException($"the dashboard exited with code {server.ExitCode} before it answered");
        try { return (await http.GetAsync(address)).StatusCode == HttpStatusCode.OK; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return false; }
    }, limit, $"{address} did not answer");
}

async Task<(Process, Cdp)> OpenBrowser()
{
    var executable = Environment.GetEnvironmentVariable("EQ_CHROME")
        ?? (OperatingSystem.IsMacOS() ? "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" : "google-chrome");
    var profile = Path.Combine(scratch, "chrome");
    var start = new ProcessStartInfo(executable) { RedirectStandardError = true, RedirectStandardOutput = true };
    // sRGB as the output's colour space, whatever display the machine has: the PNG is sRGB.
    foreach (var argument in new[] { "--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}",
        "--no-first-run", "--no-default-browser-check", "--hide-scrollbars", "--force-color-profile=srgb",
        $"--window-size={ViewportWidth},{ViewportHeight}", "about:blank" })
        start.ArgumentList.Add(argument);
    var process = Process.Start(start) ?? throw new InvalidOperationException($"{executable} did not start");
    // Until it is handed back, the browser is this method's to stop: a failure on the way (DevTools never listening,
    // no page target yet, a refused socket) left it running, holding the scratch folder, since the caller's finally
    // only stops what it was handed.
    try
    {
        process.ErrorDataReceived += (_, _) => { };
        process.OutputDataReceived += (_, _) => { };
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();
        // Chrome writes the port it took to its profile once DevTools listens.
        var portFile = Path.Combine(profile, "DevToolsActivePort");
        await Until(() => Task.FromResult(File.Exists(portFile) && File.ReadAllLines(portFile).Length > 0),
            TimeSpan.FromSeconds(30), "Chrome did not open DevTools");
        var devtools = int.Parse(File.ReadAllLines(portFile)[0], CultureInfo.InvariantCulture);
        using var http = new HttpClient();
        var targets = JsonNode.Parse(await http.GetStringAsync($"http://127.0.0.1:{devtools}/json/list"))!.AsArray();
        var socket = targets.First(t => t!["type"]!.GetValue<string>() == "page")!["webSocketDebuggerUrl"]!.GetValue<string>();
        return (process, await Cdp.Connect(new Uri(socket)));
    }
    catch
    {
        Stop(process);
        throw;
    }
}

static async Task Until(Func<Task<bool>> condition, TimeSpan limit, string failure)
{
    var clock = Stopwatch.StartNew();
    while (!await condition())
    {
        if (clock.Elapsed > limit) throw new TimeoutException($"{failure} in {limit.TotalSeconds:F0}s");
        await Task.Delay(100);
    }
}

static int FreePort()
{
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    var free = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    return free;
}

static void Stop(Process? process)
{
    if (process is null) return;
    try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
    catch (InvalidOperationException) { }
    process.WaitForExit(10_000);
    process.Dispose();
}

/// <summary>A picture: its size and its pixels as 8-bit RGBA, row after row.</summary>
sealed record Image(int Width, int Height, byte[] Rgba);

/// <summary>
/// The PNGs this check reads and writes: 8-bit truecolour, with or without alpha, as the Reference backend's goldens
/// (RGBA) and Chrome's captures (RGB) are, any of the five scanline filters, and RGBA written unfiltered.
/// </summary>
static class Png
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static Image Decode(byte[] png)
    {
        if (png.Length < 8 || !png.AsSpan(0, 8).SequenceEqual(Signature)) throw new InvalidDataException("not a PNG");
        int width = 0, height = 0, channels = 0;
        using var compressed = new MemoryStream();
        for (var at = 8; at + 8 <= png.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(at));
            var type = Encoding.ASCII.GetString(png, at + 4, 4);
            var data = png.AsSpan(at + 8, length);
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(data);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                channels = data[9] switch { 2 => 3, 6 => 4, _ => 0 };
                if (data[8] != 8 || channels == 0 || data[12] != 0)
                    throw new InvalidDataException($"a PNG of depth {data[8]}, colour type {data[9]}, interlace {data[12]}: only 8-bit RGB or RGBA");
            }
            else if (type == "IDAT") compressed.Write(data);
            else if (type == "IEND") break;
            at += 12 + length;
        }

        using var inflated = new MemoryStream();
        compressed.Position = 0;
        using (var zlib = new ZLibStream(compressed, CompressionMode.Decompress)) zlib.CopyTo(inflated);
        var raw = inflated.ToArray();
        var stride = width * channels;
        var rows = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            var filter = raw[y * (stride + 1)];
            var line = raw.AsSpan(y * (stride + 1) + 1, stride);
            for (var x = 0; x < stride; x++)
            {
                int left = x >= channels ? rows[y * stride + x - channels] : 0;
                int up = y > 0 ? rows[(y - 1) * stride + x] : 0;
                int corner = x >= channels && y > 0 ? rows[(y - 1) * stride + x - channels] : 0;
                rows[y * stride + x] = (byte)(line[x] + filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, corner),
                    _ => throw new InvalidDataException($"scanline filter {filter}"),
                });
            }
        }
        if (channels == 4) return new Image(width, height, rows);
        var rgba = new byte[width * height * 4];
        for (var p = 0; p < width * height; p++)
            (rgba[p * 4], rgba[p * 4 + 1], rgba[p * 4 + 2], rgba[p * 4 + 3]) = (rows[p * 3], rows[p * 3 + 1], rows[p * 3 + 2], 255);
        return new Image(width, height, rgba);
    }

    public static byte[] Encode(int width, int height, byte[] rgba)
    {
        using var output = new MemoryStream();
        output.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        (header[8], header[9]) = (8, 6);
        Chunk(output, "IHDR", header);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
            for (var y = 0; y < height; y++)
            {
                zlib.WriteByte(0);
                zlib.Write(rgba, y * width * 4, width * 4);
            }
        Chunk(output, "IDAT", compressed.ToArray());
        Chunk(output, "IEND", []);
        return output.ToArray();
    }

    private static int Paeth(int a, int b, int c)
    {
        var p = a + b - c;
        var (pa, pb, pc) = (Math.Abs(p - a), Math.Abs(p - b), Math.Abs(p - c));
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static void Chunk(Stream output, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        output.Write(length);
        var typed = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        output.Write(typed);
        var crc = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(typed));
        output.Write(crc);
    }

    private static uint Crc32(byte[] bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return ~crc;
    }
}

/// <summary>
/// Enough of the DevTools Protocol to drive one page: a command and its answer. The same client
/// <c>measure-edit-to-view.cs</c> carries: a file-based program on the SDK <c>global.json</c> allows reads one file.
/// </summary>
sealed class Cdp : IAsyncDisposable
{
    private readonly ClientWebSocket _socket = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonNode>> _pending = new();
    private readonly CancellationTokenSource _closing = new();
    private Task? _reading;
    private int _next;

    public static async Task<Cdp> Connect(Uri endpoint)
    {
        var cdp = new Cdp();
        await cdp._socket.ConnectAsync(endpoint, CancellationToken.None);
        cdp._reading = cdp.Read();
        return cdp;
    }

    public async Task<JsonNode> Send(string method, object? parameters = null)
    {
        var id = Interlocked.Increment(ref _next);
        var answer = new TaskCompletionSource<JsonNode>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = answer;
        var message = JsonSerializer.SerializeToUtf8Bytes(new { id, method, @params = parameters ?? new { } });
        await _socket.SendAsync(message, WebSocketMessageType.Text, true, CancellationToken.None);
        var result = await answer.Task.WaitAsync(TimeSpan.FromSeconds(60));
        if (result["error"] is { } error) throw new InvalidOperationException($"{method}: {error.ToJsonString()}");
        return result["result"]!;
    }

    /// <summary>The value an expression evaluates to in the page's current document, its promise awaited when asked.</summary>
    public async Task<JsonNode?> Evaluate(string expression, bool awaitPromise = false) =>
        (await Send("Runtime.evaluate", new { expression, returnByValue = true, awaitPromise }))["result"]?["value"];

    private async Task Read()
    {
        var buffer = new byte[1 << 16];
        var message = new MemoryStream();
        try
        {
            while (_socket.State == WebSocketState.Open)
            {
                var received = await _socket.ReceiveAsync(buffer, _closing.Token);
                if (received.MessageType == WebSocketMessageType.Close) break;
                message.Write(buffer, 0, received.Count);
                if (!received.EndOfMessage) continue;
                var node = JsonNode.Parse(message.ToArray());
                message.SetLength(0);
                if (node?["id"] is JsonValue id && _pending.TryRemove(id.GetValue<int>(), out var answer)) answer.SetResult(node);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
            // The page went away with the browser.
        }
    }

    public async ValueTask DisposeAsync()
    {
        _closing.Cancel();
        if (_reading is not null) await _reading;
        _socket.Dispose();
    }
}
