using System.Security.Cryptography;

namespace MiniTor.Shared.Crypto;

public class HandshakeSession
{
    public ECDiffieHellman Ecdh { get; set; }
    public byte[] PublicKey { get; set; }
}

public static class HandshakeHelper
{
    public static HandshakeSession Create()
    {
        var ecdh = ECDiffieHellman.Create();
        return new HandshakeSession
        {
            Ecdh = ecdh,
            PublicKey = ecdh.PublicKey.ExportSubjectPublicKeyInfo()
        };
    }

    // Derives a 32-byte AES key from the local ECDH session and the other party's public key bytes.
    public static byte[] DeriveAesKey(ECDiffieHellman localEcdh, byte[] otherPublicKeyInfo)
    {
        using var other = ECDiffieHellman.Create();
        other.ImportSubjectPublicKeyInfo(otherPublicKeyInfo, out _);

        var sharedSecret = localEcdh.DeriveKeyMaterial(other.PublicKey);

        // Ensure AES-256 key size (32 bytes).
        return SHA256.HashData(sharedSecret);
    }
}