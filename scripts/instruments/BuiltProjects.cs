using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Instruments;

/// <summary>
/// The projects of src/ and the assemblies their build wrote, found the one way both instruments find them: every
/// project file under src/, never a folder's name (three icon packs live in folders named otherwise, #2355).
/// </summary>
public static class BuiltProjects
{
    /// <summary>
    /// Every project of src/ whose build wrote its assembly in this configuration. A project that declares a public
    /// API (PublicAPI.Shipped.txt) is asked of MSBuild: its assembly's name, its surface class, its output, and every
    /// file it compiles, linked ones included. One of the <paramref name="classes"/> read that was not built, that is
    /// older than a file it compiles, a project file or a Directory.Build file above it, or that carries no surface
    /// class is named in <paramref name="failures"/>; a stale one is left out, and one with no class is returned with
    /// none. A project that declares no API ships no assembly an app compiles against, and is read only when its
    /// output is where its name says. MSBuild evaluates the projects a few at a time, <see cref="Parallelism"/> of
    /// them, and the answers are read in the projects' order, so the result and the failures do not depend on which
    /// evaluation ended first. An evaluation that does not answer within <paramref name="evaluationTimeout"/>
    /// (<see cref="EvaluationTimeout"/> when none is given) is stopped with every process it started, and one that
    /// fails says why, in its own project's failure.
    /// </summary>
    public static IReadOnlyList<BuiltProject> Find(string root, string configuration, IReadOnlySet<string> classes, ICollection<string> failures,
        TimeSpan? evaluationTimeout = null)
    {
        var timeout = evaluationTimeout ?? EvaluationTimeout;
        var projects = Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Where(path => !Repository.InBuildOutput(root, path)).Order(StringComparer.Ordinal).ToList();
        var declares = projects.Select(project => File.Exists(Path.Combine(Path.GetDirectoryName(project)!, "PublicAPI.Shipped.txt"))).ToList();
        var evaluations = new Evaluation?[projects.Count];
        var refusals = new string?[projects.Count];
        Parallel.For(0, projects.Count, new ParallelOptions { MaxDegreeOfParallelism = Parallelism }, index =>
        {
            if (declares[index]) evaluations[index] = Evaluate(projects[index], configuration, timeout, out refusals[index]);
        });

        var found = new List<BuiltProject>();
        for (var index = 0; index < projects.Count; index++)
        {
            var project = projects[index];
            if (!declares[index])
            {
                if (DeclaredAssemblyName(project) is { } own && Built(project, configuration, own) is { } output)
                    found.Add(new BuiltProject(project, own, output, SurfaceClass(output), false));
                continue;
            }

            if (evaluations[index] is not { } evaluation)
            {
                failures.Add($"{Repository.Relative(root, project)} declares a public API, and MSBuild could not evaluate it: {refusals[index]}");
                continue;
            }
            var path = evaluation.TargetPath is { Length: > 0 } target && File.Exists(target)
                ? target
                : Built(project, configuration, evaluation.AssemblyName);
            if (path is null)
            {
                if (evaluation.Surface is null || classes.Contains(evaluation.Surface))
                    failures.Add($"{evaluation.AssemblyName} ({evaluation.Surface ?? "no surface class"}) was not built in {configuration}");
                continue;
            }

            var surface = SurfaceClass(path);
            if (surface is null)
                failures.Add($"{evaluation.AssemblyName} carries no surface class: it was built before Directory.Build.targets wrote one, so build it again");
            else if (classes.Contains(surface) && Stale(root, project, path, evaluation.Compiled) is { } newer)
            {
                failures.Add($"{evaluation.AssemblyName} is older than {Repository.Relative(root, newer)}: build it again");
                continue;
            }
            found.Add(new BuiltProject(project, evaluation.AssemblyName, path, surface, true));
        }
        return found;
    }

    /// <summary>How many MSBuild evaluations run at once: half the processors, between one and four, so finding the
    /// projects stays light on a machine that other builds share.</summary>
    public static int Parallelism { get; } = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    /// <summary>How long one project's evaluation may take before it is stopped: it takes about half a second, and a
    /// stuck one would otherwise hold the instrument, and the build lock it runs under, for ever.</summary>
    public static TimeSpan EvaluationTimeout { get; } = TimeSpan.FromMinutes(2);

