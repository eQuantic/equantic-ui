// compare.cs -- <folder a> <folder b> <name of a> <name of b>: two package sets of one commit, package by package.
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;

var (a, b, na, nb) = (args[0], args[1], args[2], args[3]);
string[] Names(string d) => [.. Directory.GetFiles(d, "*.nupkg").Select(p => Path.GetFileName(p)).Order(StringComparer.Ordinal)];
Console.WriteLine($"#### {na} against {nb}: {Names(a).Length} and {Names(b).Length} packages");
foreach (var n in Names(a).Except(Names(b))) Console.WriteLine($"  only {na} has {n}");
foreach (var n in Names(b).Except(Names(a))) Console.WriteLine($"  only {nb} has {n}");
var count = new SortedDictionary<string, int>(StringComparer.Ordinal);
var said = new List<string>();
void Count(string what, string? line = null) { count[what] = count.GetValueOrDefault(what) + 1; if (line != null) said.Add(line); }
foreach (var n in Names(a).Intersect(Names(b)))
{
    using var x = ZipFile.OpenRead(Path.Combine(a, n)); using var y = ZipFile.OpenRead(Path.Combine(b, n));
    Dictionary<string, byte[]> Read(ZipArchive z) => z.Entries.Where(e => !e.FullName.EndsWith('/') && !e.FullName.StartsWith("package/services/")).ToDictionary(e => e.FullName, e => { using var s = e.Open(); var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); });
    var (p, q) = (Read(x), Read(y));
    foreach (var e in p.Keys.Except(q.Keys)) Count("AN ENTRY ONLY ONE HAS", $"{n}: only {na} has {e}");
    foreach (var e in q.Keys.Except(p.Keys)) Count("AN ENTRY ONLY ONE HAS", $"{n}: only {nb} has {e}");
    foreach (var e in p.Keys.Intersect(q.Keys))
    {
        var (u, v) = (p[e], q[e]);
        if (u.AsSpan().SequenceEqual(v)) { Count("same bytes"); continue; }
        if (e is "_rels/.rels") { Count("the zip's own relations"); continue; }
        var ext = Path.GetExtension(e);
        if (ext == ".pdb") { Count("symbols (.pdb) differ"); continue; }
        if (ext is ".dll" or ".exe")
        {
            var why = Assembly(u, v);
            if (why.Length == 0) Count("assembly: same code, metadata and resources, another build id"); else Count("ASSEMBLY DIFFERS", $"{n}: {e}: {why}");
            continue;
        }
        var (s, t) = (Encoding.UTF8.GetString(u), Encoding.UTF8.GetString(v));
        if (s.Replace("\r\n", "\n") == t.Replace("\r\n", "\n")) { Count("LINE ENDINGS", $"{n}: {e}: line endings only ({na} {(s.Contains("\r\n") ? "CRLF" : "LF")}, {nb} {(t.Contains("\r\n") ? "CRLF" : "LF")})"); continue; }
        var (ls, lt) = (s.Split('\n'), t.Split('\n')); var at = Enumerable.Range(0, Math.Min(ls.Length, lt.Length)).FirstOrDefault(i => ls[i] != lt[i]);
        string Cut(string l) => l.Length > 150 ? l[..150] : l;
        Count("ANOTHER FILE DIFFERS", $"{n}: {e} ({u.Length} and {v.Length} bytes) line {at + 1}: {Cut(ls[at]).Trim()} || {Cut(lt[at]).Trim()}");
    }
}
foreach (var (k, v) in count) Console.WriteLine($"  {v,6}  {k}");
foreach (var l in said.Take(90)) Console.WriteLine("    " + l);
if (said.Count > 90) Console.WriteLine($"    and {said.Count - 90} more");

