using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether the static initializer of a type read from an assembly does nothing an app could see: it only builds
/// values (#2470). The twin of such a type may run its initializer at the first read of a static (the twins
/// eqc writes do, <see cref="TypeInitializer"/>) or when its module loads (the runtime's own), and .NET runs it
/// at or before the first read, so a call that passes one of its statics may read it where it is written only if
/// WHEN the initializer runs shows nowhere. That holds for an initializer made of literals, reads of the type's
/// own fields and the construction of values, whose constructors do the same: each is read from the IL of the
/// assembly, and the first instruction that could do anything else (a call, a read of another object's field, a
/// write to one that is not the object being built, a throw, a division, an array) answers no.
/// <para>
/// The answer is conservative, and no is always safe: it keeps the argument in its place. An image with no file
/// answers no too, and so does a reference assembly, which is what a build hands eqc for a project it references:
/// it leaves every private member out, the static constructor among them, so each of its types reads as one
/// whose initializer does nothing.
/// </para>
/// </summary>
internal sealed class ConstructionsOnly(PEReader image)
{
    private const int DepthOfConstructors = 4;

    /// <summary>The operand each opcode carries in the IL stream, by its value, which the opcode table of
    /// <see cref="OpCodes"/> says.</summary>
    private static readonly Dictionary<ushort, OpCode> Table = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => (ushort)code.Value);

    /// <summary>What a body that only builds values may do: load constants and locals, move between them, take the
    /// address of a local to initialize it, add and compare, and return. It branches nowhere, so what is read is what runs.</summary>
    private static readonly HashSet<ILOpCode> Plain =
    [
        ILOpCode.Nop, ILOpCode.Ldnull, ILOpCode.Ldstr, ILOpCode.Ldc_i4, ILOpCode.Ldc_i4_s, ILOpCode.Ldc_i8,
        ILOpCode.Ldc_r4, ILOpCode.Ldc_r8, ILOpCode.Ldc_i4_m1, ILOpCode.Ldc_i4_0, ILOpCode.Ldc_i4_1, ILOpCode.Ldc_i4_2,
        ILOpCode.Ldc_i4_3, ILOpCode.Ldc_i4_4, ILOpCode.Ldc_i4_5, ILOpCode.Ldc_i4_6, ILOpCode.Ldc_i4_7, ILOpCode.Ldc_i4_8,
        ILOpCode.Ldloc, ILOpCode.Ldloc_s, ILOpCode.Ldloc_0, ILOpCode.Ldloc_1, ILOpCode.Ldloc_2, ILOpCode.Ldloc_3,
        ILOpCode.Stloc, ILOpCode.Stloc_s, ILOpCode.Stloc_0, ILOpCode.Stloc_1, ILOpCode.Stloc_2, ILOpCode.Stloc_3,
        ILOpCode.Ldloca, ILOpCode.Ldloca_s, ILOpCode.Initobj, ILOpCode.Dup, ILOpCode.Pop, ILOpCode.Ret,
        ILOpCode.Ldarg, ILOpCode.Ldarg_s, ILOpCode.Ldarg_0, ILOpCode.Ldarg_1, ILOpCode.Ldarg_2, ILOpCode.Ldarg_3,
        ILOpCode.Conv_i1, ILOpCode.Conv_i2, ILOpCode.Conv_i4, ILOpCode.Conv_i8, ILOpCode.Conv_r4, ILOpCode.Conv_r8,
        ILOpCode.Conv_u1, ILOpCode.Conv_u2, ILOpCode.Conv_u4, ILOpCode.Conv_u8, ILOpCode.Conv_r_un,
        ILOpCode.Add, ILOpCode.Sub, ILOpCode.Mul, ILOpCode.Neg, ILOpCode.Not, ILOpCode.And, ILOpCode.Or, ILOpCode.Xor,
        ILOpCode.Shl, ILOpCode.Shr, ILOpCode.Shr_un, ILOpCode.Ceq, ILOpCode.Cgt, ILOpCode.Clt, ILOpCode.Cgt_un, ILOpCode.Clt_un,
    ];

    /// <summary>Whether the static constructor of the type that <paramref name="type"/> names does nothing but
    /// build values; true for a type with none.</summary>
    public bool Holds(TypeDefinitionHandle type)
    {
        var reader = image.GetMetadataReader();
        if (IsReferenceAssembly(reader)) return false;
        var definition = reader.GetTypeDefinition(type);
        foreach (var handle in definition.GetMethods())
            if (reader.GetString(reader.GetMethodDefinition(handle).Name) == ".cctor")
                return Holds(handle, type, 0);
        return true;
    }

    /// <summary>Whether the body of <paramref name="method"/> only builds values. <paramref name="owner"/> is the
    /// type whose own fields it may read and write (its static constructor), none for a constructor.</summary>
    private bool Holds(MethodDefinitionHandle method, TypeDefinitionHandle? owner, int depth)
    {
        var reader = image.GetMetadataReader();
        var definition = reader.GetMethodDefinition(method);
        if (depth > DepthOfConstructors || definition.RelativeVirtualAddress == 0) return false;
        var body = image.GetMethodBody(definition.RelativeVirtualAddress);
        if (body.ExceptionRegions.Length > 0) return false;

        var il = body.GetILReader();
        // What the statement being read loaded first, which a store that ends it writes to.
        ILOpCode? loadedFirst = null;
        while (il.RemainingBytes > 0)
        {
            var first = il.ReadByte();
            var value = first == 0xFE ? (ushort)(0xFE00 | il.ReadByte()) : first;
            if (!Table.TryGetValue(value, out var code)) return false;
            var opcode = (ILOpCode)value;
            loadedFirst ??= opcode;
            if (opcode == ILOpCode.Stfld)
            {
                // The object being built is never null, and nothing else holds it yet. Another one may be null.
                if (owner is not null || loadedFirst != ILOpCode.Ldarg_0) return false;
                Skip(ref il, code);
            }
            else if (Plain.Contains(opcode)) Skip(ref il, code);
            else if (!Allowed(opcode, ref il, reader, owner, depth)) return false;
            // What leaves nothing on the stack ends the statement, or takes from it what was loaded first.
            if (code.StackBehaviourPush == StackBehaviour.Push0 || opcode == ILOpCode.Call) loadedFirst = null;
        }
        return true;
    }

    /// <summary>Whether <paramref name="opcode"/>, which is not a plain one, is one a body may have, reading its
    /// operand: a construction, or a read or a write of a static of the type itself (a static constructor).</summary>
    private bool Allowed(ILOpCode opcode, ref BlobReader il, MetadataReader reader, TypeDefinitionHandle? owner, int depth)
    {
        switch (opcode)
        {
            case ILOpCode.Newobj or ILOpCode.Call:
                return IsConstruction(MetadataTokens.EntityHandle(il.ReadInt32()), reader, depth);
            case ILOpCode.Stsfld or ILOpCode.Ldsfld or ILOpCode.Ldsflda:
                return owner is { } type && MetadataTokens.EntityHandle(il.ReadInt32()) is { Kind: HandleKind.FieldDefinition } field
                    && reader.GetFieldDefinition((FieldDefinitionHandle)field).GetDeclaringType() == type;
            default:
                return false;
        }
    }

    /// <summary>Whether the call's target is the constructor of a type of this assembly that only builds values, or
    /// the one of <c>System.Object</c>, which a constructor calls first and which does nothing. The first construction
    /// of a type that declares a static constructor runs it, so that one is no construction alone.</summary>
    private bool IsConstruction(EntityHandle target, MetadataReader reader, int depth)
    {
        switch (target.Kind)
        {
            case HandleKind.MethodDefinition:
                var method = (MethodDefinitionHandle)target;
                var definition = reader.GetMethodDefinition(method);
                return reader.GetString(definition.Name) == ".ctor"
                    && reader.GetTypeDefinition(definition.GetDeclaringType()).Attributes.HasFlag(TypeAttributes.BeforeFieldInit)
                    && Holds(method, null, depth + 1);
            case HandleKind.MemberReference:
                var member = reader.GetMemberReference((MemberReferenceHandle)target);
                return reader.GetString(member.Name) == ".ctor" && member.Parent.Kind == HandleKind.TypeReference
                    && reader.GetTypeReference((TypeReferenceHandle)member.Parent) is var parent
                    && reader.GetString(parent.Namespace) == "System" && reader.GetString(parent.Name) == "Object";
            default:
                return false;
        }
    }

    /// <summary>Whether the image is a reference assembly, which says so of itself with <c>ReferenceAssemblyAttribute</c>.</summary>
    private static bool IsReferenceAssembly(MetadataReader reader) =>
        reader.IsAssembly && reader.GetAssemblyDefinition().GetCustomAttributes().Any(handle =>
            reader.GetCustomAttribute(handle).Constructor is { Kind: HandleKind.MemberReference } constructor
            && reader.GetMemberReference((MemberReferenceHandle)constructor).Parent is { Kind: HandleKind.TypeReference } attribute
            && reader.GetString(reader.GetTypeReference((TypeReferenceHandle)attribute).Name) == "ReferenceAssemblyAttribute");

    /// <summary>Moves past the operand of an opcode.</summary>
    private static void Skip(ref BlobReader il, OpCode code)
    {
        var bytes = code.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            _ => 4,
        };
        for (var read = 0; read < bytes; read++) il.ReadByte();
    }
}
