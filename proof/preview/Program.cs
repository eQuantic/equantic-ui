using eQuantic.UI.Design;
using Microsoft.Extensions.DependencyInjection;

// The visual editor's native frame of a page, over the files a real build of its project left.
var (project, refs, generated, page, png) = (args[0], args[1], args[2], args[3], args[4]);
using var services = new ServiceCollection().AddDesignEngine(options => options.Roots.Add(project)).BuildServiceProvider();
var engine = services.GetRequiredService<DesignEngine>();
var opened = engine.Handle(new DesignRequest(1, "initialize", new DesignParams { ProjectDir = project, RefsFile = refs, GeneratedDir = Directory.Exists(generated) ? generated : null }));
if (opened.Error is not null) { Console.WriteLine($"initialize: {opened.Error}"); return 1; }
var drawn = engine.Handle(new DesignRequest(2, "renderNative", new DesignParams { Path = page, Text = File.ReadAllText(page), Width = 390, Height = 700 }));
if (drawn.Result is not NativeFrameResult { Success: true, Png: { } bytes } frame)
{
    Console.WriteLine($"renderNative: {drawn.Error ?? (drawn.Result as NativeFrameResult)?.Reason}");
    return 1;
}
File.WriteAllBytes(png, Convert.FromBase64String(bytes));
Console.WriteLine($"a frame of {bytes.Length} base64 characters, {frame.Nodes?.Length ?? 0} nodes");
return 0;
