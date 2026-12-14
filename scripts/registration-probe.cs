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
// writes them. A parameter with a default takes it, a delegate gets one that does nothing, and a string gets "probe".
// For each extension it measures:
//
// - one call: the descriptors it added, and whether each service it registered resolves;
// - a second call: what it added and what it removed, and whether everything resolves after it;
// - an app's own registration made first, for each interface the extension registered once: an instance that stands in
//   for the app's own is registered before the call, and the probe resolves the interface, after one call and after
//   two. TryAdd leaves the app's own; a plain Add, a Replace or a decorator does not.
//
// Every resolution runs on a thread of its own and is abandoned after --timeout seconds (10 by default). A hang may hold
// the provider's lock, so the services are built again and the rest asked of the new provider. The whole run stops after
// --deadline seconds (300 by default), writing what it measured and naming the step it was in.
//
// usage: dotnet run scripts/registration-probe.cs -- [--configuration Debug|Release] [--experimental] [--out <file>]
//                                                    [--timeout <seconds>] [--deadline <seconds>]
// Run it inside the repository, after a build in that configuration: it reads each project's own output, and finds the
// packages they depend on in the outputs of the tests and the samples. It exits 1 when a resolution hung or threw, when
// Build() refused the registrations, or when a contract assembly could not be loaded; 3 when the deadline passed.
#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
// The web SDK runs a program in its project's folder, which for a file is scripts/; the repository is found from the
// folder it was started in.
#:property RunWorkingDirectory=$(MSBuildStartupDirectory)
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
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
        case "--configuration" when i + 1 < args.Length:
            configuration = args[++i];
            break;
        case "--experimental":
            classes.Add("experimental");
            break;
        case "--out" when i + 1 < args.Length:
            outPath = Path.GetFullPath(args[++i]);
            break;
        case "--timeout" when i + 1 < args.Length && int.TryParse(args[i + 1], out var seconds) && seconds > 0:
            timeout = TimeSpan.FromSeconds(seconds);
            i++;
            break;
        case "--deadline" when i + 1 < args.Length && int.TryParse(args[i + 1], out var total) && total > 0:
            deadline = TimeSpan.FromSeconds(total);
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
var problems = new List<string>();
var summaries = new List<string>();
var sections = new StringBuilder();
var progress = new object();

