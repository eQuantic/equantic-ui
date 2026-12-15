using System.Buffers.Binary;
using System.Security.Cryptography;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The public key a passkey's creation returns, read from the authenticator data as a relying party reads it: the COSE
/// key after the credential id, in CBOR (RFC 8152, RFC 8949). Just enough CBOR for an EC2 P-256 key (ES256) and an RSA
/// key (RS256), the two algorithms a creation lists, so a test checks the signature a sign-in returns.
/// </summary>
internal sealed class CoseKey
{
    private readonly ECDsa? _ec;
    private readonly RSA? _rsa;

    private CoseKey(ECDsa? ec, RSA? rsa) => (_ec, _rsa) = (ec, rsa);

    /// <summary>Whether <paramref name="signature"/> signs <paramref name="data"/> with this key.</summary>
    public bool Verifies(byte[] data, byte[] signature) =>
        _ec?.VerifyData(data, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence)
        ?? _rsa!.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

    /// <summary>The key in a creation's authenticator data, which carries the attested credential.</summary>
    public static CoseKey FromAuthenticatorData(byte[] data)
    {
        const int Attested = 0x40;
        if ((data[32] & Attested) == 0) throw new InvalidDataException("the authenticator data attests no credential");
        var at = 32 + 1 + 4 + 16;   // the relying party id's hash, the flags, the counter, the AAGUID
        var idLength = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(at, 2));
        at += 2 + idLength;
        var reader = new Reader(data, at);
        var (major, count) = reader.Head();
        if (major != 5) throw new InvalidDataException("the credential's key is not a CBOR map");
        var integers = new Dictionary<long, long>();
        var bytes = new Dictionary<long, byte[]>();
        for (var i = 0UL; i < count; i++)
        {
            var label = reader.Integer();
            var (valueMajor, value) = reader.Head();
            if (valueMajor == 2) bytes[label] = reader.Take((int)value);
            else integers[label] = valueMajor == 1 ? -1 - (long)value : (long)value;
        }
        return integers[1] switch
        {
            // kty 2, EC2: crv -1, x -2, y -3.
            2 => new CoseKey(ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = bytes[-2], Y = bytes[-3] },
            }), null),
            // kty 3, RSA: n -1, e -2.
            3 => new CoseKey(null, RSA.Create(new RSAParameters { Modulus = bytes[-1], Exponent = bytes[-2] })),
            var kty => throw new InvalidDataException($"key type {kty} is neither EC2 nor RSA"),
        };
    }

    /// <summary>A CBOR reader over the heads, integers and byte strings a COSE key holds.</summary>
    private sealed class Reader(byte[] data, int at)
    {
        public (int Major, ulong Argument) Head()
        {
            var initial = data[at++];
            var major = initial >> 5;
            var info = initial & 0x1F;
            ulong argument = info switch
            {
                < 24 => (ulong)info,
                24 => data[at],
                25 => BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(at, 2)),
                26 => BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(at, 4)),
                27 => BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan(at, 8)),
                _ => throw new InvalidDataException($"CBOR argument {info} is not one a COSE key uses"),
            };
            at += info switch { 24 => 1, 25 => 2, 26 => 4, 27 => 8, _ => 0 };
            return (major, argument);
        }

        public long Integer()
        {
            var (major, argument) = Head();
            return major switch
            {
                0 => (long)argument,
                1 => -1 - (long)argument,
                _ => throw new InvalidDataException("a COSE key's label is not an integer"),
            };
        }

        public byte[] Take(int count)
        {
            var taken = data.AsSpan(at, count).ToArray();
            at += count;
            return taken;
        }
    }
}
