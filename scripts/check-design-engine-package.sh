#!/usr/bin/env bash
# The design engine as somebody who has only its package gets it (#2587):
#
#   ./scripts/check-design-engine-package.sh <directory of the packed nupkgs>
#
# The engine starts eqphoton from disk, and the package carries that program under tools/eqphoton/ with targets that copy
# it beside a consuming app. No test inside the repository can see that: there eqphoton is a project beside the engine.
# So a console app outside the tree references the package and nothing else, and draws one native frame through the
# engine: from its build, from its publish, and from a publish as a single file, where the bundler once took eqphoton's
# assemblies into the executable and left the engine nothing to start.
set -euo pipefail

packages="$(cd "${1:?usage: $0 <directory of the packed nupkgs>}" && pwd)"
engine="$(find "$packages" -name 'eQuantic.UI.Design.[0-9]*.nupkg' | head -1)"
[ -n "$engine" ] || { echo "::error::no eQuantic.UI.Design package in $packages"; exit 1; }
version="$(basename "$engine" .nupkg)"; version="${version#eQuantic.UI.Design.}"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
root="$(cd "$(dirname "$0")/.." && pwd)"
cp "$root/global.json" "$work/"
# A cache of its own: a package of this version from elsewhere is never the one tested, and this one is left nowhere.
export NUGET_PACKAGES="$work/cache" DOTNET_CLI_TELEMETRY_OPTOUT=1
cat > "$work/nuget.config" <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="packed" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="packed"><package pattern="eQuantic.UI.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
cat > "$work/Consumer.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup><PackageReference Include="eQuantic.UI.Design" Version="$version" /></ItemGroup>
</Project>
XML
cat > "$work/Program.cs" <<'CS'
using eQuantic.UI.Design;
using Microsoft.Extensions.DependencyInjection;

var project = Directory.CreateTempSubdirectory("eq-design-consumer-").FullName;
try
{
    const string source = """
        using eQuantic.UI.Primitives;

        public sealed class Probe : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Box(new BoxStyle { Padding = EdgeInsets.All(Space.S4), Background = context.Theme.Background },
                    new Text("Packaged", TypeRole.Heading, context.Theme.TextPrimary));
        }
        """;
    var page = Path.Combine(project, "Probe.cs");
    File.WriteAllText(page, source);
    File.WriteAllText(Path.Combine(project, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");

    // The reference list a build writes: the framework and the vocabulary, read from eqphoton's folder, which is on disk
    // in every one of the three layouts.
    var renderer = Path.Combine(AppContext.BaseDirectory, "eqphoton");
    if (!Directory.Exists(renderer)) return Fail($"the package left no eqphoton folder in {AppContext.BaseDirectory}");
    if (File.Exists(Path.Combine(renderer, "eqphoton")) || File.Exists(Path.Combine(renderer, "eqphoton.exe")))
        return Fail("the package carries the packing machine's own native program");
    var list = Path.Combine(project, "equantic.refs.txt");
    File.WriteAllLines(list, Directory.GetFiles(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "*.dll")
        .Concat(Directory.GetFiles(renderer, "eQuantic.UI.*.dll")));

    using var services = new ServiceCollection().AddDesignEngine(options => options.Roots.Add(project)).BuildServiceProvider();
    var engine = services.GetRequiredService<DesignEngine>();
    var opened = engine.Handle(new DesignRequest(1, "initialize", new DesignParams { ProjectDir = project, RefsFile = list }));
    if (opened.Error is not null) return Fail($"initialize: {opened.Error}");
    var drawn = engine.Handle(new DesignRequest(2, "renderNative",
        new DesignParams { Path = page, Text = source, Width = 320, Height = 200 }));
    if (drawn.Result is not NativeFrameResult { Success: true, Png: { } png } frame)
        return Fail($"renderNative: {drawn.Error ?? (drawn.Result as NativeFrameResult)?.Reason}");
    if (frame.Nodes is not { Length: > 0 }) return Fail("the frame has no hit map");
    Console.WriteLine($"a 320x200 frame of {Convert.FromBase64String(png).Length} bytes, {frame.Nodes.Length} nodes");
    return 0;
}
finally
{
    Directory.Delete(project, recursive: true);
}

static int Fail(string why)
{
    Console.WriteLine($"::error::the packed design engine drew no frame: {why}");
    return 1;
}
CS

cd "$work"
dotnet build -c Release --nologo -v quiet
dotnet bin/Release/net10.0/Consumer.dll > out || { cat out; exit 1; }
echo "from the build:       $(cat out)"
dotnet publish -c Release --nologo -v quiet -o published
dotnet published/Consumer.dll > out || { cat out; exit 1; }
echo "from a publish:       $(cat out)"
dotnet publish -c Release --nologo -v quiet --use-current-runtime --self-contained false -p:PublishSingleFile=true -o single
./single/Consumer > out || { cat out; exit 1; }
echo "from a single file:   $(cat out)"
