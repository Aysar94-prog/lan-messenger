using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace LanMessenger;

// Stands in for the desktop keyring: the key lives as long as the process. Nothing here is a real profile.
public sealed class LinuxProtector(string directory) : IStorageProtector, IDisposable
{
    static readonly ConcurrentDictionary<string,byte[]> keys=new();
    readonly byte[] key=keys.GetOrAdd(Directory.CreateDirectory(directory).FullName,_=>RandomNumberGenerator.GetBytes(32));
    public byte[] Protect(byte[] data){var o=new byte[28+data.Length];RandomNumberGenerator.Fill(o.AsSpan(0,12));using var aes=new AesGcm(key,16);aes.Encrypt(o.AsSpan(0,12),data,o.AsSpan(28),o.AsSpan(12,16));return o;}
    public byte[] Unprotect(byte[] data){var o=new byte[data.Length-28];using var aes=new AesGcm(key,16);aes.Decrypt(data.AsSpan(0,12),data.AsSpan(28),data.AsSpan(12,16),o);return o;}
    public void Dispose(){}
}

// usage: LinuxWindow <new folder>            the real Linux window with a second device
//        LinuxWindow <new folder> --engine   the app's own self-test, which ends at its audio part here
internal static class LinuxWindowCheck
{
    static int passed;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);passed++;}

    [STAThread]
    static int Main(string[] args)
    {
        var root=Path.GetFullPath(args[0]);if(Directory.Exists(root))throw new IOException("Use a new folder: "+root);
        if(args.Contains("--engine"))return Program.Main(["--self-test","--data-dir",root]);
        var profile=Path.Combine(root,"profile");Directory.CreateDirectory(profile);
        // The window must not open the real ports or announce itself on the network; the check starts it on loopback.
        File.WriteAllText(Path.Combine(profile,"offline"),"");
        typeof(Program).GetProperty(nameof(Program.DataDirectory))!.SetValue(null,profile);
        int result=1;
        var lifetime=new ClassicDesktopStyleApplicationLifetime{ShutdownMode=ShutdownMode.OnMainWindowClose};
        Program.Build().SetupWithLifetime(lifetime);
        var window=(MainWindow)lifetime.MainWindow!;
        window.ShowActivated=false;window.ShowInTaskbar=false;window.WindowStartupLocation=WindowStartupLocation.Manual;window.Position=new PixelPoint(-4000,-4000);
        window.Opened+=async(_,_)=>{
            try{await Run(window,root);result=0;Console.WriteLine($"RESULT: {passed} checks passed");}
            catch(Exception e){Console.Error.WriteLine(e);}
            // Closing waits for the engine to stop, as the user's Close does.
            window.Close();
        };
        lifetime.Start([]);
        return result;
    }

    static async Task Until(Func<bool> test,string name){for(int i=0;i<250&&!test();i++)await Task.Delay(100);Check(test(),name);}

    static async Task Run(MainWindow window,string root)
    {
        T Get<T>(string name)=>(T)typeof(MainWindow).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(window)!;
        await Until(()=>Get<PeerEngine?>("engine")!=null&&Get<DispatcherTimer>("clock").IsEnabled,"the window opens its profile");
        var engine=Get<PeerEngine>("engine");var people=Get<ListBox>("people");var feed=Get<StackPanel>("feed");var compose=Get<TextBox>("compose");
        Check(Get<TextBlock>("identity").Text!.EndsWith("Linux "+typeof(LinuxWindowCheck).Assembly.GetName().Version!.ToString(3)),"it shows its version");
        using var sara=new PeerEngine(Path.Combine(root,"sara"),"Sara",new LinuxProtector(Path.Combine(root,"sara")));
        engine.Start("127.0.0.1",46872,46871);sara.Start("127.0.0.1",46874,46873);
        await engine.AddAddress("127.0.0.1:46874");await sara.AddAddress("127.0.0.1:46872");
        engine.Verify(sara.Id,engine.PairingCode(sara.Id));sara.Verify(engine.Id,sara.PairingCode(engine.Id));

        string Texts()=>string.Join("\n",feed.GetVisualDescendants().OfType<TextBlock>().Select(t=>t.Text));
        void Press(string label)=>window.GetVisualDescendants().OfType<Button>().First(b=>b.Content as string==label).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Draw(string name){
            var view=(Control)window.Content!;using var bitmap=new RenderTargetBitmap(new PixelSize((int)view.Bounds.Width,(int)view.Bounds.Height));
            bitmap.Render(view);bitmap.Save(Path.Combine(root,name+".png"));
        }

        await Until(()=>people.ItemCount==1,"the contact is listed");
        people.SelectedIndex=0;
        compose.Text="Hello from the Linux window — مرحبا";Press("Send");
        await Until(()=>sara.Messages(engine.Id).Any(m=>m.Text.EndsWith("مرحبا")),"Send delivers the text");
        await Until(()=>string.IsNullOrEmpty(compose.Text)&&Texts().Contains("Delivered"),"the box is emptied and the status turns to Delivered");
        sara.MarkRead(engine.Id);await Until(()=>Texts().Contains("Seen"),"the status turns to Seen");

        var asked=sara.Messages(engine.Id).Single();var quote=MessageText.QuoteLine("Linux",asked);
        sara.Queue(engine.Id,MessageText.Reply(quote,"أهلًا، وصلت"));
        await Until(()=>Texts().Contains("أهلًا، وصلت")&&Texts().Contains(quote),"a reply from a newer app shows its quote and words");
        // A 1x1 picture: the window has to draw it, not only name it.
        sara.QueueFile(engine.Id,"dot.png",Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="));
        await Until(()=>Texts().Contains("dot.png"),"a picture is offered");
        var picture=engine.Messages(sara.Id).Single(m=>m.FileName=="dot.png");
        if(!engine.HasAttachment(picture))await engine.DownloadAttachmentAsync(picture);
        await Until(()=>feed.GetVisualDescendants().OfType<Image>().Any(),"the downloaded picture is drawn");
        Draw("chat");

        sara.GoOffline();compose.Text="Waits for Sara";Press("Send");
        await Until(()=>Texts().Contains("Waits for Sara")&&Get<TextBlock>("status").Text!.StartsWith("1 queued"),"a message to an absent contact is queued");
        engine.CancelWaiting(engine.WaitingMessages().Single().Message.Id);
        await Until(()=>!Texts().Contains("Waits for Sara")&&Get<TextBlock>("status").Text!.StartsWith("0 queued"),"a message that is taken back leaves the window");
        sara.Start("127.0.0.1",46874,46873);compose.Text="After the break";Press("Send");
        await Until(()=>sara.Messages(engine.Id).Any(m=>m.Text=="After the break"),"later messages arrive when the contact is back");
        Check(!sara.Messages(engine.Id).Any(m=>m.Text=="Waits for Sara"),"and the one taken back never does");

        using var omar=new PeerEngine(Path.Combine(root,"omar"),"Omar",new LinuxProtector(Path.Combine(root,"omar")));omar.Start("127.0.0.1",46876,46875);
        await engine.AddAddress("127.0.0.1:46876");await omar.AddAddress("127.0.0.1:46872");
        engine.Verify(omar.Id,engine.PairingCode(omar.Id));omar.Verify(engine.Id,omar.PairingCode(engine.Id));
        await Until(()=>people.ItemCount==2,"a second contact is listed");
        void Open(string name)=>people.SelectedItem=people.Items.First(p=>p!.ToString()!.Contains(name));
        var group=engine.CreateGroup("Team",[sara.Id,omar.Id]);await Until(()=>people.ItemCount==3,"a group is listed");
        Open("Team");compose.Text="Hello team";Press("Send");
        await Until(()=>sara.Messages(group).Any(m=>m.Text=="Hello team")&&omar.Messages(group).Any(m=>m.Text=="Hello team")&&Texts().Contains("Hello team"),"a group message is delivered and shown");
        for(int i=0;i<40;i++)sara.Queue(engine.Id,"Line "+i);
        Open("Sara");await Until(()=>Texts().Contains("Line 39"),"many messages at once are shown");
        Check(Texts().Contains("Line 11")&&!Texts().Contains("Line 5\n"),"the window loads the last 30");Press("Load older messages");
        await Until(()=>Texts().Contains("Line 5\n"),"and older ones on request");
        Draw("chat-long");

        // Words that are not sent yet belong to their chat. These parts run to the end even when one fails.
        var wrong=new List<string>();async Task Soft(Func<bool> test,string name){for(int i=0;i<50&&!test();i++)await Task.Delay(100);if(test())Check(true,name);else{wrong.Add(name);Console.WriteLine("FAIL: "+name);}}
        var app=(ClassicDesktopStyleApplicationLifetime)Application.Current!.ApplicationLifetime!;string Box()=>compose.Text??"";
        async Task Answer(string label){
            for(int i=0;i<50;i++){
                var button=app.Windows.Where(w=>w!=window).SelectMany(w=>w.GetVisualDescendants().OfType<Button>()).FirstOrDefault(b=>label=="*"?b.Content is string:b.Content as string==label);
                if(button!=null){button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(200);return;}
                await Task.Delay(100);
            }
            throw new Exception("No dialog offers "+label);
        }
        Open("Sara");compose.Text="Only for Sara";Open("Omar");await Soft(()=>Box()=="","another chat does not show the words typed for Sara");
        compose.Text="Only for Omar";Open("Sara");await Soft(()=>Box()=="Only for Sara","they are there again on return");
        Open("Omar");await Soft(()=>Box()=="Only for Omar","and so are the words of the other chat");
        Press("Send");Open("Sara");await Soft(()=>omar.Messages(engine.Id).Any(m=>m.Text=="Only for Omar"),"they go to the chat they were typed in");
        await Soft(()=>Box()=="Only for Sara"&&!sara.Messages(engine.Id).Any(m=>m.Text.StartsWith("Only for")),"switching while they are sent keeps the words of the open chat");
        Open("Omar");await Soft(()=>Box()=="","and the sent ones are gone");

        Open("Sara");var draft=engine.CreateVoiceDraft(sara.Id,false);var writer=engine.OpenVoiceDraftWriter(draft);
        for(int i=0;i<50;i++)await writer.WriteFrame(new byte[640]);await writer.CloseAsync();engine.FinalizeVoiceDraft(draft);
        compose.Text="About the recording";Press("Voice drafts");await Answer("*");await Answer("Send");
        await Soft(()=>sara.Messages(engine.Id).Any(m=>m.Text=="About the recording"&&m.FileName.EndsWith(".wav")),"a voice draft is sent with the words in the box");
        await Soft(()=>Box()=="","and the box is empty afterwards");
        foreach(var open in app.Windows.Where(w=>w!=window).ToArray())open.Close();

        // A deleted contact that is still online announces itself and is listed again, unverified.
        omar.GoOffline();Open("Omar");compose.Text="Never sent";Press("Delete / Leave");await Answer("Continue");await Until(()=>people.ItemCount==2,"a contact is deleted");
        await Soft(()=>Box()=="","and what was typed for it is gone");
        Check(wrong.Count==0,"every chat keeps its own words, and voice drafts are sent"+(wrong.Count>0?": "+string.Join("; ",wrong):""));
    }
}
