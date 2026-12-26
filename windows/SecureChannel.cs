using Org.BouncyCastle.Tls;
using Org.BouncyCastle.Tls.Crypto;
using Org.BouncyCastle.Tls.Crypto.Impl.BC;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Asn1.X509;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography;
using BcCertificate=Org.BouncyCastle.Tls.Certificate;
using CertificateRequest=Org.BouncyCastle.Tls.CertificateRequest;

namespace LanMessenger;
/// <summary>Standard mutually authenticated TLS 1.2, ECDHE-RSA + AES-GCM. Pins are enforced by PeerEngine.</summary>
public sealed class SecureChannel : Stream
{
    readonly Stream network;
    readonly SecureIdentity identity;
    TlsProtocol? protocol;
    Stream Application=>protocol?.Stream??throw new IOException("TLS handshake not complete");
    public string PeerFingerprint {get;private set;}="";
    public byte[] PeerPublicKey {get;private set;}=[];
    public SecureChannel(Stream network,SecureIdentity identity){this.network=network;this.identity=identity;if(network.CanTimeout){network.ReadTimeout=6000;network.WriteTimeout=6000;}}
    // Call signaling frames can legitimately be tens of seconds apart (ringing, human response
    // time, idle time between heartbeats) -- far longer than the short handshake timeout above,
    // which would otherwise kill a ringing call with a spurious socket timeout.
    public void UseLongLivedTimeouts(){if(network.CanTimeout){network.ReadTimeout=System.Threading.Timeout.Infinite;network.WriteTimeout=System.Threading.Timeout.Infinite;}}
    public void Open(bool server)
    {
        if(server){var p=new TlsServerProtocol(network);protocol=p;p.Accept(new Server(this));}
        else{var p=new TlsClientProtocol(network);protocol=p;p.Connect(new Client(this));}
        if(PeerFingerprint.Length!=64)throw new IOException("Peer certificate required");
    }
    void Inspect(BcCertificate chain)
    {
        if(chain==null||chain.IsEmpty)throw new TlsFatalAlert(AlertDescription.bad_certificate);
        byte[] encoded=chain.GetCertificateAt(0).GetEncoded();using var cert=X509CertificateLoader.LoadCertificate(encoded);
        if(DateTime.UtcNow<cert.NotBefore.ToUniversalTime()||DateTime.UtcNow>cert.NotAfter.ToUniversalTime())throw new TlsFatalAlert(AlertDescription.certificate_expired);
        PeerFingerprint=SecureIdentity.Hash(encoded);PeerPublicKey=cert.GetRSAPublicKey()!.ExportSubjectPublicKeyInfo();
    }
    TlsCredentialedSigner Signer(TlsContext context,BcTlsCrypto crypto)
    {
        var chain=new BcCertificate(new[]{crypto.CreateCertificate(identity.Certificate.RawData)});
        return new DefaultTlsCredentialedSigner(new TlsCryptoParameters(context),new PlatformSigner(identity),chain,new SignatureAndHashAlgorithm(Org.BouncyCastle.Tls.HashAlgorithm.sha256,SignatureAlgorithm.rsa));
    }
    // The same RSA PKCS#1 v1.5 / SHA-256 signature, made by the operating system. Exporting the
    // private key, validating it again and signing in managed code cost more than the rest of the
    // handshake together, and every message and probe opens a connection. The key also stays put.
    sealed class PlatformSigner(SecureIdentity identity) : TlsSigner
    {
        public byte[] GenerateRawSignature(SignatureAndHashAlgorithm algorithm,byte[] hash)
        {
            if(algorithm==null||algorithm.Hash!=Org.BouncyCastle.Tls.HashAlgorithm.sha256||algorithm.Signature!=SignatureAlgorithm.rsa)throw new TlsFatalAlert(AlertDescription.internal_error);
            using var rsa=identity.Certificate.GetRSAPrivateKey()!;return rsa.SignHash(hash,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        }
        public TlsStreamSigner? GetStreamSigner(SignatureAndHashAlgorithm algorithm)=>null;
    }
    // Checks the other side's handshake signature with the operating system's RSA. The library's own
    // key import repeats a primality search on every connection, about 0.2 s of processor time.
    // RSA with SHA-256 or stronger, PKCS#1 v1.5 or PSS, is checked here; SHA-1 is no longer accepted.
    sealed class PlatformCrypto : BcTlsCrypto
    {
        public override TlsCertificate CreateCertificate(short type,byte[] encoding)=>type==CertificateType.X509?new PeerCertificate(this,encoding):base.CreateCertificate(type,encoding);
        public override TlsCertificate CreateCertificate(byte[] encoding)=>new PeerCertificate(this,encoding);
    }
    sealed class PeerCertificate(BcTlsCrypto crypto,byte[] encoding) : BcTlsCertificate(crypto,encoding)
    {
        public override TlsVerifier CreateVerifier(short signatureAlgorithm)
        {
            if(signatureAlgorithm is not (SignatureAlgorithm.rsa or SignatureAlgorithm.rsa_pss_rsae_sha256 or SignatureAlgorithm.rsa_pss_rsae_sha384 or SignatureAlgorithm.rsa_pss_rsae_sha512))return base.CreateVerifier(signatureAlgorithm);
            ValidateKeyUsage(KeyUsage.DigitalSignature);return new PlatformVerifier(GetEncoded(),signatureAlgorithm);
        }
    }
    internal sealed class PlatformVerifier(byte[] certificate,short expected) : TlsVerifier
    {
        public TlsStreamVerifier? GetStreamVerifier(DigitallySigned signed)=>null;
        public bool VerifyRawSignature(DigitallySigned signed,byte[] hash)
        {
            var algorithm=signed.Algorithm;if(algorithm==null||algorithm.Signature!=expected)throw new TlsFatalAlert(AlertDescription.illegal_parameter);
            var (name,padding)=expected switch{
                SignatureAlgorithm.rsa_pss_rsae_sha256=>(HashAlgorithmName.SHA256,RSASignaturePadding.Pss),
                SignatureAlgorithm.rsa_pss_rsae_sha384=>(HashAlgorithmName.SHA384,RSASignaturePadding.Pss),
                SignatureAlgorithm.rsa_pss_rsae_sha512=>(HashAlgorithmName.SHA512,RSASignaturePadding.Pss),
                _=>(algorithm.Hash switch{Org.BouncyCastle.Tls.HashAlgorithm.sha256=>HashAlgorithmName.SHA256,Org.BouncyCastle.Tls.HashAlgorithm.sha384=>HashAlgorithmName.SHA384,Org.BouncyCastle.Tls.HashAlgorithm.sha512=>HashAlgorithmName.SHA512,_=>throw new TlsFatalAlert(AlertDescription.illegal_parameter)},RSASignaturePadding.Pkcs1)};
            try{using var cert=X509CertificateLoader.LoadCertificate(certificate);using var key=cert.GetRSAPublicKey();return key!=null&&key.VerifyHash(hash,signed.Signature,name,padding);}
            catch(CryptographicException){return false;}
        }
    }
    static int[] Suites=>new[]{CipherSuite.TLS_ECDHE_RSA_WITH_AES_256_GCM_SHA384,CipherSuite.TLS_ECDHE_RSA_WITH_AES_128_GCM_SHA256};
    sealed class Server : DefaultTlsServer
    {
        readonly SecureChannel owner;
        public Server(SecureChannel owner):base(new PlatformCrypto()){this.owner=owner;}
        protected override ProtocolVersion[] GetSupportedVersions()=>new[]{ProtocolVersion.TLSv12};
        protected override int[] GetSupportedCipherSuites()=>Suites;
        protected override TlsCredentialedSigner GetRsaSignerCredentials()=>owner.Signer(m_context,(BcTlsCrypto)Crypto);
        public override CertificateRequest GetCertificateRequest()=>new(new short[]{ClientCertificateType.rsa_sign},new List<SignatureAndHashAlgorithm>{new(Org.BouncyCastle.Tls.HashAlgorithm.sha256,SignatureAlgorithm.rsa)},new List<X509Name>());
        public override void NotifyClientCertificate(BcCertificate chain){owner.Inspect(chain);TlsUtilities.CheckPeerSigAlgs(m_context,chain.GetCertificateList());}
    }
    sealed class Client : DefaultTlsClient
    {
        readonly SecureChannel owner;
        public Client(SecureChannel owner):base(new PlatformCrypto()){this.owner=owner;}
        protected override ProtocolVersion[] GetSupportedVersions()=>new[]{ProtocolVersion.TLSv12};
        protected override int[] GetSupportedCipherSuites()=>Suites;
        public override TlsAuthentication GetAuthentication()=>new Authentication(owner,m_context,(BcTlsCrypto)Crypto);
    }
    sealed class Authentication : TlsAuthentication
    {
        readonly SecureChannel owner;readonly TlsContext context;readonly BcTlsCrypto crypto;
        public Authentication(SecureChannel owner,TlsContext context,BcTlsCrypto crypto){this.owner=owner;this.context=context;this.crypto=crypto;}
        public void NotifyServerCertificate(TlsServerCertificate certificate){owner.Inspect(certificate.Certificate);TlsUtilities.CheckPeerSigAlgs(context,certificate.Certificate.GetCertificateList());}
        public TlsCredentials GetClientCredentials(CertificateRequest request)=>owner.Signer(context,crypto);
    }
    public override bool CanRead=>true;public override bool CanWrite=>true;public override bool CanSeek=>false;
    public override long Length=>throw new NotSupportedException();public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
    public override int Read(byte[] buffer,int offset,int count)=>Application.Read(buffer,offset,count);
    public override void Write(byte[] buffer,int offset,int count)=>Application.Write(buffer,offset,count);
    public override void Flush()=>Application.Flush();
    public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();public override void SetLength(long value)=>throw new NotSupportedException();
    protected override void Dispose(bool disposing){if(disposing){try{protocol?.Close();}catch{}network.Dispose();}base.Dispose(disposing);}
}