static string Assembly(byte[] u, byte[] v)
{
    try
    {
        using var p = new PEReader(new MemoryStream(u)); using var q = new PEReader(new MemoryStream(v));
        if (!p.HasMetadata || !q.HasMetadata) return "a native file with other bytes";
        var (f, g) = (Facts(p), Facts(q)); var said = new List<string>();
        foreach (var k in f.Keys)
        {
            var (l, r) = (f[k].Except(g[k]).ToArray(), g[k].Except(f[k]).ToArray());
            if (l.Length + r.Length > 0) said.Add($"{k}: {l.Length} and {r.Length} of its own, as [{string.Join(" ; ", l.Take(2)).Replace('\n', ' ')}] and [{string.Join(" ; ", r.Take(2)).Replace('\n', ' ')}]");
        }
        return string.Join(" | ", said);
    }
    catch (Exception e) { return $"could not be read: {e.GetType().Name}: {e.Message}"; }
}

// What an assembly is, whatever order the compiler met its files in and whatever it calls the build.
static Dictionary<string, HashSet<string>> Facts(PEReader pe)
{
    var m = pe.GetMetadataReader();
    string Type(TypeDefinitionHandle h) { var t = m.GetTypeDefinition(h); var d = t.GetDeclaringType(); return d.IsNil ? $"{m.GetString(t.Namespace)}.{m.GetString(t.Name)}" : $"{Type(d)}+{m.GetString(t.Name)}"; }
    var (types, members, strings, resources, references, attributes) = (new HashSet<string>(), new HashSet<string>(), new HashSet<string>(), new HashSet<string>(), new HashSet<string>(), new HashSet<string>());
    foreach (var h in m.TypeDefinitions)
    {
        var t = m.GetTypeDefinition(h); types.Add($"{Type(h)} {t.Attributes}");
        foreach (var x in t.GetFields()) { var d = m.GetFieldDefinition(x); members.Add($"{Type(h)}::{m.GetString(d.Name)} {d.Attributes}"); }
        foreach (var x in t.GetProperties()) members.Add($"{Type(h)}::{m.GetString(m.GetPropertyDefinition(x).Name)} property");
        foreach (var x in t.GetMethods())
        {
            var d = m.GetMethodDefinition(x); var il = d.RelativeVirtualAddress == 0 ? null : pe.GetMethodBody(d.RelativeVirtualAddress);
            members.Add($"{Type(h)}::{m.GetString(d.Name)} {d.Attributes} params {d.GetParameters().Count} il {il?.Size} stack {il?.MaxStack} regions {il?.ExceptionRegions.Length}");
        }
    }
    for (var h = MetadataTokens.UserStringHandle(1); !h.IsNil; h = m.GetNextHandle(h)) { var s = m.GetUserString(h); if (s.Length > 0) strings.Add(s.Length > 160 ? s[..100] + Convert.ToHexString(SHA256.HashData(Encoding.Unicode.GetBytes(s)))[..12] : s); }
    var block = pe.PEHeaders.CorHeader!.ResourcesDirectory;
    foreach (var h in m.ManifestResources)
    {
        var r = m.GetManifestResource(h); if (!r.Implementation.IsNil) continue;
        var reader = pe.GetSectionData(block.RelativeVirtualAddress).GetReader((int)r.Offset, 4); var size = reader.ReadInt32();
        resources.Add($"{m.GetString(r.Name)} {size} {Convert.ToHexString(SHA256.HashData(pe.GetSectionData(block.RelativeVirtualAddress).GetContent((int)r.Offset + 4, size).ToArray()))[..12]}");
    }
    foreach (var h in m.AssemblyReferences) { var r = m.GetAssemblyReference(h); references.Add($"{m.GetString(r.Name)} {r.Version}"); }
    foreach (var h in m.GetAssemblyDefinition().GetCustomAttributes()) attributes.Add(Encoding.UTF8.GetString(m.GetBlobBytes(m.GetCustomAttribute(h).Value)).Trim('\0', '\u0001'));
    return new() { ["types"] = types, ["members"] = members, ["strings"] = strings, ["resources"] = resources, ["references"] = references, ["assembly attributes"] = attributes };
}
