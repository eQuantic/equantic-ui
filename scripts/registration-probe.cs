// What the SDK registers, measured by calling it, for the architecture review (.claude/skills/architecture-review, #2355).
//
// Reading AddUI says what it means to register. Calling it says what it does: which descriptors one call adds, what a
// second call adds or removes, whether every service it added resolves, and whether an app that registered its own
// service first still gets it. The trial round of the 1.0 review wrote a scratch program that called AddUI twice, and
// in seconds it found a resolution that never returned: an app with its own authorization result handler, and AddUI
// called twice. This is that program, kept, with a timeout on every step so it reports a hang instead of hanging.
//
// It loads every assembly the build stamped "contract" (Directory.Build.targets, #899), with "experimental" too under
// --experimental, and finds their public extension methods on IServiceCollection. Each one is called on the services of
// WebApplication.CreateBuilder in Development, where the provider validates scopes and every registration at Build(),
// as an app meets it when it starts. AddUI is called on its own; every other extension after one AddUI, as an app
// writes them. A parameter with a default takes it, a delegate gets one that does nothing, and a string gets "probe";
// an extension that needs anything else is not called, and the run says so. For each extension it measures:
//
// - one call: the descriptors it added, and whether each service it registered resolves;
// - a second call: what it added and what it removed, and whether everything resolves after it;
// - an app's own registration made first, for each interface the extension registered once: an instance that stands in
//   for the app's own is registered before the call, and the probe resolves the interface, after one call and after
//   two. TryAdd leaves the app's own; a plain Add, a Replace or a decorator does not.
//
// Every call of an extension, every Build() and every resolution runs on a thread of its own and is abandoned after
// --timeout seconds (10 by default; a fraction is allowed). A hang may hold the provider's lock, so the services are
// built again and the rest asked of the new provider. The whole run stops after --deadline seconds (300 by default),
// writing what it measured and naming the step it was in.
//
// The projects are found as scripts/surface-inventory.cs finds them, and the two copies of that code are kept the same:
// every project file under src/, its assembly by the name the project gives it in the output of its own target framework,
// MSBuild asked when it is not there, and a stale output refused. This file declares the types it needs after the
// program: a file-based program is the unit `dotnet run` compiles, so nothing beside it can hold them. CLAUDE.md's one
// type per file governs src/, whose files a project compiles together.
//
// usage, inside the repository, after a build in that configuration, with MSBUILDDISABLENODEREUSE=1 set:
//   python3 scripts/one-build-at-a-time.py -- dotnet run scripts/registration-probe.cs -p:UseSharedCompilation=false --
//     [--configuration Debug|Release] [--experimental] [--out <file>] [--timeout <seconds>] [--deadline <seconds>]
// Compiling this file is a build, and so is asking MSBuild about a project, so the run takes the host's build lock.
// It reads each project's own output, and finds the packages they depend on in the outputs of the tests and the samples.
// It exits 1 when a contract project was not read, an extension was not called or failed, Build() refused, failed or
// hung, or a resolution hung or threw; 2 on a wrong argument; 3 when the deadline passed.
#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
#:property UseSharedCompilation=false
// The web SDK runs a program in its project's folder, which for a file is scripts/; the repository is found from the
// folder it was started in.
#:property RunWorkingDirectory=$(MSBuildStartupDirectory)
using System.Diagnostics;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var configuration = "Debug";
var classes = new HashSet<string>(StringComparer.Ordinal) { "contract" };
string? outPath = null;
var timeout = TimeSpan.FromSeconds(10);
var deadline = TimeSpan.FromSeconds(300);
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--configuration" when i + 1 < args.Length && args[i + 1] is "Debug" or "Release":
            configuration = args[++i];
            break;
        case "--experimental":
            classes.Add("experimental");
            break;
        case "--out" when i + 1 < args.Length:
            outPath = Path.GetFullPath(args[++i]);
            break;
        case "--timeout" when i + 1 < args.Length && Seconds(args[i + 1]) is { } seconds:
            timeout = seconds;
            i++;
            break;
        case "--deadline" when i + 1 < args.Length && Seconds(args[i + 1]) is { } total:
            deadline = total;
            i++;
            break;
        default:
            Console.Error.WriteLine("usage: registration-probe.cs [--configuration Debug|Release] [--experimental] [--out <file>] [--timeout <seconds>] [--deadline <seconds>]");
            return 2;
    }
}

var root = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(root, "Directory.Build.props")))
{
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("run it inside the repository");
}

var report = new Report(outPath, root);
var problems = new System.Collections.Concurrent.ConcurrentQueue<string>();
var summaries = new List<string>();
var sections = new StringBuilder();
var progress = new object();
var finished = false;
var content = Directory.CreateTempSubdirectory("eq-registration-probe-");
Probe.ContentRoot = content.FullName;
Probe.Timeout = timeout;

