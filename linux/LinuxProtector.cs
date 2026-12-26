using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace LanMessenger;

// The master key belongs to the desktop user's Secret Service. Never silently replace a
// missing key for existing data, or fall back to a plaintext key in the data directory.
public sealed class LinuxProtector : IStorageProtector, IDisposable
{
    readonly byte[] key;
    static readonly byte[] Magic = "LMLINUX1"u8.ToArray();
    const string Lib = "libsecret-1.so.0";
    [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr secret_schema_new(string name, int flags, string attribute, int type, IntPtr end);
    [DllImport(Lib)] static extern void secret_schema_unref(IntPtr schema);
    [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr secret_password_lookup_sync(IntPtr schema, IntPtr cancel, out IntPtr error, string attribute, string value, IntPtr end);
    [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern int secret_password_store_sync(IntPtr schema, string collection, string label, string password, IntPtr cancel, out IntPtr error, string attribute, string value, IntPtr end);
    [DllImport(Lib)] static extern void secret_password_free(IntPtr password);
    [DllImport("libglib-2.0.so.0")] static extern void g_error_free(IntPtr error);

    public LinuxProtector(string directory)
    {
        Directory.CreateDirectory(directory);
        if(OperatingSystem.IsLinux())File.SetUnixFileMode(directory, UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
        var profile=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(directory))));
        var schema=secret_schema_new("net.lanmsg.chat.linux",0,"profile",0,IntPtr.Zero);
        if(schema==IntPtr.Zero)throw new CryptographicException("Could not initialize the desktop keyring.");
        try {
            var result=secret_password_lookup_sync(schema,IntPtr.Zero,out var error,"profile",profile,IntPtr.Zero);
            Check(error);
            if(result!=IntPtr.Zero) {
                try { key=Convert.FromBase64String(Marshal.PtrToStringUTF8(result)??""); }
                finally { secret_password_free(result); }
                if(key.Length!=32)throw new CryptographicException("The keyring contains an invalid LAN Messenger key.");
            } else {
                if(File.Exists(Path.Combine(directory,"identity.sec"))||File.Exists(Path.Combine(directory,"state.txt")))
                    throw new CryptographicException("The original LAN Messenger key is missing from the desktop keyring. Preserve the data folder and restore the keyring.");
                key=RandomNumberGenerator.GetBytes(32);
                var ok=secret_password_store_sync(schema,"default","LAN Messenger encrypted data",Convert.ToBase64String(key),IntPtr.Zero,out error,"profile",profile,IntPtr.Zero);
                Check(error);
                if(ok==0)throw new CryptographicException("Unlock your desktop keyring before starting LAN Messenger.");
            }
        } finally { secret_schema_unref(schema); }
    }
    static void Check(IntPtr error) {
        if(error==IntPtr.Zero)return;
        g_error_free(error);
        throw new CryptographicException("Desktop keyring unavailable or locked. Unlock it in Passwords and Keys and try again.");
    }
    public byte[] Protect(byte[] data) {
        var output=new byte[Magic.Length+12+16+data.Length]; Magic.CopyTo(output,0);
        RandomNumberGenerator.Fill(output.AsSpan(Magic.Length,12));
        using var aes=new AesGcm(key,16);
        aes.Encrypt(output.AsSpan(Magic.Length,12),data,output.AsSpan(Magic.Length+28),output.AsSpan(Magic.Length+12,16),Magic);
        return output;
    }
    public byte[] Unprotect(byte[] data) {
        if(data.Length<Magic.Length+28||!data.AsSpan(0,Magic.Length).SequenceEqual(Magic))throw new CryptographicException("Invalid Linux encrypted data.");
        var plain=new byte[data.Length-Magic.Length-28];
        using var aes=new AesGcm(key,16);
        aes.Decrypt(data.AsSpan(Magic.Length,12),data.AsSpan(Magic.Length+28),data.AsSpan(Magic.Length+12,16),plain,Magic);
        return plain;
    }
    public void Dispose()=>CryptographicOperations.ZeroMemory(key);
}
