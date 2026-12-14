// The developer surface's shape, read from the built assemblies, for the architecture review
// (.claude/skills/architecture-review, #2355).
//
// PublicAPI.Shipped.txt holds every public signature and is the review's list of WHAT an app reaches. It does not say
// how a type may be used: whether a class is sealed, whether a record can be derived from, what an app could override.
// This reads that from the metadata of the assemblies the build wrote, with nothing loaded, and prints it as Markdown:
//
// - the classes and records an app may derive from although they declare nothing to override and nothing here derives
//   from them, the candidates to seal;
// - the types open for derivation on purpose: their abstract, virtual and protected members, and what derives from them;
// - the interfaces, and how many types here implement each;
// - the public properties an app may set after construction, outside the init-only and record shapes;
// - the public static fields that are not read-only.
//
// An assembly is read when the build stamped it [assembly: AssemblyMetadata("eQuantic.Surface", "contract")]
// (Directory.Build.targets), or "experimental" too with --experimental. Every assembly of this repository's src/ is read
// for derivations and implementations, so a class one of our own assemblies derives from is not a candidate.
//
// usage: dotnet run scripts/surface-inventory.cs -- [--configuration Debug|Release] [--experimental]
// Build the solution in that configuration first. A project that declares a public API (PublicAPI.Shipped.txt) and was
// not built is asked its surface class by MSBuild, which is where the class is derived, and when it is one this reads,
// the run names it and fails: a review that missed an assembly would read as complete.
#:property PublishAot=false
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

var configuration = "Debug";
var classes = new HashSet<string>(StringComparer.Ordinal) { "contract" };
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
        default:
            Console.Error.WriteLine("usage: surface-inventory.cs [--configuration Debug|Release] [--experimental]");
            return 2;
    }
}

var root = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(root, "Directory.Build.props")))
{
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("run it inside the repository");
}