// The deadline: whatever happens, the run ends, with what it measured, and says where it was. Once the report is being
// written, the run ends on its own code.
var watchdog = new Thread(() =>
{
    Thread.Sleep(deadline);
    lock (progress)
    {
        if (finished) return;
        report.Line($"# What the SDK registers, measured from the {configuration} build");
        report.Line();
        report.Line($"**The probe stopped after {Probe.Seconds(deadline)}, in this step:** {Report.Step}. What it measured before:");
        report.Line();
        report.Line(Report.Header);
        foreach (var summary in summaries) report.Line(summary);
        Problems(report, problems);
        report.Append(sections.ToString());
        report.Flush();
    }
    Console.Error.WriteLine($"registration-probe: stopped after {Probe.Seconds(deadline)}, in: {Report.Step}");
    Environment.Exit(3);
}) { IsBackground = true };
watchdog.Start();

// Where each assembly is: first every project's own output under src/, then any copy in the outputs of src/, tests/ and
// samples/, where the packages a library depends on are copied beside the test or the app that runs it.
var located = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
var surfaceOf = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var project in Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
    .Where(path => !Segments(root, path).Any(segment => segment is "bin" or "obj")).Order(StringComparer.Ordinal))
{
    var directory = Path.GetDirectoryName(project)!;
    var declaresApi = File.Exists(Path.Combine(directory, "PublicAPI.Shipped.txt"));
    var name = DeclaredAssemblyName(project);
    var built = name is null ? null : Built(project, configuration, name);
    if (built is null)
    {
        if (!declaresApi) continue;
        var asked = Ask(project, configuration);
        if (asked?.TargetPath is { Length: > 0 } target && File.Exists(target))
        {
            built = target;
            name = asked.AssemblyName;
        }
        else
        {
            if (asked?.Surface is null || classes.Contains(asked.Surface))
                problems.Enqueue(asked is null
                    ? $"{Relative(root, project)} was not built, and MSBuild could not say its surface class"
                    : $"{asked.AssemblyName} ({asked.Surface ?? "no surface class"}) was not built in {configuration}");
            continue;
        }
    }

    var surface = SurfaceClass(built);
    located.TryAdd(name!, built);
    if (declaresApi && surface is null)
    {
        problems.Enqueue($"{name} carries no surface class: it was built before Directory.Build.targets wrote one, so build it again");
        continue;
    }
    if (surface is null) continue;
    if (declaresApi && classes.Contains(surface) && Stale(project, built) is { } newer)
    {
        problems.Enqueue($"{name} is older than {Relative(root, newer)}: build it again");
        continue;
    }
    surfaceOf[name!] = surface;
}
foreach (var folder in new[] { "src", "tests", "samples" }.Select(folder => Path.Combine(root, folder)).Where(Directory.Exists))
{
    foreach (var file in Directory.EnumerateFiles(folder, "*.dll", SearchOption.AllDirectories))
    {
        var segments = Segments(root, file).ToList();
        var at = segments.IndexOf("bin");
        if (at < 0 || at + 1 >= segments.Count || segments[at + 1] != configuration || segments.Contains("ref")) continue;
        located.TryAdd(Path.GetFileNameWithoutExtension(file), file);
    }
}
AssemblyLoadContext.Default.Resolving += (context, name) =>
    name.Name is { } simple && located.TryGetValue(simple, out var path) ? context.LoadFromAssemblyPath(path) : null;

var contracts = new List<System.Reflection.Assembly>();
foreach (var (name, _) in surfaceOf.Where(pair => classes.Contains(pair.Value)).OrderBy(pair => pair.Key, StringComparer.Ordinal))
{
    try
    {
        contracts.Add(AssemblyLoadContext.Default.LoadFromAssemblyName(new AssemblyName(name)));
    }
    catch (Exception exception) when (exception is FileLoadException or FileNotFoundException or BadImageFormatException)
    {
        problems.Enqueue($"{name} could not be loaded: {FirstLine(exception.Message)}");
    }
}

var extensions = new List<MethodInfo>();
foreach (var assembly in contracts)
{
    Type[] types;
    try
    {
        types = assembly.GetExportedTypes();
    }
    catch (Exception exception) when (exception is ReflectionTypeLoadException or TypeLoadException or FileNotFoundException)
    {
        problems.Enqueue($"{assembly.GetName().Name}'s types could not be read: {FirstLine(exception.Message)}");
        continue;
    }
    extensions.AddRange(types.Where(type => type is { IsAbstract: true, IsSealed: true })
        .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        .Where(method => method.IsDefined(typeof(ExtensionAttribute), false)
            && method.GetParameters() is [var first, ..] && first.ParameterType == typeof(IServiceCollection)));
}
extensions = extensions.OrderBy(Name, StringComparer.Ordinal).ToList();

// AddUI by its signature, AddUI(IServiceCollection, Action<UIOptions>), and callable before anything else is.
var entries = extensions.Where(method => method.DeclaringType?.FullName == "eQuantic.UI.Server.UIExtensions" && method.Name == "AddUI"
    && method.GetParameters() is [_, var configure]
    && configure.ParameterType is { IsGenericType: true } action && action.GetGenericTypeDefinition() == typeof(Action<>)
    && action.GetGenericArguments()[0].FullName == "eQuantic.UI.Server.UIOptions").ToList();
MethodInfo? addUI = null;
object?[]? addUIArguments = null;
if (entries.Count != 1)
    problems.Enqueue($"AddUI(IServiceCollection, Action<UIOptions>) is found {entries.Count} times among the extensions read, so every extension is called alone");
