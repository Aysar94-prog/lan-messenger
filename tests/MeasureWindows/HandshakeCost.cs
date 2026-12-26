using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using LanMessenger;

// Time and processor cost of one mutually authenticated connection, which every message, receipt
// and presence probe pays. Both ends run in this process.
static class HandshakeCost
{
    public static async Task Run(string root, int rounds)
    {
        root = Path.Combine(Path.GetFullPath(root), "handshake-" + Guid.NewGuid().ToString("N"));
        SecureIdentity Make(string name) { var dir = Path.Combine(root, name); Directory.CreateDirectory(dir); return new(dir, Guid.NewGuid().ToString(), new TestProtector(dir)); }
        using var one = Make("one"); using var two = Make("two");
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        async Task<double> Once()
        {
            var clock = Stopwatch.StartNew();
            using var client = new TcpClient(); var accepting = listener.AcceptTcpClientAsync();
            await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port); using var server = await accepting;
            using var a = one.Wrap(client.GetStream()); using var b = two.Wrap(server.GetStream());
            await Task.WhenAll(one.Authenticate(a, false), two.Authenticate(b, true));
            if (SecureIdentity.Remote(a) != two.Fingerprint || SecureIdentity.Remote(b) != one.Fingerprint) throw new Exception("FAIL: wrong peer certificate");
            var sent = new byte[] { 1, 2, 3 }; var got = new byte[3];
            await a.WriteAsync(sent); await a.FlushAsync(); await b.ReadExactlyAsync(got); if (!sent.SequenceEqual(got)) throw new Exception("FAIL: data");
            return clock.Elapsed.TotalMilliseconds;
        }
        for (int i = 0; i < 3; i++) await Once();
        var process = Process.GetCurrentProcess(); process.Refresh(); var cpu = process.TotalProcessorTime; var allocated = GC.GetTotalAllocatedBytes(true);
        var times = new List<double>(); for (int i = 0; i < rounds; i++) times.Add(await Once());
        process.Refresh(); times.Sort();
        Console.WriteLine($"handshake rounds={rounds} p50={times[rounds / 2]:F1}ms p95={times[rounds * 95 / 100]:F1}ms cpu={(process.TotalProcessorTime - cpu).TotalMilliseconds / rounds:F1}ms alloc={(GC.GetTotalAllocatedBytes(true) - allocated) / 1024.0 / rounds:F0}KB");
    }
}
