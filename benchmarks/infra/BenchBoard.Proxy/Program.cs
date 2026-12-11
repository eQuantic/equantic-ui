using System.Net;
using BenchBoard.Proxy;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var options = ProxyOptions.Parse(args);
var (routes, clusters) = ProxyRoutes.For(options);

var builder = WebApplication.CreateBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);

// HTTP/2 over TLS, which is how a browser reaches a production site: a page that loads many modules and a
// page that loads few are compared on that protocol and not on HTTP/1.1's connection limits. The proxy
// compresses nothing itself: every response keeps the encoding its own server chose.
var certificate = LocalCertificate.Create();
builder.WebHost.ConfigureKestrel(kestrel =>
    kestrel.Listen(IPAddress.Loopback, options.Port, listen =>
    {
        listen.Protocols = HttpProtocols.Http1AndHttp2;
        listen.UseHttps(certificate);
    }));

builder.Services.AddReverseProxy().LoadFromMemory(routes, clusters);

var app = builder.Build();
app.MapReverseProxy();
app.Run();