// Each project's own output: src/<Project>/bin/<Configuration>/<tfm>/<Project>.dll, the newest when it targets several.
var assemblies = new List<Assembly>();
var missing = new List<string>();
foreach (var project in Directory.GetDirectories(Path.Combine(root, "src")).Order(StringComparer.Ordinal))
{
    var name = Path.GetFileName(project);
    var file = Path.Combine(project, name + ".csproj");
    if (!File.Exists(file)) continue;
    var built = Directory.Exists(Path.Combine(project, "bin", configuration))
        ? Directory.GetFiles(Path.Combine(project, "bin", configuration), name + ".dll", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault()
        : null;
    if (built is not null)
    {
        assemblies.Add(Assembly.Read(built));
    }
    else if (File.Exists(Path.Combine(project, "PublicAPI.Shipped.txt")) && SurfaceOf(file) is var surfaceClass
        && (surfaceClass is null || classes.Contains(surfaceClass)))
    {
        missing.Add(surfaceClass is null ? $"{name} (MSBuild could not say its surface class)" : name);
    }
}

var surface = assemblies.Where(assembly => assembly.Surface is { } kind && classes.Contains(kind)).ToList();
var everyType = assemblies.SelectMany(assembly => assembly.Types).ToList();
var derived = everyType.Where(type => type.BaseType is not null)
    .GroupBy(type => type.BaseType!, StringComparer.Ordinal)
    .ToDictionary(group => group.Key, group => group.Select(type => type.Name).Order(StringComparer.Ordinal).ToList(), StringComparer.Ordinal);
var implemented = everyType.SelectMany(type => type.Interfaces.Select(contract => (contract, type.Name)))
    .GroupBy(pair => pair.contract, StringComparer.Ordinal)
    .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

Console.WriteLine($"# The developer surface, read from the {configuration} build");
Console.WriteLine();
Console.WriteLine($"Assemblies read: {string.Join(", ", surface.Select(assembly => $"{assembly.Name} ({assembly.Surface})"))}.");
if (missing.Count > 0)
{
    Console.WriteLine();
    Console.WriteLine($"**Not built, so not read:** {string.Join(", ", missing)}. Build the solution in {configuration} and run this again.");
}

var visible = surface.SelectMany(assembly => assembly.Types.Where(type => type.Visible)).ToList();

Section("Open to derivation, with nothing to override",
    "Public classes and records that are neither sealed, abstract nor static, declare no virtual, abstract or protected member of their own, and that no assembly here derives from. Each is a candidate to seal: an app can derive from it today, and sealing it after 1.0 is a break.",
    visible.Where(type => type.Kind is "class" or "record" && !type.Sealed && !type.Abstract && !type.Static
            && type.OwnExtensionPoints.Count == 0 && !derived.ContainsKey(type.Name))
        .Select(type => $"`{type.Name}` ({type.Kind})"));

Section("Open to derivation on purpose",
    "Public types an app may derive from that declare members to override or protected members to use, with those members and what derives from them here. Each is an extension point the review confirms or closes.",
    visible.Where(type => type.Kind is "class" or "record" && !type.Sealed && !type.Static
            && (type.Abstract || type.OwnExtensionPoints.Count > 0 || derived.ContainsKey(type.Name)))
        .Select(type =>
        {
            var members = type.OwnExtensionPoints.Count == 0 ? "no member of its own" : string.Join(", ", type.OwnExtensionPoints.Select(member => $"`{member}`"));
            var by = derived.TryGetValue(type.Name, out var subtypes) ? $"; derived here by {subtypes.Count}" : "";
            return $"`{type.Name}`{(type.Abstract ? " (abstract)" : "")}: {members}{by}";
        }));

Section("Interfaces",
    "Every public interface, with how many types across this repository's assemblies implement it. One with no implementation here is a contract only an app fills; one implemented once may be a seam nobody else needs.",
    visible.Where(type => type.Kind == "interface")
        .Select(type => $"`{type.Name}`: implemented by {implemented.GetValueOrDefault(type.Name)}"));

Section("Settable after construction",
    "Public properties with a public setter that is not init-only, on public classes and structs. Each is state an app can change after it built the value; the review decides whether it should be an init or a constructor argument.",
    visible.Where(type => type.SettableProperties.Count > 0)
        .Select(type => $"`{type.Name}`: {string.Join(", ", type.SettableProperties.Select(property => $"`{property}`"))}"));

Section("Static fields an app can write",
    "Public static fields that are not read-only or constant.",
    visible.SelectMany(type => type.WritableStaticFields.Select(field => $"`{type.Name}.{field}`")));

Console.WriteLine();
Console.WriteLine($"Public types read: {visible.Count} ({string.Join(", ", visible.GroupBy(type => type.Kind).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Key} {group.Count()}"))}).");
return missing.Count == 0 ? 0 : 1;

// The surface class MSBuild derives for a project (_EqSurface, Directory.Build.targets), or null when it cannot evaluate it.
static string? SurfaceOf(string project)
{
    var start = new System.Diagnostics.ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in new[] { "msbuild", project, "-getProperty:_EqSurface", "-nologo" }) start.ArgumentList.Add(argument);
    using var process = System.Diagnostics.Process.Start(start)!;
    var output = process.StandardOutput.ReadToEnd().Trim();
    process.StandardError.ReadToEnd();
    process.WaitForExit();
    return process.ExitCode == 0 && output.Length > 0 ? output : null;
}

static void Section(string title, string what, IEnumerable<string> lines)
{
    var list = lines.Order(StringComparer.Ordinal).ToList();
    Console.WriteLine();
    Console.WriteLine($"## {title} ({list.Count})");
    Console.WriteLine();
    Console.WriteLine(what);
    Console.WriteLine();
    foreach (var line in list) Console.WriteLine($"- {line}");
}

/// <summary>One built assembly: its name, its surface class and the types it defines.</summary>
sealed record Assembly(string Name, string? Surface, IReadOnlyList<TypeShape> Types)
{
    public static Assembly Read(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var types = reader.TypeDefinitions.Select(handle => TypeShape.Read(reader, handle))
            .Where(type => type is not null).Select(type => type!).ToList();
        return new Assembly(Path.GetFileNameWithoutExtension(path), Metadata(reader).GetValueOrDefault("eQuantic.Surface"), types);
    }