else if (Arguments(entries[0], out var cannot) is not { } made)
    problems.Enqueue($"{Name(entries[0])} cannot be called ({cannot}), so every extension is called alone");
else
    (addUI, addUIArguments) = (entries[0], made);

var notCalled = new List<string>();
foreach (var extension in extensions)
{
    Report.Step = Name(extension);
    if (Arguments(extension, out var why) is not { } arguments)
    {
        notCalled.Add(Name(extension));
        problems.Enqueue($"{Name(extension)} was not called: {why}");
        lock (progress) summaries.Add($"| `{Name(extension)}` | not called: {why} | | | | |");
        continue;
    }

    var prelude = extension == addUI ? null : addUI;
    void Call(IServiceCollection services) => Probe.Invoke(extension, arguments, services);
    void Arrange(IServiceCollection services)
    {
        if (prelude is not null) Probe.Invoke(prelude, addUIArguments!, services);
    }

    var section = new StringBuilder();
    section.Append($"\n## `{Name(extension)}`\n");
    section.Append(prelude is not null ? "\nCalled after one `AddUI()`.\n" : extension == addUI ? "" : "\nCalled alone: AddUI could not be.\n");

    // One call.
    Report.Step = $"{Name(extension)}, one call";
    var once = Probe.Measure(services => Arrange(services), Call, null);
    section.Append("\n### One call\n\n");
    section.Append(once.Added.Count == 0 ? "It adds nothing.\n" : $"It adds {once.Added.Count} registrations:\n\n" + string.Concat(once.Added.OrderBy(ShowRegistration, StringComparer.Ordinal).Select(descriptor => $"- {ShowRegistration(descriptor)}\n")));
    section.Append(once.Outcome());

    // A second call.
    Report.Step = $"{Name(extension)}, two calls";
    var twice = Probe.Measure(services => { Arrange(services); Call(services); }, Call, once.Added);
    section.Append($"\n### A second call\n\n");
    if (twice.CallFailed is null)
    {
        section.Append(twice.Added.Count == 0 ? "It adds nothing.\n" : $"It adds {twice.Added.Count} registrations:\n\n" + string.Concat(twice.Added.OrderBy(ShowRegistration, StringComparer.Ordinal).Select(descriptor => $"- {ShowRegistration(descriptor)}\n")));
        section.Append(twice.Removed.Count == 0 ? "\nIt removes nothing.\n" : $"\nIt removes {twice.Removed.Count}:\n\n" + string.Concat(twice.Removed.OrderBy(ShowRegistration, StringComparer.Ordinal).Select(descriptor => $"- {ShowRegistration(descriptor)}\n")));
    }
    section.Append(twice.Outcome());

    // An app's own registration, made first, for each interface one call registers once. The others are named.
    var interfaces = once.Added.Where(descriptor => !descriptor.IsKeyedService && descriptor.ServiceType.IsInterface)
        .GroupBy(descriptor => descriptor.ServiceType).ToList();
    var openGeneric = interfaces.Where(group => group.Key.ContainsGenericParameters).Select(group => Show(group.Key)).Order(StringComparer.Ordinal).ToList();
    var many = interfaces.Where(group => !group.Key.ContainsGenericParameters && ManyByDesign(group.Key)).Select(group => Show(group.Key)).Order(StringComparer.Ordinal).ToList();
    var repeated = interfaces.Where(group => !group.Key.ContainsGenericParameters && !ManyByDesign(group.Key) && group.Count() > 1)
        .Select(group => $"{Show(group.Key)} ({group.Count()})").Order(StringComparer.Ordinal).ToList();
    var replaceable = interfaces.Where(group => !group.Key.ContainsGenericParameters && !ManyByDesign(group.Key) && group.Count() == 1)
        .Select(group => group.Key).OrderBy(service => Show(service), StringComparer.Ordinal).ToList();
    var ownOnce = new List<(Owned Outcome, string Service)>();
    var ownTwice = new List<(Owned Outcome, string Service)>();
    foreach (var service in replaceable)
    {
        if (Stand(service) is not { } own)
        {
            ownOnce.Add((new Owned(Kind.NotAsked, "not asked: nothing can stand in for it"), Show(service)));
            continue;
        }
        Report.Step = $"{Name(extension)}, the app's own {Show(service)}, one call";
        ownOnce.Add((Probe.Own(service, own, services => { services.AddSingleton(service, own); Arrange(services); Call(services); }), Show(service)));
        Report.Step = $"{Name(extension)}, the app's own {Show(service)}, two calls";
        ownTwice.Add((Probe.Own(service, own, services => { services.AddSingleton(service, own); Arrange(services); Call(services); Call(services); }), Show(service)));
    }
    section.Append("\n### An app's own registration, made first\n\n");
    if (replaceable.Count == 0)
        section.Append("One call registers no interface once, so there is nothing an app's own could stand in for.\n");
    else
    {
        section.Append($"For each of the {replaceable.Count} interfaces one call registers once, an instance standing in for the app's own was registered before the call.\n");
        section.Append("\nAfter one call:\n\n").Append(Grouped(ownOnce));
        section.Append("\nAfter two calls:\n\n").Append(Grouped(ownTwice));
    }
    if (repeated.Count + many.Count + openGeneric.Count > 0)
    {
        section.Append("\nNot asked:\n\n");
        if (repeated.Count > 0) section.Append($"- registered more than once by one call ({repeated.Count}): {string.Join(", ", repeated.Select(name => $"`{name}`"))}\n");
        if (many.Count > 0) section.Append($"- services the framework registers many of by design ({many.Count}): {string.Join(", ", many.Select(name => $"`{name}`"))}\n");
        if (openGeneric.Count > 0) section.Append($"- open generic ({openGeneric.Count}): {string.Join(", ", openGeneric.Select(name => $"`{name}`"))}\n");
    }

    // What went wrong, counted by kind, never by the words that describe it.
    var owned = ownOnce.Concat(ownTwice).Select(pair => pair.Outcome.Kind).ToList();
    var replaced = ownOnce.Count(pair => pair.Outcome.Kind is Kind.Other or Kind.Nothing);
    var hung = once.Hung.Count + twice.Hung.Count + owned.Count(kind => kind == Kind.Hung);
    var threw = once.Threw.Count + twice.Threw.Count + owned.Count(kind => kind == Kind.Threw);
    var refused = new[] { once, twice }.Count(measured => measured.Refused is not null);
    var buildsHung = new[] { once, twice }.Sum(measured => measured.BuildsHung) + owned.Count(kind => kind == Kind.BuildHung);
    var buildsFailed = new[] { once, twice }.Sum(measured => measured.BuildsFailed) + owned.Count(kind => kind == Kind.BuildFailed);
    var callsFailed = new[] { once.CallFailed, twice.CallFailed }.Count(failure => failure is not null) + owned.Count(kind => kind == Kind.CallFailed);
    lock (progress)
    {
        summaries.Add($"| `{Name(extension)}` | {once.Added.Count} | {twice.Added.Count} added, {twice.Removed.Count} removed | {replaced} of {replaceable.Count} "
            + $"| {threw} threw, {refused} refused at Build(), {buildsFailed} Build() failed, {callsFailed} calls failed | {hung}, and {buildsHung} Build() |");
        sections.Append(section);
    }
    if (hung > 0) problems.Enqueue($"{Name(extension)}: {hung} resolutions did not return within {Probe.Seconds(timeout)}");
    if (threw > 0) problems.Enqueue($"{Name(extension)}: {threw} resolutions threw");
    if (refused > 0) problems.Enqueue($"{Name(extension)}: Build() refused the registrations {refused} times");
    if (buildsHung > 0) problems.Enqueue($"{Name(extension)}: Build() did not return within {Probe.Seconds(timeout)}, {Times(buildsHung)}");
    if (buildsFailed > 0) problems.Enqueue($"{Name(extension)}: Build() failed without validation, {Times(buildsFailed)}");
    if (callsFailed > 0) problems.Enqueue($"{Name(extension)}: the call failed {Times(callsFailed)}: {once.CallFailed ?? twice.CallFailed ?? ownOnce.Concat(ownTwice).First(pair => pair.Outcome.Kind == Kind.CallFailed).Outcome.Text}");
}