    /// <summary>The surface class a build stamped into an assembly, read from its metadata without loading it.</summary>
    public static string? SurfaceClass(string path)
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
            if (parent.Kind != HandleKind.TypeReference
                || reader.GetString(reader.GetTypeReference((TypeReferenceHandle)parent).Name) != "AssemblyMetadataAttribute") continue;
            var blob = reader.GetBlobReader(attribute.Value);
            if (blob.ReadUInt16() != 1) continue;
            if (blob.ReadSerializedString() == "eQuantic.Surface") return blob.ReadSerializedString();
        }
        return null;
    }

    /// <summary>The &lt;AssemblyName&gt; a project file writes, or its file's name when it writes none; null when it
    /// computes one.</summary>
    private static string? DeclaredAssemblyName(string project)
    {
        var match = Regex.Match(File.ReadAllText(project), "<AssemblyName>([^<]*)</AssemblyName>");
        if (!match.Success) return Path.GetFileNameWithoutExtension(project);
        return match.Groups[1].Value.Contains("$(", StringComparison.Ordinal) ? null : match.Groups[1].Value.Trim();
    }

    /// <summary>A project's own output, bin/&lt;configuration&gt;/&lt;tfm&gt;/&lt;name&gt;.dll: in the target frameworks the project
    /// names, the newest of them, and anywhere under bin/&lt;configuration&gt; only when it names none.</summary>
    private static string? Built(string project, string configuration, string name)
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

    /// <summary>The newest input that is newer than the assembly, or null when the build is current. The inputs are what
    /// MSBuild compiles for the project, linked files included, the project file, and every Directory.Build.props and
    /// Directory.Build.targets between the project and the root.</summary>
    private static string? Stale(string root, string project, string built, IReadOnlyList<string> compiled)
    {
        var inputs = new List<string>(compiled) { project };
        for (var folder = Path.GetDirectoryName(project); folder is not null && folder.Length >= root.Length; folder = Path.GetDirectoryName(folder))
            inputs.AddRange(new[] { "Directory.Build.props", "Directory.Build.targets" }.Select(name => Path.Combine(folder, name)).Where(File.Exists));
        var newest = inputs.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        return newest is not null && File.GetLastWriteTimeUtc(newest) > File.GetLastWriteTimeUtc(built) ? newest : null;
    }

    /// <summary>What MSBuild says of a project in this configuration, or null with <paramref name="refusal"/> saying why:
    /// a process that could not start, an evaluation that did not answer in time, which is stopped with the processes it
    /// started, the first line MSBuild wrote about an evaluation that failed, or an answer that is not the one asked
    /// for. Each project keeps its own reason, whatever happened to the others.</summary>
    private static Evaluation? Evaluate(string project, string configuration, TimeSpan timeout, out string? refusal)
    {
        refusal = null;
        try
        {
            var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in new[] { "msbuild", project, "-nologo", $"-p:Configuration={configuration}",
                         "-getProperty:AssemblyName", "-getProperty:_EqSurface", "-getProperty:TargetPath", "-getItem:Compile" })
                start.ArgumentList.Add(argument);
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(timeout))
            {
                refusal = $"it did not answer within {timeout.TotalSeconds:0} s, and was stopped";
                try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                return null;
            }
            if (!Task.WaitAll([output, errors], timeout))
            {
                refusal = $"its output did not end within {timeout.TotalSeconds:0} s of its exit";
                return null;
            }
            if (process.ExitCode != 0)
            {
                refusal = $"exit code {process.ExitCode}: {FirstLine(errors.Result) ?? FirstLine(output.Result, "error") ?? FirstLine(output.Result) ?? "it wrote nothing"}";
                return null;
            }

            var document = JsonDocument.Parse(output.Result).RootElement;
            var properties = document.GetProperty("Properties");
            string? Get(string name) => properties.TryGetProperty(name, out var value) && value.GetString() is { Length: > 0 } text ? text : null;
            var compiled = document.TryGetProperty("Items", out var items) && items.TryGetProperty("Compile", out var compile)
                ? compile.EnumerateArray().Select(item => item.GetProperty("FullPath").GetString()).OfType<string>().ToList()
                : [];
            return new Evaluation(Get("AssemblyName") ?? Path.GetFileNameWithoutExtension(project), Get("_EqSurface"), Get("TargetPath"), compiled);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            refusal = $"{exception.GetType().Name}: {FirstLine(exception.Message) ?? "no message"}";
            return null;
        }
    }

    /// <summary>The first line of a text that is not blank, and holds <paramref name="containing"/> when one is given.</summary>
    private static string? FirstLine(string text, string? containing = null) =>
        text.Split('\n').Select(line => line.Trim())
            .FirstOrDefault(line => line.Length > 0 && (containing is null || line.Contains(containing, StringComparison.OrdinalIgnoreCase)));
}
