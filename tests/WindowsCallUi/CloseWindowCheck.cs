using System.Reflection;
using System.Text;
using LanMessenger;

// Closing the call window must end the call in every state, and each window belongs to one call. This drives the
// real main window with an invented contact, no network, no microphone and no sound.
static class CloseWindowCheck
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static int passed, failed;
    static void Check(bool ok, string label) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "PASS: " : "FAIL: ") + label); }

    sealed class Wire : CallController.ITransport, CallController.ITransportFactory
    {
        readonly StringBuilder sent = new();
        public void Send(byte[] frame) { lock (sent) sent.AppendLine(Encoding.UTF8.GetString(frame)); }
        public CallController.ITransport Open(string callId) => this;
        public bool Has(string type) { lock (sent) return sent.ToString().Contains(type, StringComparison.OrdinalIgnoreCase); }
    }
    sealed class SilentMedia : ICallMedia, ICallMedia.IFactory
    {
#pragma warning disable CS0067
        public event Action<string, string, int>? OnLocalIceCandidate;
        public event Action? OnMediaReady;
        public event Action? OnMediaFailed;
#pragma warning restore CS0067
        public ICallMedia Create() => new SilentMedia();
        public Task<string> CreateOfferAsync() => Task.FromResult("v=0");
        public Task<string> CreateAnswerAsync(string sdp) => Task.FromResult("v=0");
        public Task SetRemoteAnswerAsync(string sdp) => Task.CompletedTask;
        public void AddRemoteIceCandidate(string candidate, string? mid, int index) { }
        public void SetMuted(bool muted) { }
        public bool IsMuted => false;
        public CallStats GetStats() => new();
        public void Dispose() { }
    }

    public static bool Run()
    {
        var thread = new Thread(() =>
        {
            var root = Path.Combine(Path.GetTempPath(), "lan-call-window-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "network-preference.txt"), "Offline");
            var type = Assembly.Load("LanMessenger").GetType("LanMessenger.ChatWindow")!;
            var form = (Form)Activator.CreateInstance(type, root, new TestProtector(root))!;
            form.ShowInTaskbar = false; form.StartPosition = FormStartPosition.Manual; form.Location = new Point(-4000, -4000);
            form.Shown += async (_, _) =>
            {
                try { await Calls(form, type); }
                catch (Exception e) { Check(false, "stopped: " + e); }
                type.GetField("exiting", Flags)!.SetValue(form, true); form.Close();
            };
            Application.Run(form);
            try { Directory.Delete(root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        Console.WriteLine($"Windows call window closing: {passed} passed, {failed} failed");
        return failed == 0;
    }

    static async Task Calls(Form form, Type type)
    {
        object? Field(string name) => type.GetField(name, Flags)!.GetValue(form);
        var engine = (PeerEngine)Field("engine")!; var controller = (CallController)Field("callController")!;
        controller.VideoEnabled = false; controller.MediaFactory = new SilentMedia();
        var peers = (Dictionary<string, PeerEngine.Peer>)typeof(PeerEngine).GetField("peers", Flags)!.GetValue(engine)!;
        async Task<bool> Soon(Func<bool> test) { for (int i = 0; i < 60 && !test(); i++) await Task.Delay(50); return test(); }
        // A tone that was never started stands in for the ringing one, so that nothing is heard.
        string Contact() { var id = Guid.NewGuid().ToString(); peers[id] = new(id, "Test contact", "127.0.0.9", 9, PeerEngine.Now, "f", "f"); type.GetField("ringtone", Flags)!.SetValue(form, new CallRingtone()); return id; }
        async Task<Form> Window(Form? not = null)
        {
            if (!await Soon(() => Field("callView") is Form v && v != not && v.Visible)) throw new Exception("No call window");
            var view = (Form)Field("callView")!; view.Location = new Point(-4000, -4000); return view;
        }
        Wire Incoming() { var from = Contact(); var wire = new Wire(); controller.OnInvite(CallSignaling.Invite(Guid.NewGuid().ToString(), 1, from, engine.Id), from, wire); return wire; }
        async Task Ended(Wire wire, string frame, string label)
        {
            Check(!controller.HasActive() && wire.Has(frame), $"closing the window of {label} ends it and tells the other side");
            await Task.Delay(400);
            Check(Field("callView") == null && Field("ringtone") == null, $"and the window and the ring do not come back ({label})");
            controller.Hangup(); await Task.Delay(100);
        }

        var outgoing = new Wire(); controller.StartCall(Contact(), outgoing);
        (await Window()).Close(); await Ended(outgoing, "cancel", "a call that rings there");

        var ringing = Incoming();
        (await Window()).Close(); await Ended(ringing, "decline", "a call that rings here");

        var answered = Incoming(); var view = await Window(); await Task.Run(() => controller.AcceptAsync());
        Check(await Soon(() => controller.Snapshot()?.State == CallProtocol.State.Connecting), "a call is answered");
        view.Close(); await Ended(answered, "hangup", "an answered call");

        // The window of a finished call stays for 2.5 seconds; a call that starts meanwhile has its own.
        Incoming(); var old = await Window(); controller.Hangup(); await Task.Delay(300);
        var next = new Wire(); controller.StartCall(Contact(), next); view = await Window(old);
        Check(view != old && old.IsDisposed, "a new call gets its own window");
        Check(((Button)view.GetType().GetField("decline", Flags)!.GetValue(view)!).Text == "Cancel", "with its own buttons");
        await Task.Delay(2800);
        Check(controller.HasActive() && Field("callView") == view && view.Visible && !next.Has("cancel"), "and the end of the finished one leaves it alone");
        view.Close(); await Ended(next, "cancel", "the new call");
    }
}