Report.Step = "writing the report";
lock (progress)
{
    finished = true;
    report.Line($"# What the SDK registers, measured from the {configuration} build");
    report.Line();
    if (Commit(root) is { } commit) report.Line($"Commit: `{commit}`.");
    report.Line();
    report.Line($"Each public extension method on `IServiceCollection` of the assemblies read, called on the services of `WebApplication.CreateBuilder` in Development, "
        + "which validates scopes and every registration when the app is built. AddUI is called alone, and every other extension after one AddUI. "
        + $"Each call, Build() and resolution was given {Probe.Seconds(timeout)}.");
    report.Line();
    report.Line($"Assemblies read ({contracts.Count}): {string.Join(", ", contracts.Select(assembly => assembly.GetName().Name))}.");
    report.Line();
    report.Line($"Extensions found: {extensions.Count}. Called: {extensions.Count - notCalled.Count}. Not called: {notCalled.Count}.");
    report.Line();
    report.Line(Report.Header);
    foreach (var summary in summaries) report.Line(summary);
    Problems(report, problems);
    report.Append(sections.ToString());
}
report.Flush();
foreach (var problem in problems) Console.Error.WriteLine($"registration-probe: {problem}");
try { content.Delete(recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
// A service may have started a foreground thread, which would keep the process alive past its last line.
var code = problems.Count == 0 ? 0 : 1;
Environment.Exit(code);
return code;

static void Problems(Report report, IEnumerable<string> problems)
{
    var found = problems.ToList();
    if (found.Count == 0) return;
    report.Line();
    report.Line("**What the probe found wrong, or could not do:**");
    report.Line();
    foreach (var problem in found) report.Line($"- {problem}");
}

// Seconds as an argument writes them: a positive number, a fraction allowed.
static TimeSpan? Seconds(string text) =>
    double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) && seconds > 0 && seconds < 86400
        ? TimeSpan.FromSeconds(seconds) : null;

// The outcomes of the app's own registrations, grouped by what was resolved.
static string Grouped(IEnumerable<(Owned Outcome, string Service)> outcomes) => string.Concat(outcomes
    .GroupBy(pair => pair.Outcome.Text, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal)
    .Select(group => $"- {group.Key} ({group.Count()}): {string.Join(", ", group.Select(pair => $"`{pair.Service}`"))}\n"));

// The arguments an extension is called with past its first, or null with the reason none can be made.
static object?[]? Arguments(MethodInfo method, out string? why)
{
    why = null;
    if (method.ContainsGenericParameters) { why = "it is generic"; return null; }
    var values = new List<object?>();
    foreach (var parameter in method.GetParameters().Skip(1))
    {
        if (parameter.HasDefaultValue)
            values.Add(parameter.DefaultValue ?? (parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null));
        else if (typeof(Delegate).IsAssignableFrom(parameter.ParameterType) && parameter.ParameterType.GetMethod("Invoke") is { } invoke)
        {
            var inputs = invoke.GetParameters().Select(input => Expression.Parameter(input.ParameterType)).ToArray();
            Expression body = invoke.ReturnType == typeof(void) ? Expression.Empty() : Expression.Default(invoke.ReturnType);
            values.Add(Expression.Lambda(parameter.ParameterType, body, inputs).Compile());
        }
        else if (parameter.ParameterType == typeof(string)) values.Add("probe");
        else { why = $"its parameter `{parameter.Name}` is a `{Show(parameter.ParameterType)}`, which the probe cannot make"; return null; }
    }
    return values.ToArray();
}

// An instance that stands in for an app's own implementation of an interface, or null when none can be made.
static object? Stand(Type service)
{
    try
    {
        return DispatchProxy.Create(service, typeof(AppOwn));
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or TypeLoadException or NotSupportedException)
    {
        return null;
    }
}

static string FirstLine(string text) => text.Split('\n')[0].Trim();

// The framework's services an app registers many of, which a single resolution does not ask about.
static bool ManyByDesign(Type service) =>
    service == typeof(IStartupFilter) || service == typeof(IHostedService)
    || service.FullName == "Microsoft.AspNetCore.Authorization.IAuthorizationHandler"
    || (service.IsGenericType && service.Namespace == "Microsoft.Extensions.Options");

static string Times(int count) => count == 1 ? "once" : $"{count} times";

// An extension by its type, its name and its parameters, so two overloads never share a line.
static string Name(MethodInfo method) =>
    $"{method.DeclaringType?.FullName}.{method.Name}({string.Join(", ", method.GetParameters().Select(parameter => Show(parameter.ParameterType)))})";

static string Show(Type type) => Probe.Show(type);

// A registration: its lifetime, its service, and what answers it.
static string ShowRegistration(ServiceDescriptor descriptor)
{
    var type = descriptor.IsKeyedService ? descriptor.KeyedImplementationType : descriptor.ImplementationType;
    var instance = descriptor.IsKeyedService ? descriptor.KeyedImplementationInstance : descriptor.ImplementationInstance;
    Delegate? factory = descriptor.IsKeyedService ? descriptor.KeyedImplementationFactory : descriptor.ImplementationFactory;
    var answer = type is not null ? $"`{Show(type)}`"
        : instance is not null ? $"an instance of `{Show(instance.GetType())}`"
        : factory is not null ? $"a factory in `{Show(Declaring(factory.Method))}`"
        : "nothing";
    var key = descriptor.IsKeyedService ? $" (keyed {descriptor.ServiceKey})" : "";
    return $"{descriptor.Lifetime} `{Show(descriptor.ServiceType)}`{key} ← {answer}";
}

// The type a lambda was written in, past the closure classes the compiler wrote for it.
static Type Declaring(MethodInfo method)
{
    var type = method.DeclaringType!;
    while (type.IsNested && type.Name.Contains('<')) type = type.DeclaringType!;
    return type;
}

static IEnumerable<string> Segments(string root, string path) => Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar);