    /// <summary>The assembly's AssemblyMetadata pairs: the attribute's blob is the prolog and two serialized strings.</summary>
    private static Dictionary<string, string> Metadata(MetadataReader reader)
    {
        var pairs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = reader.GetCustomAttribute(handle);
            if (TypeShape.AttributeName(reader, attribute) != "System.Reflection.AssemblyMetadataAttribute") continue;
            var blob = reader.GetBlobReader(attribute.Value);
            if (blob.ReadUInt16() != 1) continue;
            var key = blob.ReadSerializedString();
            var value = blob.ReadSerializedString();
            if (key is not null && value is not null) pairs[key] = value;
        }
        return pairs;
    }
}

/// <summary>What the review asks of one type: its kind, how it may be derived from, and what an app can change on it.</summary>
sealed record TypeShape(
    string Name,
    string Kind,
    bool Visible,
    bool Sealed,
    bool Abstract,
    bool Static,
    string? BaseType,
    IReadOnlyList<string> Interfaces,
    IReadOnlyList<string> OwnExtensionPoints,
    IReadOnlyList<string> SettableProperties,
    IReadOnlyList<string> WritableStaticFields)
{
    public static TypeShape? Read(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle);
        var simple = reader.GetString(definition.Name);
        // The module's own <Module> type, and what the compiler writes for lambdas, iterators and the like.
        if (simple == "<Module>" || simple.Contains('<')) return null;

        var attributes = definition.Attributes;
        var methods = definition.GetMethods().Select(reader.GetMethodDefinition).ToList();
        var isInterface = (attributes & TypeAttributes.Interface) != 0;
        var baseType = definition.BaseType.IsNil ? null : FullName(reader, definition.BaseType);
        var isValueType = baseType is "System.ValueType" or "System.Enum";
        var isRecord = methods.Any(method => reader.GetString(method.Name) == "<Clone>$")
            || (isValueType && methods.Any(method => reader.GetString(method.Name) == "PrintMembers"));
        var kind = isInterface ? "interface"
            : baseType == "System.Enum" ? "enum"
            : baseType == "System.MulticastDelegate" ? "delegate"
            : isValueType ? (isRecord ? "record struct" : "struct")
            : isRecord ? "record" : "class";
        var sealedFlag = (attributes & TypeAttributes.Sealed) != 0;
        var abstractFlag = (attributes & TypeAttributes.Abstract) != 0;

        // Members an app reaches only by deriving: a virtual it may override that this type declares (a new slot, not
        // final), an abstract one, and a protected one. A record's own compiler-written virtuals are its shape, not a
        // decision, and are left out.
        var points = new List<string>();
        if (!isInterface && kind is "class" or "record")
        {
            foreach (var method in methods)
            {
                var name = reader.GetString(method.Name);
                if (name.Contains('<') || IsRecordMachinery(name)) continue;
                var flags = method.Attributes;
                var access = flags & MethodAttributes.MemberAccessMask;
                var reachable = access is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;
                var overridable = (flags & MethodAttributes.Virtual) != 0 && (flags & MethodAttributes.Final) == 0
                    && (flags & MethodAttributes.NewSlot) != 0;
                var isProtected = access is MethodAttributes.Family or MethodAttributes.FamORAssem;
                if (reachable && (overridable || isProtected))
                    points.Add((flags & MethodAttributes.Abstract) != 0 ? $"abstract {name}" : overridable ? $"virtual {name}" : $"protected {name}");
            }
        }

        var settable = new List<string>();
        if (!isInterface && kind is "class" or "struct")
        {
            foreach (var property in definition.GetProperties().Select(reader.GetPropertyDefinition))
            {
                var setter = property.GetAccessors().Setter;
                if (setter.IsNil) continue;
                var set = reader.GetMethodDefinition(setter);
                if ((set.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public) continue;
                if (IsInitOnly(reader, set)) continue;
                settable.Add(reader.GetString(property.Name));
            }
        }

        var statics = definition.GetFields().Select(reader.GetFieldDefinition)
            .Where(field => (field.Attributes & FieldAttributes.Static) != 0
                && (field.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public
                && (field.Attributes & (FieldAttributes.InitOnly | FieldAttributes.Literal)) == 0)
            .Select(field => reader.GetString(field.Name)).ToList();

        return new TypeShape(
            FullName(reader, handle),
            kind,
            IsVisible(reader, definition),
            sealedFlag && !abstractFlag,
            abstractFlag && !sealedFlag && !isInterface,
            abstractFlag && sealedFlag,
            baseType,
            definition.GetInterfaceImplementations()
                .Select(implementation => FullName(reader, reader.GetInterfaceImplementation(implementation).Interface)).ToList(),
            points.Distinct(StringComparer.Ordinal).ToList(),
            settable,
            statics);
    }

    /// <summary>The members the compiler writes into every record, which no developer declared.</summary>
    private static bool IsRecordMachinery(string name) =>
        name is "get_EqualityContract" or "PrintMembers" or "Equals" or "GetHashCode" or "ToString" or "Deconstruct";

    /// <summary>Whether a setter is init-only: its return type carries the IsExternalInit modifier.</summary>
    private static bool IsInitOnly(MetadataReader reader, MethodDefinition setter)
    {
        var blob = reader.GetBlobReader(setter.Signature);
        blob.ReadSignatureHeader();
        blob.ReadCompressedInteger(); // parameter count
        while (blob.RemainingBytes > 0)
        {
            var code = blob.ReadSignatureTypeCode();
            if (code is not (SignatureTypeCode.RequiredModifier or SignatureTypeCode.OptionalModifier)) return false;
            if (FullName(reader, blob.ReadTypeHandle()) == "System.Runtime.CompilerServices.IsExternalInit") return true;
        }
        return false;
    }

    /// <summary>Whether an app sees the type: public, or nested public or protected inside a type it sees.</summary>
    private static bool IsVisible(MetadataReader reader, TypeDefinition definition)
    {
        var visibility = definition.Attributes & TypeAttributes.VisibilityMask;
        if (visibility == TypeAttributes.Public) return true;
        if (visibility is not (TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem)) return false;
        return IsVisible(reader, reader.GetTypeDefinition(definition.GetDeclaringType()));
    }

    /// <summary>A type's name as the review writes it, its namespace and any type it is nested in included, generic arity
    /// kept (<c>List`1</c>), so a base type and its definition compare equal across assemblies.</summary>
    public static string FullName(MetadataReader reader, EntityHandle handle) => handle.Kind switch
    {
        HandleKind.TypeDefinition => FullName(reader, (TypeDefinitionHandle)handle),
        HandleKind.TypeReference => Reference(reader, (TypeReferenceHandle)handle),
        HandleKind.TypeSpecification => Specification(reader, (TypeSpecificationHandle)handle),
        _ => string.Empty,
    };

    private static string FullName(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle);
        var name = reader.GetString(definition.Name);
        var declaring = definition.GetDeclaringType();
        return declaring.IsNil
            ? Join(reader.GetString(definition.Namespace), name)
            : $"{FullName(reader, declaring)}.{name}";
    }

    private static string Reference(MetadataReader reader, TypeReferenceHandle handle)
    {
        var reference = reader.GetTypeReference(handle);
        var name = reader.GetString(reference.Name);
        return reference.ResolutionScope.Kind == HandleKind.TypeReference
            ? $"{Reference(reader, (TypeReferenceHandle)reference.ResolutionScope)}.{name}"
            : Join(reader.GetString(reference.Namespace), name);
    }

    /// <summary>A constructed generic base or interface (<c>Base&lt;int&gt;</c>) named by its definition.</summary>
    private static string Specification(MetadataReader reader, TypeSpecificationHandle handle)
    {
        var blob = reader.GetBlobReader(reader.GetTypeSpecification(handle).Signature);
        return blob.ReadSignatureTypeCode() == SignatureTypeCode.GenericTypeInstance
            && blob.ReadSignatureTypeCode() is SignatureTypeCode.TypeHandle or (SignatureTypeCode)0x11 or (SignatureTypeCode)0x12
                ? FullName(reader, blob.ReadTypeHandle())
                : string.Empty;
    }

    private static string Join(string space, string name) => space.Length == 0 ? name : $"{space}.{name}";

    public static string AttributeName(MetadataReader reader, CustomAttribute attribute)
    {
        EntityHandle type = attribute.Constructor.Kind switch
        {
            HandleKind.MemberReference => reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent,
            HandleKind.MethodDefinition => reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType(),
            _ => default,
        };
        return type.IsNil ? string.Empty : FullName(reader, type);
    }
}
