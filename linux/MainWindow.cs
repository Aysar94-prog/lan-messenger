using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using System.Diagnostics;
using System.Text;

namespace LanMessenger;

public sealed class MainWindow : Window
{
    PeerEngine? engine; LinuxProtector? protector; CallController? calls; CallSettings? callSettings;
    readonly string directory=Program.DataDirectory;
    readonly ListBox people=new(){HorizontalAlignment=HorizontalAlignment.Stretch};
    readonly StackPanel feed=new(){Spacing=10,Margin=new Thickness(20)};
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto};
    readonly TextBox compose=new(){Watermark="Write a message…",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=46,MaxHeight=140};
    readonly TextBlock heading=new(){Text="Welcome to LAN Messenger",FontSize=23,FontWeight=FontWeight.SemiBold};
    readonly TextBlock status=new(){Text="Opening your encrypted profile…",TextWrapping=TextWrapping.Wrap};
    readonly TextBlock identity=new(){FontSize=13,TextWrapping=TextWrapping.Wrap};
    readonly WrapPanel toolbar=new(){Orientation=Orientation.Horizontal};
    readonly WrapPanel actions=new(){Orientation=Orientation.Horizontal};
    readonly StackPanel callPanel=new(){Spacing=8};
    readonly TextBlock callStatus=new(){FontSize=16,TextWrapping=TextWrapping.Wrap};
    readonly Image localVideo=new(){Width=200,Height=150,Stretch=Stretch.Uniform};
    readonly Image remoteVideo=new(){Width=320,Height=240,Stretch=Stretch.Uniform};
    readonly DispatcherTimer clock=new(){Interval=TimeSpan.FromSeconds(1)};
    string? selected; readonly Dictionary<string,string> unsent=[]; string rendered="",peopleSignature="";int limit=30,dirty=1;bool closing,refreshing;
    LinuxRecording? recording; string? recordingDraft; Process? playback;
    readonly List<Bitmap> thumbnails=[];
    TrayIcon? tray;
    record Person(string Id,string Label){public override string ToString()=>Label;}
    public MainWindow(){
        Title="LAN Messenger — Linux";Width=1180;Height=780;MinWidth=860;MinHeight=580;
        Background=Brush.Parse("#F3F5F9");FontFamily=new FontFamily("Inter, Noto Sans, DejaVu Sans");
        var iconPath=Path.Combine(AppContext.BaseDirectory,"lan-messenger.ico");if(File.Exists(iconPath))Icon=new WindowIcon(iconPath);
        toolbar.Children.Add(Act("Add by IP",AddAddress));toolbar.Children.Add(Act("New group",NewGroup));toolbar.Children.Add(Act("Profile",Profile));toolbar.Children.Add(Act("Online / Offline",ToggleOnline));toolbar.Children.Add(Act("Refresh",async()=>{if(engine!=null)await engine.Announce();}));
        toolbar.Children.Add(Act("About",()=>Notice("LAN Messenger for Linux",$"Version {Program.Version} • Linux Mint x64\nNative Linux frontend using the existing LAN Messenger engine.\nText, groups, files, voice messages and calls use the existing peer protocols.")));
        var top=new StackPanel{Spacing=8,Margin=new Thickness(18,14)};top.Children.Add(new TextBlock{Text="LAN Messenger",FontSize=25,FontWeight=FontWeight.Bold,Foreground=Brush.Parse("#204D8E")});top.Children.Add(toolbar);
        var sidebar=new DockPanel{Margin=new Thickness(12,0,10,12),MinWidth=250};
        var foot=new StackPanel{Spacing=8,Margin=new Thickness(8)};foot.Children.Add(identity);foot.Children.Add(status);DockPanel.SetDock(foot,Dock.Bottom);sidebar.Children.Add(foot);sidebar.Children.Add(people);
        var chat=new DockPanel{Margin=new Thickness(0,0,14,14)};
        var title=new StackPanel{Margin=new Thickness(16,10),Spacing=10};title.Children.Add(heading);
        actions.Children.Add(Act("Verify device",Verify));actions.Children.Add(Act("Voice call",()=>StartCall(false)));actions.Children.Add(Act("Video call",()=>StartCall(true)));actions.Children.Add(Act("Call access",CallAccess));actions.Children.Add(Act("Members",Members));actions.Children.Add(Act("Clear chat",Clear));actions.Children.Add(Act("Delete / Leave",Delete));title.Children.Add(actions);DockPanel.SetDock(title,Dock.Top);chat.Children.Add(title);
        callPanel.Children.Add(callStatus);var videos=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10};videos.Children.Add(remoteVideo);videos.Children.Add(localVideo);callPanel.Children.Add(videos);
        var callButtons=new WrapPanel();callButtons.Children.Add(Act("Answer voice",()=>Run(()=>calls!.AcceptAsync())));callButtons.Children.Add(Act("Answer video",()=>Run(()=>calls!.AcceptAsync(true,false))));callButtons.Children.Add(Act("Decline / End",()=>{var state=calls?.Snapshot()?.State;if(state==CallProtocol.State.IncomingRinging)calls!.Decline();else if(state==CallProtocol.State.OutgoingRinging)calls!.CancelOutgoing();else calls?.Hangup();return Task.CompletedTask;}));callButtons.Children.Add(Act("Mute / Unmute",()=>{calls?.SetMuted(!(calls?.IsMuted()??false));return Task.CompletedTask;}));callButtons.Children.Add(Act("Camera on / off",()=>{var s=calls?.Snapshot();if(s!=null)calls!.SetCamera(s.CallId,!(s.Video?.LocalCamera??false));return Task.CompletedTask;}));callButtons.Children.Add(Act("Accept video upgrade",()=>{var s=calls?.Snapshot();if(s?.Video?.Request!=null)calls!.AcceptVideoUpgrade(s.CallId,s.Video.Request);return Task.CompletedTask;}));callPanel.Children.Add(callButtons);callPanel.Margin=new Thickness(16,4);callPanel.IsVisible=false;DockPanel.SetDock(callPanel,Dock.Top);chat.Children.Add(callPanel);
        var bottom=new StackPanel{Spacing=8,Margin=new Thickness(16,10)};var attach=new WrapPanel();attach.Children.Add(Act("File / Photo",()=>Attach(false,false)));attach.Children.Add(Act("Fast file",()=>Attach(true,false)));attach.Children.Add(Act("Send folder",()=>Attach(false,true)));attach.Children.Add(Act("Record / Stop voice",Record));attach.Children.Add(Act("Voice drafts",Drafts));attach.Children.Add(Act("Stop playback",()=>{LinuxProcess.Stop(playback);playback=null;return Task.CompletedTask;}));bottom.Children.Add(attach);
        var sender=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto")};sender.Children.Add(compose);var send=Act("Send",Send);send.Background=Brush.Parse("#2463B8");send.Foreground=Brushes.White;Grid.SetColumn(send,1);sender.Children.Add(send);bottom.Children.Add(sender);DockPanel.SetDock(bottom,Dock.Bottom);chat.Children.Add(bottom);
        scroll.Content=feed;chat.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(12),Child=scroll});
        var body=new Grid{ColumnDefinitions=new ColumnDefinitions("280,*")};body.Children.Add(sidebar);Grid.SetColumn(chat,1);body.Children.Add(chat);
        var root=new DockPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);root.Children.Add(body);Content=root;
        people.SelectionChanged+=(_,_)=>{if(refreshing)return;Select((people.SelectedItem as Person)?.Id);limit=30;rendered="";Volatile.Write(ref dirty,1);Refresh();};
        compose.AddHandler(InputElement.KeyDownEvent,async(_,e)=>{if(e.Key==Key.Enter&&!e.KeyModifiers.HasFlag(KeyModifiers.Shift)){e.Handled=true;await Safe(Send);}},Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Opened+=async(_,_)=>await Initialize();
        clock.Tick+=(_,_)=>{if(Interlocked.Exchange(ref dirty,0)!=0)Refresh();RenderCall();};
        Closing+=(_,e)=>{if(closing)return;e.Cancel=true;_=Shutdown();};
        if(Icon!=null){
            var menu=new NativeMenu();var show=new NativeMenuItem("Open LAN Messenger");show.Click+=(_,_)=>{Show();Activate();};var quit=new NativeMenuItem("Quit");quit.Click+=(_,_)=>Close();menu.Items.Add(show);menu.Items.Add(quit);
            tray=new TrayIcon{Icon=Icon,ToolTipText="LAN Messenger",Menu=menu,IsVisible=true};tray.Clicked+=(_,_)=>{Show();Activate();};TrayIcon.SetIcons(Application.Current!,new TrayIcons{tray});
        }
    }
    static Button Act(string text,Func<Task> action){var b=new Button{Content=text,Margin=new Thickness(0,0,6,5),Padding=new Thickness(12,7)};b.Click+=async(_,_)=>{b.IsEnabled=false;try{await action();}catch(Exception e){var top=TopLevel.GetTopLevel(b) as Window;while(top?.Owner is Window owner)top=owner;if(top is MainWindow w)await w.Notice("Could not complete action",e.Message);}finally{b.IsEnabled=true;}};return b;}
    async Task Safe(Func<Task> action){try{await action();}catch(Exception e){await Notice("LAN Messenger",e.Message);}}
    async Task Initialize(){
        try{
            engine=await Task.Run(()=>{protector=new LinuxProtector(directory);return new PeerEngine(directory,Environment.UserName+" — Linux",protector);});
            callSettings=new CallSettings(directory);
            calls=new CallController(engine,callSettings){MediaFactory=new WebRtcCallMedia.Factory(),VideoMediaFactory=()=>new LinuxVideo(),VideoEnabled=true};
            calls.CameraEligible=_=>Directory.GetFiles("/dev","video*").Length>0;
            engine.CallVideoSupport=()=>calls.VideoEnabled;
            engine.CallConnectReceived+=(peer,stream,_)=>CallChannel.AdoptIncoming(stream,peer,calls);
            engine.CallEngineOffline+=calls.OnOffline;engine.Forgotten+=calls.OnPeerRevoked;
            calls.SetCallback(_=>Dispatcher.UIThread.Post(RenderCall));
            calls.AttachVideoSinks(new VideoSink(localVideo),new VideoSink(remoteVideo));
            engine.Changed+=()=>Volatile.Write(ref dirty,1);
            engine.TransferProgress+=(_,done,total)=>Dispatcher.UIThread.Post(()=>status.Text=$"Transfer {done/1024:N0} / {total/1024:N0} KiB");
            engine.Received+=m=>{Volatile.Write(ref dirty,1);if(!IsActive)Notify("New message received");};
            engine.Forgotten+=_=>Dispatcher.UIThread.Post(()=>status.Text="A contact revoked device verification.");
            if(!File.Exists(Path.Combine(directory,"offline")))await Task.Run(()=>engine.Start());
            clock.Start();Refresh();
        }catch(Exception e){status.Text="Startup failed";await Notice("Could not open LAN Messenger",e.Message+"\nYour saved data has been preserved.");}
    }
    void Refresh(){
        if(engine==null||closing)return;
        var summary=engine.ConversationSummaries();
        var rows=engine.Peers.Select(p=>new Person(p.Id,$"{(p.Online?"●":"○")}  {p.Name}\n{p.Security}{(summary.GetValueOrDefault(p.Id)?.Unread>0?$" • {summary[p.Id].Unread} unread":"")}"))
            .Concat(engine.Groups.Select(g=>new Person(g.Id,$"▣  {g.Name}\nGroup • {g.Members.Length} members"))).ToArray();
        var signature=string.Join("|",rows.Select(r=>r.Id+r.Label));
        if(signature!=peopleSignature){refreshing=true;people.ItemsSource=rows;people.SelectedItem=rows.FirstOrDefault(r=>r.Id==selected);refreshing=false;peopleSignature=signature;}
        identity.Text=$"{engine.Name}\n{engine.NetworkState} • Linux {Program.Version}";status.Text=engine.LastConnectionError.Length>0?$"{engine.Pending} queued • A peer connection closed. Retry if a message remains queued.":$"{engine.Pending} queued";
        heading.Text=selected==null?"Choose a contact to start chatting":engine.DisplayName(selected);
        if(selected==null){if(rendered!="welcome"){ClearFeed();feed.Children.Add(new TextBlock{Text="Private messages on your local network\n\nDevices appear automatically. You can also add a device by IP.\nVerify each device by comparing its complete safety code.\n\nNo accounts or cloud server required.",TextWrapping=TextWrapping.Wrap,FontSize=17,Foreground=Brush.Parse("#54657D")});rendered="welcome";}return;}
        var page=engine.RecentMessages(selected,limit);var stamp=selected+":"+string.Join('|',page.Items.Select(m=>m.Id+m.Status+engine.HasAttachment(m)));
        if(stamp==rendered)return;rendered=stamp;ClearFeed();
        if(page.TotalCount>limit)feed.Children.Add(Act("Load older messages",()=>{limit+=30;rendered="";Refresh();return Task.CompletedTask;}));
        if(page.Items.Length==0)feed.Children.Add(new TextBlock{Text="No messages yet. Say hello.",Foreground=Brushes.Gray});
        foreach(var m in page.Items){
            var card=new StackPanel{Spacing=7};card.Children.Add(new TextBlock{Text=$"{engine.DisplayName(m.From)} • {DateTimeOffset.FromUnixTimeMilliseconds(m.Time).ToLocalTime():g}",FontSize=11,Foreground=Brush.Parse("#5B6A7D")});
            if(m.Text.Length>0)card.Children.Add(new SelectableTextBlock{Text=m.Text,TextWrapping=TextWrapping.Wrap});
            if(m.FileName.Length>0){
                bool voice=VoiceMarker.TryParse(m.FileName,out _);card.Children.Add(new TextBlock{Text=voice?"🎙 Voice message":$"📎 {m.FileName} ({m.FileSize/1024:N0} KiB)",TextWrapping=TextWrapping.Wrap});
                if(PeerEngine.IsImageAttachment(m)&&engine.HasAttachment(m)&&m.FileSize<12*1024*1024){try{var bitmap=new Bitmap(new MemoryStream(engine.ReadAttachment(m)));thumbnails.Add(bitmap);card.Children.Add(new Image{Source=bitmap,MaxWidth=360,MaxHeight=240,HorizontalAlignment=HorizontalAlignment.Left,Stretch=Stretch.Uniform});}catch{}}
                var options=new WrapPanel();options.Children.Add(Act(voice?"Play":"Open / Download",()=>OpenAttachment(m,voice)));options.Children.Add(Act("Save as…",()=>SaveAttachment(m)));options.Children.Add(Act("Pause",()=>{engine.CancelDownload(m);return Task.CompletedTask;}));card.Children.Add(options);
            }
            card.Children.Add(new TextBlock{Text=m.Status,FontSize=11,Foreground=Brush.Parse("#2463B8")});
            feed.Children.Add(new Border{Child=card,Padding=new Thickness(14),CornerRadius=new CornerRadius(12),Background=Brush.Parse(m.From==engine.Id?"#E4EEFF":"#F1F3F6"),HorizontalAlignment=m.From==engine.Id?HorizontalAlignment.Right:HorizontalAlignment.Left,MaxWidth=650,MinWidth=160});
        }
        scroll.ScrollToEnd();
        if(IsActive&&engine.Unread(selected)>0){var id=selected;_=Task.Run(()=>engine.MarkRead(id));}
    }
    void ClearFeed(){feed.Children.Clear();foreach(var bmp in thumbnails)bmp.Dispose();thumbnails.Clear();}
    void RequireConversation(){if(engine==null)throw new IOException("Profile is not ready.");if(selected==null)throw new IOException("Choose a conversation first.");}
    Task Run(Func<Task> work)=>Task.Run(work);
    // Unsent words belong to the chat they were typed in. What was typed before choosing a chat goes to the first one.
    void Select(string? id){
        if(id==selected)return;
        if(selected!=null)unsent[selected]=compose.Text??"";
        var words=id!=null&&unsent.Remove(id,out var kept)?kept:"";if(selected!=null||words.Length>0)compose.Text=words;
        selected=id;
    }
    // Sending can take a while: only the words that were sent go, in whichever chat they are by then.
    void Sent(string id,string words){if(id==selected){if(compose.Text==words)compose.Text="";}else if(unsent.GetValueOrDefault(id)==words)unsent.Remove(id);}
    async Task Send(){RequireConversation();var text=compose.Text??"";if(string.IsNullOrWhiteSpace(text))return;var id=selected!;await Run(()=>{engine!.Queue(id,text);return Task.CompletedTask;});Sent(id,text);Volatile.Write(ref dirty,1);Refresh();}
    async Task AddAddress(){if(engine==null)return;var host=await Ask("Add by IP","Enter the other device's IP address (optionally :port).");if(!string.IsNullOrWhiteSpace(host))await Run(()=>engine.AddAddress(host));}
    async Task Verify(){
        RequireConversation();var id=selected!;var peer=engine!.Peers.FirstOrDefault(p=>p.Id==id)??throw new IOException("Choose a contact rather than a group.");
        await Run(()=>engine.AddAddress(peer.Host+":"+peer.Port));
        var code=engine.PairingCode(id);
        if(await Confirm("Verify device",$"Compare this COMPLETE code with {peer.Name} using a trusted channel.\n\n{code}\n\nOnly confirm if every character matches. The other device must verify you too.","Codes match — verify"))await Run(()=>{engine.Verify(id,code);return Task.CompletedTask;});
    }
    async Task Profile(){
        if(engine==null)return;
        var action=await Pick("Profile and settings",["Change name","Change photo","Remove photo","Incoming calls on / off","Delete app data"]);
        if(action=="Change name"){var text=await Ask("Profile","Display name",engine.Name);if(text!=null)await Run(()=>{engine.Rename(text);return Task.CompletedTask;});}
        if(action=="Change photo"){
            var files=await StorageProvider.OpenFilePickerAsync(new(){Title="Choose profile photo",AllowMultiple=false,FileTypeFilter=[FilePickerFileTypes.ImageAll]});var path=files.FirstOrDefault()?.TryGetLocalPath();
            if(path!=null)await Run(()=>{if(new FileInfo(path).Length>2_000_000)throw new IOException("Choose an image smaller than 2 MB.");var bytes=File.ReadAllBytes(path);using var image=new Bitmap(new MemoryStream(bytes));if((long)image.PixelSize.Width*image.PixelSize.Height>32_000_000)throw new IOException("Image is too large.");engine.SetAvatar(bytes);return Task.CompletedTask;});
        }
        if(action=="Remove photo")await Run(()=>{engine.SetAvatar(null);return Task.CompletedTask;});
        if(action=="Incoming calls on / off"&&callSettings!=null){callSettings.AllowIncomingCalls=!callSettings.AllowIncomingCalls;await Notice("Incoming calls",callSettings.AllowIncomingCalls?"Incoming calls enabled.":"Incoming calls disabled.");}
        if(action=="Delete app data"&&await Confirm("Delete app data","Delete all conversations, attachments, groups and contacts on this device? Your identity, display name and profile photo are retained.","Delete local data")){await Run(()=>{engine.DeleteAllData();return Task.CompletedTask;});Select(null);unsent.Clear();rendered="";Volatile.Write(ref dirty,1);}
    }
    async Task CallAccess(){
        RequireConversation();var id=selected!;if(!engine!.Peers.Any(p=>p.Id==id&&p.Trusted))throw new IOException("Choose a verified contact first.");
        var current=engine.TrustedCallMask(id);
        var panel=new StackPanel{Margin=new Thickness(22),Spacing=12};panel.Children.Add(new TextBlock{Text="Trusted access for this verified device only. Auto-answer grants can allow this contact to start a call without a new prompt.",TextWrapping=TextWrapping.Wrap});
        var voice=new CheckBox{Content="Auto-answer voice",IsChecked=(current&1)!=0};var video=new CheckBox{Content="Auto-answer video",IsChecked=(current&2)!=0};var camera=new CheckBox{Content="Allow remote camera control during calls",IsChecked=(current&4)!=0};panel.Children.Add(voice);panel.Children.Add(video);panel.Children.Add(camera);var w=Dialog("Trusted call access",panel);
        panel.Children.Add(Act("Save grants",async()=>{var mask=(voice.IsChecked==true?1:0)|(video.IsChecked==true?2:0)|(camera.IsChecked==true?4:0);await Run(()=>{engine.SetTrustedCallMask(id,mask);return Task.CompletedTask;});w.Close();}));
        panel.Children.Add(Act("Revoke verification",async()=>{if(await Confirm("Revoke verification","Revoke trust and all call grants for this contact?","Revoke")){await Run(()=>{engine.Revoke(id);return Task.CompletedTask;});w.Close();}}));await w.ShowDialog(this);
    }
    async Task ToggleOnline(){if(engine==null)return;if(engine.Running){File.WriteAllText(Path.Combine(directory,"offline"),"");await Run(()=>{engine.GoOffline();return Task.CompletedTask;});}else{File.Delete(Path.Combine(directory,"offline"));await Run(()=>{engine.Start();return Task.CompletedTask;});}Volatile.Write(ref dirty,1);}
    async Task NewGroup(){if(engine==null)return;var name=await Ask("New group","Group name");if(string.IsNullOrWhiteSpace(name))return;var chosen=await ChooseMembers("Choose verified contacts",engine.Peers.Where(p=>p.Trusted).Select(p=>(p.Id,p.Name)));if(chosen==null||chosen.Length==0)return;await Run(()=>{engine.CreateGroup(name,chosen);return Task.CompletedTask;});}
    async Task Members(){
        RequireConversation();var g=engine!.Groups.FirstOrDefault(g=>g.Id==selected)??throw new IOException("Choose a group first.");
        if(g.Owner!=engine.Id){await Notice("Group members",string.Join('\n',g.Members.Select(engine.DisplayName)));return;}
        var options=new[]{"Add member","Re-invite member","Transfer ownership"};var action=await Pick("Manage group",options);if(action==null)return;
        var candidates=action=="Re-invite member"?engine.AllKnownMembers(g.Id).Where(m=>!m.Active).Select(m=>(m.Id,engine.DisplayName(m.Id))):action=="Transfer ownership"?g.Members.Where(id=>id!=engine.Id).Select(id=>(id,engine.DisplayName(id))):engine.Peers.Where(p=>p.Trusted&&!g.Members.Contains(p.Id)).Select(p=>(p.Id,p.Name));
        var ids=await ChooseMembers(action,candidates);if(ids==null||ids.Length==0)return;
        if(action=="Transfer ownership"){if(ids.Length!=1)throw new IOException("Choose exactly one new owner.");if(await Confirm("Transfer ownership","Hand over ownership and leave this group?","Transfer and leave"))await Run(()=>engine.TransferOwnership(g.Id,ids[0]));}
        else foreach(var id in ids)await Run(()=>action=="Re-invite member"?engine.ReinviteMember(g.Id,id):engine.AddMember(g.Id,id));
    }
    async Task Clear(){RequireConversation();var id=selected!;if(await Confirm("Clear chat","Delete this conversation's local messages and cached attachments?","Clear chat"))await Run(()=>{engine!.ClearConversation(id);return Task.CompletedTask;});}
    async Task Delete(){RequireConversation();var id=selected!;var group=engine!.Groups.FirstOrDefault(g=>g.Id==id);if(group?.Owner==engine.Id&&group.Members.Length>1){await Members();return;}if(await Confirm(group!=null?"Leave group":"Delete contact",group!=null?"Leave this group and remove its local history?":"Delete local history, forget this device and revoke verification?","Continue")){await Run(()=>{engine.DeleteConversation(id);return Task.CompletedTask;});if(selected==id)Select(null);unsent.Remove(id);rendered="";Volatile.Write(ref dirty,1);}}
    async Task Attach(bool fast,bool folder){
        RequireConversation();var id=selected!;string? path;
        if(folder){var folders=await StorageProvider.OpenFolderPickerAsync(new(){Title="Choose folder to send",AllowMultiple=false});path=folders.FirstOrDefault()?.TryGetLocalPath();}
        else{var files=await StorageProvider.OpenFilePickerAsync(new(){Title="Choose attachment",AllowMultiple=false});path=files.FirstOrDefault()?.TryGetLocalPath();}
        if(path==null)return;
        if(!await Confirm("Send attachment",$"{Path.GetFileName(path)}\n\n{(folder?"The folder will be packed into a ZIP attachment.":fast?"Fast payload bytes travel unencrypted; authorization uses verified TLS. Keep the original file available.":"The file will be prepared as an encrypted attachment.")}\n\nSend to {engine!.DisplayName(id)}?","Send"))return;
        var caption=compose.Text??"";status.Text="Preparing attachment…";
        await Run(async()=>{if(folder){using var archive=FolderArchive.Create(path,Path.Combine(directory,"folder-cache"),PeerEngine.MaxFileSize);await engine!.QueueFileFromPathAsync(id,caption,archive.Path,displayName:archive.Name);}else if(fast)await engine!.QueueFastFileAsync(id,caption,path);else await engine!.QueueFileFromPathAsync(id,caption,path);});Sent(id,caption);Volatile.Write(ref dirty,1);
    }
    async Task SaveAttachment(PeerEngine.Message m){
        if(engine==null)return;var file=await StorageProvider.SaveFilePickerAsync(new(){Title="Save attachment",SuggestedFileName=PeerEngine.SafeFileName(m.FileName)});var path=file?.TryGetLocalPath();if(path==null)return;
        await Run(async()=>{if(engine.HasAttachment(m))await engine.ExportAttachmentAsync(m,path);else await engine.DownloadToAsync(m,path);});Volatile.Write(ref dirty,1);
    }
    async Task OpenAttachment(PeerEngine.Message m,bool voice){
        if(engine==null)return;
        if(!engine.HasAttachment(m)){if(voice){await Run(()=>engine.DownloadAttachmentAsync(m));var until=DateTime.UtcNow.AddSeconds(60);while(!engine.HasAttachment(m)&&DateTime.UtcNow<until)await Task.Delay(100);if(!engine.HasAttachment(m))throw new IOException("Voice message is still downloading. Try again when complete.");}else{await SaveAttachment(m);return;}}
        if(voice){var wav=await Task.Run(()=>engine.ReadAttachment(m));await Play(wav);return;}
        var saved=engine.SavedDestination(m);
        if(string.IsNullOrEmpty(saved)){await SaveAttachment(m);return;}
        Process.Start(new ProcessStartInfo("xdg-open"){ArgumentList={saved},UseShellExecute=false});
    }
    async Task Play(byte[] wav){var validation=VoiceWav.Validate(wav);if(!validation.Pass||validation.Info==null)throw new IOException("Invalid voice message.");LinuxProcess.Stop(playback);var p=playback=LinuxProcess.Start("pacat",["--raw","--format=s16le","--rate=16000","--channels=1","--client-name=LAN Messenger"],input:true);await Task.Run(async()=>{try{await p.StandardInput.BaseStream.WriteAsync(wav.AsMemory((int)validation.Info.DataOffset,(int)validation.Info.DataBytes));p.StandardInput.Close();await p.WaitForExitAsync();}catch(ObjectDisposedException){} });}
    async Task Record(){
        RequireConversation();
        if(recording!=null){var active=recording;recording=null;await active.Stop();status.Text="Voice draft saved. Open Voice drafts to review and send.";await Drafts();return;}
        if(calls?.HasActive()==true)throw new IOException("End the current call before recording a voice message.");
        var id=selected!;recordingDraft=engine!.CreateVoiceDraft(id,engine.Groups.Any(g=>g.Id==id));recording=new LinuxRecording(engine,recordingDraft);recording.Start();status.Text="Recording voice — press Record / Stop voice to save. Maximum 5 minutes.";
    }
    async Task Drafts(){RequireConversation();var drafts=engine!.VoiceDraftsFor(selected!).Where(d=>d.State==VoiceDraftState.Finalized).ToArray();if(drafts.Length==0){await Notice("Voice drafts","No saved voice drafts in this conversation.");return;}var chosen=await Pick("Voice drafts",drafts.Select(d=>$"{DateTimeOffset.FromUnixTimeMilliseconds(d.CreatedAt).ToLocalTime():g} — {d.DurationMs/1000}s").ToArray());if(chosen==null)return;var draft=drafts[Array.IndexOf(drafts.Select(d=>$"{DateTimeOffset.FromUnixTimeMilliseconds(d.CreatedAt).ToLocalTime():g} — {d.DurationMs/1000}s").ToArray(),chosen)];var action=await Pick("Voice draft",["Play","Send","Delete"]);if(action=="Play")await Play(await Task.Run(()=>engine.ReadVoiceDraftWav(draft.Id)));if(action=="Send"){var words=compose.Text??"";await Run(()=>engine.SendVoiceDraft(draft.Id,words));Sent(draft.ConversationId,words);}if(action=="Delete"&&await Confirm("Delete draft","Permanently delete this voice draft?","Delete"))await Run(()=>{engine.DeleteVoiceDraft(draft.Id);return Task.CompletedTask;});}
    async Task StartCall(bool video){RequireConversation();if(recording!=null)throw new IOException("Stop recording before calling.");var id=selected!;if(!engine!.Peers.Any(p=>p.Id==id&&p.Trusted))throw new IOException("Choose a verified contact first.");await Run(()=>{calls!.StartCall(id,new Transport(engine,calls,id),video,true);return Task.CompletedTask;});}
    void RenderCall(){var snap=calls?.Snapshot();callPanel.IsVisible=snap!=null&&!snap.State.Terminal();if(!callPanel.IsVisible)return;var s=snap!;callStatus.Text=$"{engine!.DisplayName(s.PeerId)} • {s.State} • {s.ElapsedMs(PeerEngine.Now)/1000}s{(s.Muted?" • Muted":"")}\n{s.Video?.Phase} {s.Video?.FailureReason}";videosVisible(s.Video!=null);if(s.State==CallProtocol.State.IncomingRinging){Show();Activate();}void videosVisible(bool value){remoteVideo.IsVisible=value;localVideo.IsVisible=value;}}
    sealed class Transport(PeerEngine e,CallController c,string peer):CallController.ITransportFactory {public CallController.ITransport Open(string id)=>CallChannel.OpenOutgoing(e.OpenCallConnectionAsync(peer,id).GetAwaiter().GetResult(),peer,id,c);}
    sealed class VideoSink(Image image):ICallVideoFrameSink {
        CallVideoFrame? latest;int queued;
        public void OnFrame(object data){if(data is not CallVideoFrame frame)return;Interlocked.Exchange(ref latest,frame);if(Interlocked.Exchange(ref queued,1)!=0)return;Dispatcher.UIThread.Post(()=>{try{var f=Interlocked.Exchange(ref latest,null);if(f==null)return;var bitmap=new WriteableBitmap(new PixelSize(f.Width,f.Height),new Vector(96,96),Avalonia.Platform.PixelFormat.Bgra8888,Avalonia.Platform.AlphaFormat.Opaque);using(var fb=bitmap.Lock()){for(int y=0;y<f.Height;y++)System.Runtime.InteropServices.Marshal.Copy(f.Bgra,y*f.Stride,fb.Address+y*fb.RowBytes,f.Width*4);}var old=image.Source as IDisposable;image.Source=bitmap;old?.Dispose();}finally{Volatile.Write(ref queued,0);}});}
    }
    void Notify(string message){try{var p=new ProcessStartInfo("notify-send"){UseShellExecute=false};p.ArgumentList.Add("LAN Messenger");p.ArgumentList.Add(message);Process.Start(p)?.Dispose();}catch{}}
    async Task Shutdown(){closing=true;clock.Stop();if(recording!=null){try{await recording.Stop();}catch{}}LinuxProcess.Stop(playback);await Task.Run(()=>{calls?.Shutdown();engine?.Dispose();protector?.Dispose();});tray?.Dispose();ClearFeed();Close();}
    Window Dialog(string title,Control content)=>new(){Title=title,Width=520,SizeToContent=SizeToContent.Height,MaxHeight=650,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=content,CanResize=true};
    public async Task Notice(string title,string message){var panel=new StackPanel{Margin=new Thickness(22),Spacing=16};panel.Children.Add(new SelectableTextBlock{Text=message,TextWrapping=TextWrapping.Wrap});var w=Dialog(title,panel);panel.Children.Add(Act("OK",()=>{w.Close();return Task.CompletedTask;}));await w.ShowDialog(this);}
    async Task<bool> Confirm(string title,string message,string accept){var panel=new StackPanel{Margin=new Thickness(22),Spacing=16};panel.Children.Add(new SelectableTextBlock{Text=message,TextWrapping=TextWrapping.Wrap});var w=Dialog(title,panel);var buttons=new WrapPanel();buttons.Children.Add(Act(accept,()=>{w.Close(true);return Task.CompletedTask;}));buttons.Children.Add(Act("Cancel",()=>{w.Close(false);return Task.CompletedTask;}));panel.Children.Add(buttons);return await w.ShowDialog<bool>(this);}
    async Task<string?> Ask(string title,string label,string initial=""){var panel=new StackPanel{Margin=new Thickness(22),Spacing=14};panel.Children.Add(new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap});var input=new TextBox{Text=initial};panel.Children.Add(input);var w=Dialog(title,panel);panel.Children.Add(Act("Continue",()=>{w.Close(input.Text??"");return Task.CompletedTask;}));w.Opened+=(_,_)=>input.Focus();return await w.ShowDialog<string?>(this);}
    async Task<string?> Pick(string title,string[] choices){var panel=new StackPanel{Margin=new Thickness(22),Spacing=12};var w=Dialog(title,panel);foreach(var choice in choices)panel.Children.Add(Act(choice,()=>{w.Close(choice);return Task.CompletedTask;}));return await w.ShowDialog<string?>(this);}
    async Task<string[]?> ChooseMembers(string title,IEnumerable<(string Id,string Name)> source){var panel=new StackPanel{Margin=new Thickness(22),Spacing=12};var boxes=source.Select(x=>(x.Id,Box:new CheckBox{Content=x.Name})).ToArray();foreach(var item in boxes)panel.Children.Add(item.Box);var w=Dialog(title,new ScrollViewer{Content=panel});panel.Children.Add(Act("Continue",()=>{w.Close(boxes.Where(x=>x.Box.IsChecked==true).Select(x=>x.Id).ToArray());return Task.CompletedTask;}));return await w.ShowDialog<string[]?>(this);}
}

sealed class LinuxRecording(PeerEngine engine,string draft)
{
    readonly CancellationTokenSource stop=new();Process? process;Task? worker;
    public void Start(){
        var writer=engine.OpenVoiceDraftWriter(draft);
        process=LinuxProcess.Start("parec",["--raw","--format=s16le","--rate=16000","--channels=1","--latency-msec=40","--client-name=LAN Messenger voice message"],output:true);
        var stream=process.StandardOutput.BaseStream;
        worker=Task.Run(async()=>{try{for(int i=0;i<15000&&!stop.IsCancellationRequested;i++){var frame=new byte[640];await stream.ReadExactlyAsync(frame,stop.Token);await writer.WriteFrame(frame);}await writer.CloseAsync();engine.FinalizeVoiceDraft(draft);}catch(OperationCanceledException){await writer.CloseAsync();engine.FinalizeVoiceDraft(draft);}catch{writer.Abort();engine.InvalidateVoiceDraft(draft);throw;}finally{LinuxProcess.Stop(process);process=null;}});
    }
    public async Task Stop(){stop.Cancel();if(worker!=null)await worker;}
}