static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');

// The <AssemblyName> a project file writes, or its file's name when it writes none; null when it computes one.
// The same as scripts/surface-inventory.cs.
static string? DeclaredAssemblyName(string project)
{
    var match = Regex.Match(File.ReadAllText(project), "<AssemblyName>([^<]*)</AssemblyName>");
    if (!match.Success) return Path.GetFileNameWithoutExtension(project);
    return match.Groups[1].Value.Contains("$(", StringComparison.Ordinal) ? null : match.Groups[1].Value.Trim();
}

// A project's own output, bin/<configuration>/<tfm>/<name>.dll: in the target frameworks the project names, the newest
// of them, and anywhere under bin/<configuration> only when it names none. The same as scripts/surface-inventory.cs.
static string? Built(string project, string configuration, string name)
{
    var bin = Path.Combine(Path.GetDirectoryName(project)!, "bin", configuration);
    if (!Directory.Exists(bin)) return null;
    var frameworks = Regex.Match(File.ReadAllText(project), "<TargetFrameworks?>([^<$]*)</TargetFrameworks?>") is { Success: true } declared
        ? declared.Groups[1].Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        : [];
    var candidates = frameworks.Length > 0
        ? frameworks.Select(framework => Path.Combine(bin, framework, name + ".dll")).Where(File.Exists)
        : Directory.GetFiles(bin, name + ".dll", SearchOption.AllDirectories);
    return candidates.OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
}