// The deadline: whatever happens, the run ends, with what it measured, and says where it was.
var watchdog = new Thread(() =>
{
    Thread.Sleep(deadline);
    lock (progress)
    {
        report.Line();
        report.Line($"**The probe stopped after {deadline.TotalSeconds:0} s, in this step:** {Report.Step}. What it measured before:");
        report.Line();
        report.Line(Report.Header);
        foreach (var summary in summaries) report.Line(summary);
        report.Append(sections.ToString());
    }
    report.Flush();
    Console.Error.WriteLine($"registration-probe: stopped after {deadline.TotalSeconds:0} s, in: {Report.Step}");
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
    var name = Regex.Match(File.ReadAllText(project), "<AssemblyName>([^<$]*)</AssemblyName>") is { Success: true } declared
        ? declared.Groups[1].Value.Trim()
        : Path.GetFileNameWithoutExtension(project);
    var bin = Path.Combine(Path.GetDirectoryName(project)!, "bin", configuration);
    if (!Directory.Exists(bin)) continue;
    var built = Directory.GetFiles(bin, name + ".dll", SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
    if (built is null) continue;
    located.TryAdd(name, built);
    if (SurfaceClass(built) is { } surface) surfaceOf[name] = surface;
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
        problems.Add($"{name} could not be loaded: {FirstLine(exception.Message)}");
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
        problems.Add($"{assembly.GetName().Name}'s types could not be read: {FirstLine(exception.Message)}");
        continue;
    }
    extensions.AddRange(types.Where(type => type is { IsAbstract: true, IsSealed: true })
        .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        .Where(method => method.IsDefined(typeof(ExtensionAttribute), false)
            && method.GetParameters() is [var first, ..] && first.ParameterType == typeof(IServiceCollection)));
}
extensions = extensions.OrderBy(method => Name(method), StringComparer.Ordinal).ToList();
var addUI = extensions.FirstOrDefault(method => method.DeclaringType?.FullName == "eQuantic.UI.Server.UIExtensions" && method.Name == "AddUI");

report.Line($"# What the SDK registers, measured from the {configuration} build");
report.Line();
if (Commit(root) is { } commit) report.Line($"Commit: `{commit}`.");
report.Line();
report.Line($"Each public extension method on `IServiceCollection` of the assemblies read, called on the services of `WebApplication.CreateBuilder` in Development, "
    + "which validates scopes and every registration when the app is built. AddUI is called alone, and every other extension after one AddUI. "
    + $"Each resolution was given {timeout.TotalSeconds:0} s.");
report.Line();
report.Line($"Assemblies read ({contracts.Count}): {string.Join(", ", contracts.Select(assembly => assembly.GetName().Name))}.");
if (addUI is null) problems.Add("eQuantic.UI.Server.UIExtensions.AddUI is not among the extensions read");

foreach (var extension in extensions)
{
    Report.Step = Name(extension);
    if (Arguments(extension, out var why) is not { } arguments)
    {
        lock (progress) summaries.Add($"| `{Name(extension)}` | not called: {why} | | | | |");
        continue;
    }

    var prelude = extension == addUI || addUI is null ? null : addUI;
    void Call(IServiceCollection services) => extension.Invoke(null, [services, .. arguments]);
    void Arrange(IServiceCollection services)
    {
        if (prelude is not null) prelude.Invoke(null, [services, .. Arguments(prelude, out _)!]);
    }

    var section = new StringBuilder();
    section.Append($"\n## `{Name(extension)}`\n");
    if (prelude is not null) section.Append("\nCalled after one `AddUI()`.\n");

    // One call.
    Report.Step = $"{Name(extension)}, one call";
    var once = Measure(services => { Arrange(services); }, Call, null, timeout);
    section.Append("\n### One call\n\n");
    section.Append(once.Added.Count == 0 ? "It adds nothing.\n" : $"It adds {once.Added.Count} registrations:\n\n" + string.Concat(once.Added.OrderBy(ShowRegistration, StringComparer.Ordinal).Select(descriptor => $"- {ShowRegistration(descriptor)}\n")));
    section.Append(once.Outcome());

    // A second call.
    Report.Step = $"{Name(extension)}, two calls";
    var twice = Measure(services => { Arrange(services); Call(services); }, Call, once.Added, timeout);
    section.Append($"\n### A second call\n\n");
    section.Append(twice.Added.Count == 0 ? "It adds nothing.\n" : $"It adds {twice.Added.Count} registrations:\n\n" + string.Concat(twice.Added.OrderBy(ShowRegistration, StringComparer.Ordinal).Select(descriptor => $"- {ShowRegistration(descriptor)}\n")));
    section.Append(twice.Removed.Count == 0 ? "\nIt removes nothing.\n" : $"\nIt removes {twice.Removed.Count}:\n\n" + string.Concat(twice.Removed.OrderBy(ShowRegistration, StringComparer.Ordinal).Select(descriptor => $"- {ShowRegistration(descriptor)}\n")));
    section.Append(twice.Outcome());

    // An app's own registration, made first.
    var replaceable = once.Added.Where(descriptor => !descriptor.IsKeyedService && descriptor.ServiceType.IsInterface && !descriptor.ServiceType.ContainsGenericParameters
            && !ManyByDesign(descriptor.ServiceType))
        .GroupBy(descriptor => descriptor.ServiceType).Where(group => group.Count() == 1).Select(group => group.Key)
        .OrderBy(service => Show(service), StringComparer.Ordinal).ToList();
    var ownOnce = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
    var ownTwice = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
    foreach (var service in replaceable)
    {
        if (Stand(service) is not { } own)
        {
            Add(ownOnce, "not asked: nothing can stand in for it", Show(service));
            continue;
        }
        Report.Step = $"{Name(extension)}, the app's own {Show(service)}, one call";
        Add(ownOnce, Own(service, own, services => { services.AddSingleton(service, own); Arrange(services); Call(services); }, timeout), Show(service));
        Report.Step = $"{Name(extension)}, the app's own {Show(service)}, two calls";
        Add(ownTwice, Own(service, own, services => { services.AddSingleton(service, own); Arrange(services); Call(services); Call(services); }, timeout), Show(service));
    }
    section.Append("\n### An app's own registration, made first\n\n");
    if (replaceable.Count == 0)
    {
        section.Append("One call registers no interface once, so there is nothing an app's own could stand in for.\n");
    }
    else
    {
        section.Append($"For each of the {replaceable.Count} interfaces one call registers once, an instance standing in for the app's own was registered before the call.\n");
        section.Append("\nAfter one call:\n\n");
        foreach (var (outcome, services) in ownOnce) section.Append($"- {outcome} ({services.Count}): {string.Join(", ", services.Select(service => $"`{service}`"))}\n");
        section.Append("\nAfter two calls:\n\n");
        foreach (var (outcome, services) in ownTwice) section.Append($"- {outcome} ({services.Count}): {string.Join(", ", services.Select(service => $"`{service}`"))}\n");
    }

    var replaced = ownOnce.Where(pair => !pair.Key.StartsWith("the app's own", StringComparison.Ordinal) && !pair.Key.StartsWith("not asked", StringComparison.Ordinal)).Sum(pair => pair.Value.Count);
    var hung = once.Hung.Count + twice.Hung.Count + ownOnce.Concat(ownTwice).Where(pair => pair.Key.StartsWith("did not return", StringComparison.Ordinal)).Sum(pair => pair.Value.Count);
    var threw = once.Threw.Count + twice.Threw.Count + ownOnce.Concat(ownTwice).Where(pair => pair.Key.StartsWith("threw", StringComparison.Ordinal)).Sum(pair => pair.Value.Count);
    var refused = (once.Refused is null ? 0 : 1) + (twice.Refused is null ? 0 : 1);
    lock (progress)
    {
        summaries.Add($"| `{Name(extension)}` | {once.Added.Count} | {twice.Added.Count} added, {twice.Removed.Count} removed | {replaced} of {replaceable.Count} | {threw} threw, {refused} refused at Build() | {hung} |");
        sections.Append(section);
    }
    if (hung > 0) problems.Add($"{Name(extension)}: {hung} resolutions did not return within {timeout.TotalSeconds:0} s");
    if (threw > 0) problems.Add($"{Name(extension)}: {threw} resolutions threw");
    if (refused > 0) problems.Add($"{Name(extension)}: Build() refused the registrations {refused} times");
}

Report.Step = "writing the report";
Monitor.Enter(progress);
report.Line();
report.Line(Report.Header);
foreach (var summary in summaries) report.Line(summary);
if (problems.Count > 0)
{
    report.Line();
    report.Line("**What the probe found wrong, or could not do:**");
    report.Line();
    foreach (var problem in problems) report.Line($"- {problem}");
}
report.Append(sections.ToString());
report.Flush();
foreach (var problem in problems) Console.Error.WriteLine($"registration-probe: {problem}");
return problems.Count == 0 ? 0 : 1;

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

// One scenario: the services arranged, then the call measured, then the app built and what the call added resolved.
static Measured Measure(Action<IServiceCollection> arrange, Action<IServiceCollection> call, IReadOnlyCollection<ServiceDescriptor>? alsoResolve, TimeSpan timeout)
{
    var builder = Builder();
    arrange(builder.Services);
    var before = builder.Services.ToHashSet(ReferenceEqualityComparer.Instance);
    call(builder.Services);
    var after = builder.Services.ToHashSet(ReferenceEqualityComparer.Instance);
    var added = builder.Services.Where(descriptor => !before.Contains(descriptor)).ToList();
    var removed = before.Cast<ServiceDescriptor>().Where(descriptor => !after.Contains(descriptor)).ToList();
    var measured = new Measured(added, removed);

    // Build() validates every registration in Development. When it refuses them, the same services are built again
    // without the validation, so what resolves can still be asked.
    var app = RunOrFail(() => builder.Build(), timeout, out var failure);
    if (failure is not null)
    {
        measured.Refused = failure;
        var lenient = Builder(validate: false);
        arrange(lenient.Services);
        call(lenient.Services);
        app = RunOrFail(() => lenient.Build(), timeout, out failure);
        if (failure is not null) { measured.Refused += $"; built without validation, it still fails: {failure}"; return measured; }
    }

    var asked = added.Concat(alsoResolve ?? []).Where(descriptor => !descriptor.ServiceType.ContainsGenericParameters)
        .Select(descriptor => (descriptor.ServiceType, Key: descriptor.IsKeyedService ? descriptor.ServiceKey : null))
        .Distinct().OrderBy(service => Show(service.ServiceType), StringComparer.Ordinal).ToList();
    // Never disposed: a resolution that hung may hold the scope's lock. After a hang the same services are built
    // again, without validation, and the rest are asked of the new provider.
    var scope = app!.Services.CreateScope();
    foreach (var (service, key) in asked)
    {
        var name = key is null ? Show(service) : $"{Show(service)} (keyed {key})";
        Run(() => key is null
                ? scope.ServiceProvider.GetServices(service).ToList()
                : ((IKeyedServiceProvider)scope.ServiceProvider).GetKeyedServices(service, key).ToList(),
            timeout, out var problem, out var hung);
        if (hung)
        {
            measured.Hung.Add(name);
            var again = Builder(validate: false);
            arrange(again.Services);
            call(again.Services);
            var rebuilt = RunOrFail(() => again.Build(), timeout, out _);
            if (rebuilt is null) return measured;
            scope = rebuilt.Services.CreateScope();
        }
        else if (problem is not null) measured.Threw.Add($"`{name}`: {problem}");
        else measured.Resolved++;
    }
    return measured;
}

// An app's own instance of a service, registered first: which instance the app gets after the extension ran.
static string Own(Type service, object own, Action<IServiceCollection> arrange, TimeSpan timeout)
{
    var builder = Builder(validate: false);
    arrange(builder.Services);
    var app = RunOrFail(() => builder.Build(), timeout, out var failure);
    if (failure is not null) return $"the app was not built: {failure}";
    // Never disposed: a resolution that hung may hold the scope's lock.
    var scope = app!.Services.CreateScope();
    var resolved = Run(() => scope.ServiceProvider.GetService(service), timeout, out var problem, out var hung);
    if (hung) return $"did not return within {timeout.TotalSeconds:0} s";
    if (problem is not null) return $"threw: {problem}";
    var registered = builder.Services.Count(descriptor => descriptor.ServiceType == service && !descriptor.IsKeyedService);
    return ReferenceEquals(resolved, own) ? "the app's own is resolved"
        : resolved is null ? "nothing is resolved"
        : $"`{Show(resolved.GetType())}` is resolved, not the app's own, and the service is registered {Times(registered)}";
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

static WebApplicationBuilder Builder(bool validate = true)
{
    var content = Path.Combine(Path.GetTempPath(), "eq-registration-probe");
    Directory.CreateDirectory(content);
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions
    {
        EnvironmentName = Environments.Development,
        ApplicationName = "RegistrationProbe",
        ContentRootPath = content,
        Args = [],
    });
    builder.Logging.ClearProviders();
    if (!validate) builder.Host.UseDefaultServiceProvider(options => { options.ValidateScopes = false; options.ValidateOnBuild = false; });
    return builder;
}

// A step on a thread of its own, abandoned when it does not return in time: a hang is reported, never waited out.
static T? RunOrFail<T>(Func<T> step, TimeSpan timeout, out string? problem)
{
    var value = Run(step, timeout, out problem, out var hung);
    if (hung) problem = $"did not return within {timeout.TotalSeconds:0} s";
    return value;
}

static T? Run<T>(Func<T> step, TimeSpan timeout, out string? problem, out bool hung)
{
    T? value = default;
    Exception? thrown = null;
    var thread = new Thread(() =>
    {
        try { value = step(); }
        catch (Exception exception) { thrown = exception; }
    }) { IsBackground = true };
    thread.Start();
    hung = !thread.Join(timeout);
    problem = hung ? null : thrown is null ? null : Describe(thrown);
    return hung ? default : value;
}

static string Describe(Exception exception)
{
    while (exception is TargetInvocationException or AggregateException && exception.InnerException is { } inner) exception = inner;
    return $"{exception.GetType().Name}: {FirstLine(exception.Message)}";
}

static string FirstLine(string text) => text.Split('\n')[0].Trim();

// The framework's services an app registers many of, which a single resolution does not ask about.
static bool ManyByDesign(Type service) =>
    service == typeof(IStartupFilter) || service == typeof(IHostedService)
    || service.FullName == "Microsoft.AspNetCore.Authorization.IAuthorizationHandler"
    || (service.IsGenericType && service.Namespace == "Microsoft.Extensions.Options");

static string Times(int count) => count == 1 ? "once" : $"{count} times";

static void Add(SortedDictionary<string, List<string>> outcomes, string outcome, string service)
{
    if (!outcomes.TryGetValue(outcome, out var services)) outcomes[outcome] = services = [];
    services.Add(service);
}

static string Name(MethodInfo method) => $"{method.DeclaringType?.FullName}.{method.Name}";

// A type as C# writes it, without its namespace.
static string Show(Type type)
{
    if (type.IsGenericParameter) return type.Name;
    var name = type.Name;
    var tick = name.IndexOf('`');
    if (tick >= 0) name = name[..tick];
    var arguments = type.IsGenericType ? type.GetGenericArguments().Skip(type.DeclaringType?.GetGenericArguments().Length ?? 0).ToList() : [];
    var written = arguments.Count == 0 ? name : $"{name}<{string.Join(", ", arguments.Select(Show))}>";
    return type.IsNested && type.DeclaringType is { } declaring && !type.IsGenericParameter ? $"{Show(declaring)}.{written}" : written;
}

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

/// <summary>What one scenario measured: the registrations a call added and removed, and how each service resolved.</summary>
sealed class Measured(List<ServiceDescriptor> added, List<ServiceDescriptor> removed)
{
    public List<ServiceDescriptor> Added { get; } = added;
    public List<ServiceDescriptor> Removed { get; } = removed;
    public string? Refused { get; set; }
    public int Resolved { get; set; }
    public List<string> Threw { get; } = [];
    public List<string> Hung { get; } = [];

    public string Outcome()
    {
        var text = new StringBuilder("\n");
        if (Refused is not null) text.Append($"`Build()` refused the registrations: {Refused}\n\n");
        text.Append($"Resolved: {Resolved} services.\n");
        if (Threw.Count > 0) text.Append($"\nThrew ({Threw.Count}):\n\n").Append(string.Concat(Threw.Order(StringComparer.Ordinal).Select(line => $"- {line}\n")));
        if (Hung.Count > 0) text.Append($"\nDid not return ({Hung.Count}): {string.Join(", ", Hung.Select(name => $"`{name}`"))}. After each, the services were built again and the rest asked of the new provider.\n");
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
    public const string Header = "| Extension | Registrations from one call | A second call | An app's own, made first, not resolved after one call | Resolutions that failed | Resolutions that hung |\n|---|---|---|---|---|---|";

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
