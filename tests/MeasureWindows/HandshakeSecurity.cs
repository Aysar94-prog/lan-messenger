using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using LanMessenger;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tls;
using Org.BouncyCastle.Tls.Crypto;
using Org.BouncyCastle.Tls.Crypto.Impl.BC;
using BcCertificate = Org.BouncyCastle.Tls.Certificate;
using Request = Org.BouncyCastle.Tls.CertificateRequest;

// Proof of key possession: showing someone's certificate must be useless without its private key.
// The impostor below is written on the plain library, independently of SecureChannel.
static class HandshakeSecurity
{
    static int passed;
    static void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); passed++; Console.WriteLine("PASS: " + label); }

    public static async Task Run(string root)
    {
        Signatures();
        root = Path.Combine(Path.GetFullPath(root), "handshake-security-" + Guid.NewGuid().ToString("N"));
        SecureIdentity Make(string name) { var dir = Path.Combine(root, name); Directory.CreateDirectory(dir); return new(dir, Guid.NewGuid().ToString(), new TestProtector(dir)); }
        using var app = Make("app"); using var friend = Make("friend"); using var attacker = Make("attacker");
        var genuine = new Party(friend.Certificate, friend.Certificate); var impostor = new Party(friend.Certificate, attacker.Certificate);
        Check(await Outcome(app, genuine, appIsServer: true) == friend.Fingerprint, "a client holding its key is accepted and identified");
        Check(await Outcome(app, genuine, appIsServer: false) == friend.Fingerprint, "a server holding its key is accepted and identified");
        Check(await Outcome(app, impostor, appIsServer: true) == null, "a client showing a copied certificate is refused");
        Check(await Outcome(app, impostor, appIsServer: false) == null, "a server showing a copied certificate is refused");
        Console.WriteLine($"HANDSHAKE SECURITY: {passed} passed, 0 failed");
    }

    // The fingerprint the app side settled on, or null when it refused the connection.
    static async Task<string?> Outcome(SecureIdentity app, Party other, bool appIsServer)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        using var near = new TcpClient(); var accepting = listener.AcceptTcpClientAsync();
        await near.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port); using var far = await accepting; listener.Stop();
        far.ReceiveTimeout = far.SendTimeout = 8000;
        var remote = Task.Run(() => { try { if (appIsServer) new TlsClientProtocol(far.GetStream()).Connect(new Client(other)); else new TlsServerProtocol(far.GetStream()).Accept(new Server(other)); } catch { far.Close(); } });
        using var channel = app.Wrap(near.GetStream());
        try { await app.Authenticate(channel, appIsServer); await remote; return SecureIdentity.Remote(channel); }
        catch (Exception e) when (e is IOException or TlsException) { await remote; return null; }
    }

    sealed record Party(X509Certificate2 Shown, X509Certificate2 Key)
    {
        public TlsCredentialedSigner Signer(TlsContext context, BcTlsCrypto crypto)
        {
            using var rsa = Key.GetRSAPrivateKey()!;
            return new BcDefaultTlsCredentialedSigner(new TlsCryptoParameters(context), crypto, PrivateKeyFactory.CreateKey(rsa.ExportPkcs8PrivateKey()),
                new BcCertificate(new[] { crypto.CreateCertificate(Shown.RawData) }), Algorithm);
        }
    }
    static readonly SignatureAndHashAlgorithm Algorithm = new(Org.BouncyCastle.Tls.HashAlgorithm.sha256, SignatureAlgorithm.rsa);
    static readonly int[] Suites = [CipherSuite.TLS_ECDHE_RSA_WITH_AES_256_GCM_SHA384];
    sealed class Client(Party party) : DefaultTlsClient(new BcTlsCrypto()), TlsAuthentication
    {
        protected override ProtocolVersion[] GetSupportedVersions() => [ProtocolVersion.TLSv12];
        protected override int[] GetSupportedCipherSuites() => Suites;
        public override TlsAuthentication GetAuthentication() => this;
        public void NotifyServerCertificate(TlsServerCertificate certificate) { }
        public TlsCredentials GetClientCredentials(Request request) => party.Signer(m_context, (BcTlsCrypto)Crypto);
    }
    sealed class Server(Party party) : DefaultTlsServer(new BcTlsCrypto())
    {
        protected override ProtocolVersion[] GetSupportedVersions() => [ProtocolVersion.TLSv12];
        protected override int[] GetSupportedCipherSuites() => Suites;
        protected override TlsCredentialedSigner GetRsaSignerCredentials() => party.Signer(m_context, (BcTlsCrypto)Crypto);
        public override Request GetCertificateRequest() => new(new short[] { ClientCertificateType.rsa_sign }, new List<SignatureAndHashAlgorithm> { Algorithm }, new List<Org.BouncyCastle.Asn1.X509.X509Name>());
        public override void NotifyClientCertificate(BcCertificate chain) { }
    }

    static void Signatures()
    {
        using var key = RSA.Create(3072); using var stranger = RSA.Create(3072);
        var request = new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=check", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        var type = typeof(SecureChannel).GetNestedType("PlatformVerifier", BindingFlags.NonPublic)!;
        bool Verify(short expected, short hashId, short signatureId, byte[] hash, byte[] signature) =>
            ((TlsVerifier)Activator.CreateInstance(type, cert.RawData, expected)!).VerifyRawSignature(new DigitallySigned(new SignatureAndHashAlgorithm(hashId, signatureId), signature), hash);
        bool Refuses(Func<bool> run) { try { return !run(); } catch (TlsFatalAlert) { return true; } }
        foreach (var (name, id, pss, size) in new[] { (HashAlgorithmName.SHA256, Org.BouncyCastle.Tls.HashAlgorithm.sha256, SignatureAlgorithm.rsa_pss_rsae_sha256, 32), (HashAlgorithmName.SHA384, Org.BouncyCastle.Tls.HashAlgorithm.sha384, SignatureAlgorithm.rsa_pss_rsae_sha384, 48), (HashAlgorithmName.SHA512, Org.BouncyCastle.Tls.HashAlgorithm.sha512, SignatureAlgorithm.rsa_pss_rsae_sha512, 64) })
        {
            var hash = RandomNumberGenerator.GetBytes(size); var other = RandomNumberGenerator.GetBytes(size);
            var plain = key.SignHash(hash, name, RSASignaturePadding.Pkcs1); var probabilistic = key.SignHash(hash, name, RSASignaturePadding.Pss);
            Check(Verify(SignatureAlgorithm.rsa, id, SignatureAlgorithm.rsa, hash, plain) && Verify(pss, Org.BouncyCastle.Tls.HashAlgorithm.Intrinsic, pss, hash, probabilistic), $"{name.Name}: genuine PKCS#1 and PSS signatures pass");
            var bent = (byte[])plain.Clone(); bent[100] ^= 1;
            Check(Refuses(() => Verify(SignatureAlgorithm.rsa, id, SignatureAlgorithm.rsa, hash, bent)) && Refuses(() => Verify(SignatureAlgorithm.rsa, id, SignatureAlgorithm.rsa, other, plain)) && Refuses(() => Verify(pss, Org.BouncyCastle.Tls.HashAlgorithm.Intrinsic, pss, other, probabilistic))
                && Refuses(() => Verify(SignatureAlgorithm.rsa, id, SignatureAlgorithm.rsa, hash, stranger.SignHash(hash, name, RSASignaturePadding.Pkcs1))) && Refuses(() => Verify(SignatureAlgorithm.rsa, id, SignatureAlgorithm.rsa, hash, [])) && Refuses(() => Verify(SignatureAlgorithm.rsa, id, SignatureAlgorithm.rsa, hash, probabilistic)),
                $"{name.Name}: changed, foreign, empty and mismatched signatures fail");
        }
        var weak = RandomNumberGenerator.GetBytes(20);
        Check(Refuses(() => Verify(SignatureAlgorithm.rsa, Org.BouncyCastle.Tls.HashAlgorithm.sha1, SignatureAlgorithm.rsa, weak, key.SignHash(weak, HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1))), "SHA-1 signatures are refused");
    }
}