// The project's newest source file when it is newer than the assembly built from it, or null when the build is current.
// The same as scripts/surface-inventory.cs.
static string? Stale(string project, string built)
{
    var directory = Path.GetDirectoryName(project)!;
    var newest = Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories)
        .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".csproj", StringComparison.Ordinal))
        .Where(file => !Path.GetRelativePath(directory, file).Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
        .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
    return newest is not null && File.GetLastWriteTimeUtc(newest) > File.GetLastWriteTimeUtc(built) ? newest : null;
}

// What MSBuild says of a project in this configuration: its assembly's name, its surface class (_EqSurface,
// Directory.Build.targets) and where its build writes the assembly. Null when it cannot evaluate the project.
// The same as scripts/surface-inventory.cs.
static Asked? Ask(string project, string configuration)
{
    var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in new[] { "msbuild", project, "-nologo", $"-p:Configuration={configuration}",
                 "-getProperty:AssemblyName", "-getProperty:_EqSurface", "-getProperty:TargetPath" })
        start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var errors = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    _ = errors.Result;
    if (process.ExitCode != 0) return null;
    try
    {
        var properties = JsonDocument.Parse(output).RootElement.GetProperty("Properties");
        string? Get(string name) => properties.TryGetProperty(name, out var value) && value.GetString() is { Length: > 0 } text ? text : null;
        return new Asked(Get("AssemblyName") ?? Path.GetFileNameWithoutExtension(project), Get("_EqSurface"), Get("TargetPath"));
    }
    catch (JsonException)
    {
        return null;
    }
}

// The surface class a build stamped into an assembly, read from its metadata without loading it.
static string? SurfaceClass(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    if (!pe.HasMetadata) return null;
    var reader = pe.GetMetadataReader();
    foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
    {
        var attribute = reader.GetCustomAttribute(handle);
        if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
        var parent = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
        if (parent.Kind != HandleKind.TypeReference || reader.GetString(reader.GetTypeReference((TypeReferenceHandle)parent).Name) != "AssemblyMetadataAttribute") continue;
        var blob = reader.GetBlobReader(attribute.Value);
        if (blob.ReadUInt16() != 1) continue;
        if (blob.ReadSerializedString() == "eQuantic.Surface") return blob.ReadSerializedString();
    }
    return null;
}

static string? Commit(string root)
{
    try
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { "-C", root, "rev-parse", "--short=9", "HEAD" }) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 && output.Length > 0 ? output : null;
    }
    catch (System.ComponentModel.Win32Exception)
    {
        return null;
    }
}

/// <summary>What MSBuild answered for a project.</summary>
sealed record Asked(string AssemblyName, string? Surface, string? TargetPath);

/// <summary>What became of an app's own registration, by kind, which the counts read, and in words, which the report
/// writes.</summary>
sealed record Owned(Kind Kind, string Text);

/// <summary>The kinds of outcome an app's own registration can have.</summary>
enum Kind { AppsOwn, Other, Nothing, NotAsked, Hung, Threw, BuildHung, BuildFailed, CallFailed }

/// <summary>A step that did not complete: an extension that threw or did not return.</summary>
sealed class StepFailed(string message) : Exception(message);

/// <summary>The scenarios, and the steps they are made of, each under the timeout.</summary>
static class Probe
{
    /// <summary>Where every builder's content root is: a folder of this run's own.</summary>
    public static string ContentRoot { get; set; } = Path.GetTempPath();

    public static TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);

    public static string Seconds(TimeSpan span) => $"{span.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture)} s";

    /// <summary>Calls an extension on the services, under the timeout; a throw or a hang is a <see cref="StepFailed"/>.</summary>
    public static void Invoke(MethodInfo method, object?[] arguments, IServiceCollection services)
    {
        Run(() => method.Invoke(null, [services, .. arguments]), out var problem, out var hung);
        if (hung) throw new StepFailed($"`{method.Name}` did not return within {Seconds(Timeout)}");
        if (problem is not null) throw new StepFailed($"`{method.Name}` threw {problem}");
    }

    /// <summary>One scenario: the services arranged, then the call measured, then the app built and what the call added
    /// resolved.</summary>
    public static Measured Measure(Action<IServiceCollection> arrange, Action<IServiceCollection> call, IReadOnlyCollection<ServiceDescriptor>? alsoResolve)
    {
        var builder = Builder();
        List<ServiceDescriptor> added, removed;
        try
        {
            arrange(builder.Services);
            var before = builder.Services.ToHashSet(ReferenceEqualityComparer.Instance);
            call(builder.Services);
            var after = builder.Services.ToHashSet(ReferenceEqualityComparer.Instance);
            added = builder.Services.Where(descriptor => !before.Contains(descriptor)).ToList();
            removed = before.Cast<ServiceDescriptor>().Where(descriptor => !after.Contains(descriptor)).ToList();
        }
        catch (StepFailed failed)
        {
            return new Measured([], []) { CallFailed = failed.Message };
        }
        var measured = new Measured(added, removed);

        // Build() validates every registration in Development. When it refuses them, the same services are built again
        // without the validation, so what resolves can still be asked.
        var app = Run(() => builder.Build(), out var problem, out var hung);
        if (hung) { measured.BuildsHung++; return measured; }
        if (problem is not null)
        {
            measured.Refused = problem;
            app = Rebuild(arrange, call, measured);
            if (app is null) return measured;
        }

        var services = added.Concat(alsoResolve ?? []).Select(descriptor => (descriptor.ServiceType, Key: descriptor.IsKeyedService ? descriptor.ServiceKey : null))
            .Distinct().ToList();
        measured.OpenGeneric.AddRange(services.Where(service => service.ServiceType.ContainsGenericParameters)
            .Select(service => Show(service.ServiceType)).Distinct().Order(StringComparer.Ordinal));
        var scope = app!.Services.CreateScope();
        var clean = true;
        foreach (var (service, key) in services.Where(service => !service.ServiceType.ContainsGenericParameters)
                     .OrderBy(service => Show(service.ServiceType), StringComparer.Ordinal))
        {
            var name = key is null ? Show(service) : $"{Show(service)} (keyed {key})";
            Run(() => key is null
                    ? scope.ServiceProvider.GetServices(service).ToList()
                    : ((IKeyedServiceProvider)scope.ServiceProvider).GetKeyedServices(service, key).ToList(),
                out var thrown, out var stuck);
            if (stuck)
            {
                // A hang may hold the provider's lock: it is abandoned, never disposed, and the rest is asked of a new one.
                measured.Hung.Add(name);
                clean = false;
                var rebuilt = Rebuild(arrange, call, measured);
                if (rebuilt is null) return measured;
                (app, scope, clean) = (rebuilt, rebuilt.Services.CreateScope(), true);
            }
            else if (thrown is not null) measured.Threw.Add($"`{name}`: {thrown}");
            else measured.Resolved++;
        }
        if (clean) Dispose(scope, app!);
        return measured;
    }

    /// <summary>The same services built again without validation, or null, with the reason recorded, when that fails.</summary>
    private static WebApplication? Rebuild(Action<IServiceCollection> arrange, Action<IServiceCollection> call, Measured measured)
    {
        var lenient = Builder(validate: false);
        try
        {
            arrange(lenient.Services);
            call(lenient.Services);
        }
        catch (StepFailed failed)
        {
            measured.CallFailed = failed.Message;
            return null;
        }
        var app = Run(() => lenient.Build(), out var problem, out var hung);
        if (hung) measured.BuildsHung++;
        else if (problem is not null) measured.BuildsFailed++;
        return hung || problem is not null ? null : app;
    }

    /// <summary>An app's own instance of a service, registered first: which instance the app gets after the extension ran.</summary>
    public static Owned Own(Type service, object own, Action<IServiceCollection> arrange)
    {
        var builder = Builder(validate: false);
        try
        {
            arrange(builder.Services);
        }
        catch (StepFailed failed)
        {
            return new Owned(Kind.CallFailed, $"the call failed: {failed.Message}");
        }
        var app = Run(() => builder.Build(), out var problem, out var hung);
        if (hung) return new Owned(Kind.BuildHung, $"Build() did not return within {Seconds(Timeout)}");
        if (problem is not null) return new Owned(Kind.BuildFailed, $"Build() failed: {problem}");
        var scope = app!.Services.CreateScope();
        var resolved = Run(() => scope.ServiceProvider.GetService(service), out var thrown, out var stuck);
        // A hang may hold the scope's lock: what hung is abandoned, never disposed.
        if (stuck) return new Owned(Kind.Hung, $"did not return within {Seconds(Timeout)}");
        Dispose(scope, app!);
        if (thrown is not null) return new Owned(Kind.Threw, $"threw: {thrown}");
        var registered = builder.Services.Count(descriptor => descriptor.ServiceType == service && !descriptor.IsKeyedService);
        return ReferenceEquals(resolved, own) ? new Owned(Kind.AppsOwn, "the app's own is resolved")
            : resolved is null ? new Owned(Kind.Nothing, "nothing is resolved")
            : new Owned(Kind.Other, $"`{Show(resolved.GetType())}` is resolved, not the app's own, and the service is registered {(registered == 1 ? "once" : $"{registered} times")}");
    }

    /// <summary>A builder in Development, its content root this run's folder, with no configuration file watched.</summary>
    private static WebApplicationBuilder Builder(bool validate = true)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development,
            ApplicationName = "RegistrationProbe",
            ContentRootPath = ContentRoot,
            Args = ["--hostBuilder:reloadConfigOnChange=false"],
        });
        builder.Logging.ClearProviders();
        if (!validate) builder.Host.UseDefaultServiceProvider(options => { options.ValidateScopes = false; options.ValidateOnBuild = false; });
        return builder;
    }

    /// <summary>Disposes what a scenario built, under the timeout; a disposal that does not return is left.</summary>
    private static void Dispose(IServiceScope scope, WebApplication app) =>
        Run(() => { scope.Dispose(); app.DisposeAsync().AsTask().GetAwaiter().GetResult(); return true; }, out _, out _);

    /// <summary>A step on a thread of its own, abandoned when it does not return in time: a hang is reported, never
    /// waited out.</summary>
    private static T? Run<T>(Func<T> step, out string? problem, out bool hung)
    {
        T? value = default;
        Exception? thrown = null;
        var thread = new Thread(() =>
        {
            try { value = step(); }
            catch (Exception exception) { thrown = exception; }
        }) { IsBackground = true };
        thread.Start();
        hung = !thread.Join(Timeout);
        problem = hung ? null : thrown is null ? null : Describe(thrown);
        return hung ? default : value;
    }

    private static void Run(Action step, out string? problem, out bool hung) =>
        Run(() => { step(); return true; }, out problem, out hung);

    private static string Describe(Exception exception)
    {
        while (exception is TargetInvocationException or AggregateException && exception.InnerException is { } inner) exception = inner;
        return $"{exception.GetType().Name}: {exception.Message.Split('\n')[0].Trim()}";
    }

    /// <summary>A type as C# writes it, without its namespace.</summary>
    public static string Show(Type type)
    {
        if (type.IsGenericParameter) return type.Name;
        var name = type.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0) name = name[..tick];
        var arguments = type.IsGenericType ? type.GetGenericArguments().Skip(type.DeclaringType?.GetGenericArguments().Length ?? 0).ToList() : [];
        var written = arguments.Count == 0 ? name : $"{name}<{string.Join(", ", arguments.Select(Show))}>";
        return type.IsNested && type.DeclaringType is { } declaring ? $"{Show(declaring)}.{written}" : written;
    }
}

/// <summary>What one scenario measured: the registrations a call added and removed, and how each service resolved.</summary>
sealed class Measured(List<ServiceDescriptor> added, List<ServiceDescriptor> removed)
{
    public List<ServiceDescriptor> Added { get; } = added;
    public List<ServiceDescriptor> Removed { get; } = removed;
    public string? CallFailed { get; set; }
    public string? Refused { get; set; }
    public int BuildsHung { get; set; }
    public int BuildsFailed { get; set; }
    public int Resolved { get; set; }
    public List<string> Threw { get; } = [];
    public List<string> Hung { get; } = [];
    public List<string> OpenGeneric { get; } = [];

    public string Outcome()
    {
        var text = new StringBuilder("\n");
        if (CallFailed is not null) return text.Append($"The call failed: {CallFailed}\n").ToString();
        if (Refused is not null) text.Append($"`Build()` refused the registrations: {Refused}\n\n");
        if (BuildsHung > 0) text.Append($"`Build()` did not return {(BuildsHung == 1 ? "once" : $"{BuildsHung} times")}.\n\n");
        if (BuildsFailed > 0) text.Append($"`Build()` failed without validation {(BuildsFailed == 1 ? "once" : $"{BuildsFailed} times")}.\n\n");
        text.Append($"Resolved: {Resolved} services.\n");
        if (Threw.Count > 0) text.Append($"\nThrew ({Threw.Count}):\n\n").Append(string.Concat(Threw.Order(StringComparer.Ordinal).Select(line => $"- {line}\n")));
        if (Hung.Count > 0) text.Append($"\nDid not return ({Hung.Count}): {string.Join(", ", Hung.Select(name => $"`{name}`"))}. After each, the services were built again and the rest asked of the new provider.\n");
        if (OpenGeneric.Count > 0) text.Append($"\nNot resolved, open generic ({OpenGeneric.Count}): {string.Join(", ", OpenGeneric.Select(name => $"`{name}`"))}.\n");
        return text.ToString();
    }
}

/// <summary>The Markdown the probe writes, to a file or the standard output, flushed once, or by the deadline.</summary>
sealed class Report(string? path, string root)
{
    private readonly StringBuilder text = new();
    private readonly object gate = new();
    private bool flushed;

    /// <summary>The summary table's head.</summary>
    public const string Header = "| Extension | Registrations from one call | A second call | An app's own, made first, not resolved after one call | What failed | Resolutions that hung |\n|---|---|---|---|---|---|";

    /// <summary>The step the probe is in, which the deadline names.</summary>
    public static volatile string Step = "loading the assemblies";

    public void Line(string line = "")
    {
        lock (gate) text.Append(line).Append('\n');
    }

    public void Append(string more)
    {
        lock (gate) text.Append(more);
    }

    public void Flush()
    {
        lock (gate)
        {
            if (flushed) return;
            flushed = true;
            if (path is null) { Console.Write(text.ToString()); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text.ToString());
            Console.Error.WriteLine($"registration-probe: wrote {Path.GetRelativePath(root, path)}");
        }
    }
}

/// <summary>Stands in for an app's own implementation of an interface: every call answers the default.</summary>
public class AppOwn : DispatchProxy
{
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        var type = targetMethod?.ReturnType;
        if (type is null || type == typeof(void)) return null;
        if (type == typeof(Task)) return Task.CompletedTask;
        if (type == typeof(ValueTask)) return default(ValueTask);
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }
}
