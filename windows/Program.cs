namespace LanMessenger;
static class Program
{
    [STAThread]
    static void Main() {
        ApplicationConfiguration.Initialize();
        using var instance=new Mutex(true,"Local\\LANMessengerPeer-"+Environment.UserName,out var first);
        var showName="Local\\LANMessengerShow-"+Environment.UserName;
        if(!first){
            // Opening the app again brings back the window that is hidden in the tray.
            if(EventWaitHandle.TryOpenExisting(showName,out var running)){using(running)running.Set();return;}
            MessageBox.Show("LAN Messenger is already running.","LAN Messenger");return;
        }
        using var show=new EventWaitHandle(false,EventResetMode.AutoReset,showName);
        try{
            var window=new ChatWindow();
            var waiting=ThreadPool.RegisterWaitForSingleObject(show,(_,_)=>window.ShowFromOutside(),null,Timeout.Infinite,false);
            try{Application.Run(window);}finally{waiting.Unregister(null);}
        }catch(Exception e){MessageBox.Show("LAN Messenger could not start. "+e.Message,"LAN Messenger");}
    }
}
sealed partial class ChatWindow : Form
{
    public const string AppVersion="3.2";
    readonly PeerEngine engine;
    readonly NotifyIcon tray=new(){Icon=SystemIcons.Information,Text="LAN Messenger",Visible=true};
    readonly ToolTip tips=new();
    bool pendingFast,sendBusy;
    readonly Dictionary<string,(Control card,string content,PeerEngine.Message message)> cards=[];
    string feedConversation=""; int feedWidth;
    readonly Dictionary<string,Label> statusLabels=[];
    // Per-conversation pagination/view state and bounded caches (windows/PLAN-CHAT-PERFORMANCE.md).
    const int InitialVisibleMessages=10, OlderPageSize=20, MaxCachedChats=3, MaxCachedCards=600;
    readonly Dictionary<string,ChatViewState> chatViews=[];
    readonly ThumbnailCache thumbnails=new();
    bool loadingOlder;
    Control? olderHint;
    Control? emptyHint;

    // Conversation header and composer actions. The icons all have tooltips and accessible names.
    readonly RoundButton verify=new(){Text="Verify device",AutoSize=true,Primary=true,Anchor=AnchorStyles.None};
    readonly RoundButton members=IconButton("\uE716","Members"),callButton=IconButton("\uE717","Call"),searchButton=IconButton("\uE721","Search this conversation (Ctrl+F)"),chatMore=IconButton("\uE712","More conversation actions");
    readonly RoundButton moreButton=IconButton("\uE700","Menu"),createGroup=IconButton("\uE902","New group");
    readonly RoundButton attach=IconButton("\uE723","Attach a file or folder · encrypted, up to 1 GB"),fastTransfer=IconButton("\uE945","Fast file · unencrypted, up to 1 TB");
    readonly RoundButton recordVoice=IconButton("\uE720","Record a voice message"),stopRecording=IconButton("\uE71A","Stop recording and save");
    readonly RoundButton send=IconButton("\uE724","Send (Enter)",primary:true);
    bool canLeaveGroup;
    ToolStripMenuItem scan=null!,add=null!;
    static RoundButton IconButton(string glyph,string name,bool primary=false)=>new(){Glyph=glyph,AccessibleName=name,Plain=!primary,Primary=primary,Round=true,Padding=Padding.Empty,Margin=new Padding(2,0,2,0),Anchor=AnchorStyles.None};

    // The attachments of the open conversation. Not shown; the native integration check reads them.
    readonly ComboBox files=new(){DropDownStyle=ComboBoxStyle.DropDownList};
    readonly Button saveFile=new();
    record FileItem(PeerEngine.Message Message){public override string ToString()=>Message.FileName;}

    readonly Label groupNotice=new(){Text="Group messages and files are deleted automatically after 7 days.",Dock=DockStyle.Fill,Margin=Padding.Empty,TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true,Visible=false};
    readonly Panel avatarBox=new BufferedPanel(){Cursor=Cursors.Hand,Anchor=AnchorStyles.None,AccessibleName="Change your profile picture"},headerAvatar=new BufferedPanel(){Anchor=AnchorStyles.None};
    readonly Label ownName=new(){Dock=DockStyle.Fill,AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,Cursor=Cursors.Hand};
    readonly ContextMenuStrip contactMenu=new();
    Image? avatarImage;
    bool exiting; string? notificationPeer;
    public int NotificationCount {get;private set;}
    readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    readonly ListBox contacts = new() { Dock=DockStyle.Fill, IntegralHeight=false, BorderStyle=BorderStyle.None, Margin=Padding.Empty, AccessibleName="Conversations" };
    readonly Label status = new() { Dock=DockStyle.Fill, AutoEllipsis=true, UseMnemonic=false, TextAlign=ContentAlignment.MiddleLeft };
    readonly RoundButton connection = new() { Text="Go offline", AutoSize=true, Anchor=AnchorStyles.None };
    readonly ToolStripMenuItem trayConnection = new("Go offline");
    readonly string preferencePath;
    bool requestedOnline;
    readonly Label heading = new() { Dock=DockStyle.Fill, Margin=Padding.Empty, AutoEllipsis=true, UseMnemonic=false, TextAlign=ContentAlignment.BottomLeft };
    readonly Label subheading = new LineLabel() { Dock=DockStyle.Fill, Margin=new Padding(1,0,0,0), AutoEllipsis=true, UseMnemonic=false, TextAlign=ContentAlignment.TopLeft };
    readonly BufferedFeed feed = new() { Dock=DockStyle.Fill, AutoScroll=true, FlowDirection=FlowDirection.TopDown, WrapContents=false, Margin=Padding.Empty };
    readonly FlowLayoutPanel attachmentDraft = new() { Dock=DockStyle.Fill, FlowDirection=FlowDirection.LeftToRight, WrapContents=false, AutoScroll=true, Visible=false, Margin=Padding.Empty };
    readonly TextBox composer = new() { Multiline=true, BorderStyle=BorderStyle.None, MaxLength=MessageText.MaxLength, PlaceholderText="Write a message…", Enabled=false, AccessibleName="Message" };
    readonly Dictionary<string,string> drafts=[];
    string? selected;
    // The picked file's path, not its bytes — a 1 GB attachment is never fully read into memory
    // just to sit in the compose draft; it's streamed from disk only once actually queued to send.
    string? pendingAttachmentPath; string pendingAttachmentName=""; string? pendingAttachmentTarget;
    TableLayoutPanel chatPanel=null!; WelcomePanel welcome=null!;
    RowStyle pendingAttachmentRow=null!,groupNoticeRow=null!,inputRow=null!;
    const long ThumbnailPreviewCap=20*1024*1024;
    readonly Dictionary<string,(long done,long total)> transferProgress=[];
    // Decoded once per picture change, not per paint, which owner-draw would otherwise do on every
    // scroll or focus repaint.
    readonly Dictionary<string,Image> avatarCache=[];
    string lastFeed="", lastContacts="";
    bool rendering,updatingView,renderPending;

    public ChatWindow() : this(null,null) {}
    public ChatWindow(string? dataDirectory,IStorageProtector? protector)
    {
        Text="LAN Messenger"; Size=new Size(S(1120),S(780)); MinimumSize=new Size(S(780),S(560)); StartPosition=FormStartPosition.CenterScreen;
        try{var appIcon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);if(appIcon!=null){Icon=appIcon;tray.Icon=appIcon;}}catch{}
        var data=dataDirectory??Environment.GetEnvironmentVariable("LAN_MESSENGER_DATA") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LanMessenger");
        preferences=new UiPreferences(data);Theme.Select(preferences.Theme);
        Font=Theme.Font(11); BackColor=Theme.Panel; ForeColor=Theme.Ink; RightToLeft=RightToLeft.No;
        preferencePath=Path.Combine(data,"network-preference.txt");
        requestedOnline=!File.Exists(preferencePath)||File.ReadAllText(preferencePath).Trim()!="Offline";
        engine=new PeerEngine(data,Environment.UserName,protector);
        folderDraftRoot=Path.Combine(data,"folder-drafts");
        _=Task.Run(()=>{try{FolderArchive.CleanupAbandoned(folderDraftRoot);}catch(IOException){}catch(UnauthorizedAccessException){}});
        try{var raw=engine.Avatar;if(raw!=null)avatarImage=TryImageThumbnail(raw,128,128);}catch{}
        BuildLayout();BuildSearch();BuildReply();BuildChatRows();BuildMenus();BuildContactMenu();BuildMessageMenu();BuildDropAndPaste(data);
        Theme.NativeTheme(this);foreach(Control c in new Control[]{contacts,feed,attachmentDraft,composer})Theme.NativeTheme(c);

        createGroup.Click+=(_,_)=>CreateGroup();avatarBox.Click+=async(_,_)=>await ChangeAvatar();ownName.Click+=(_,_)=>ChangeName();
        attach.Click+=async(_,_)=>await AttachFile();fastTransfer.Click+=async(_,_)=>await PickAttachment(true);members.Click+=(_,_)=>ShowMembers();
        recordVoice.Click+=(_,_)=>StartVoiceRecording();stopRecording.Click+=(_,_)=>StopVoiceRecording();
        verify.Click+=(_,_)=>VerifyDevice();callButton.Click+=(_,_)=>StartCallToSelected();
        feed.Resize+=(_,_)=>{if(selected==null)return;if(IsHandleCreated)BeginInvoke(new Action(SettleFeed));if(feed.Width!=feedWidth){lastFeed="";Render();}else if(heldAtEnd&&feedConversation==selected)ScrollToEnd();};feed.TopReached+=LoadOlderPage;
        var trayMenu=new ContextMenuStrip();trayMenu.Items.Add("Open LAN Messenger",null,(_,_)=>RestoreWindow());trayMenu.Items.Add(trayConnection);trayMenu.Items.Add("Test notification",null,(_,_)=>ShowNotification(null,"LAN Messenger","This is a test notification from LAN Messenger."));trayMenu.Items.Add("Exit",null,(_,_)=>{exiting=true;Close();});tray.ContextMenuStrip=trayMenu;tray.DoubleClick+=(_,_)=>RestoreWindow();tray.BalloonTipClicked+=(_,_)=>RestoreWindow(notificationPeer);
        connection.Click+=(_,_)=>ConnectionButtonClicked();trayConnection.Click+=(_,_)=>ConnectionButtonClicked();
        engine.Received+=m=>{if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(new Action(()=>{
            Render();var conversation=m.GroupId.Length>0?m.GroupId:m.From;
            // Muted conversations only count as unread; an open conversation is already on screen.
            if(preferences.Muted(conversation)||ActiveForm==this&&selected==conversation)return;
            ShowNotification(conversation,engine.DisplayName(conversation),"New encrypted message");}));}catch{}};
        engine.Forgotten+=peerId=>{if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(new Action(()=>{Render();ShowNotification(peerId,"LAN Messenger",engine.DisplayName(peerId)+" has removed you as a contact. Verify again to keep chatting.");}));}catch{}};
        // Attachment transfers run on background connection threads, not the UI thread — marshal
        // back to update the in-flight "Sending NN%" status shown on the message's own bubble.
        engine.TransferProgress+=(id,done,total)=>{if(IsDisposed||!IsHandleCreated)return;try{BeginInvoke(new Action(()=>{if(IsDisposed)return;if(done>=total)transferProgress.Remove(id);else transferProgress[id]=(done,total);UpdateTransferLabels();}));}catch{}};
        FormClosing+=(_,e)=>{if(!exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;StopVoiceRecording();Hide();ShowNotification(null,"LAN Messenger","Still running. Right-click the tray icon and choose Exit to stop.");}};
        contacts.SelectedIndexChanged+=(_,_)=>{if(!rendering)OpenConversation((contacts.SelectedItem as ContactItem)?.Id);};
        contacts.MouseUp+=(_,e)=>{if(e.Button==MouseButtons.Left&&composer.CanFocus)composer.Focus();};
        contactFilter.TextChanged+=(_,_)=>{SetDirection(contactFilter);Render();};
        send.Click+=async(_,_)=>await Send();composer.KeyDown+=async(_,e)=>{if(e.KeyCode==Keys.Enter&&!e.Shift){e.SuppressKeyPress=true;await Send();}};
        composer.TextChanged+=(_,_)=>{SetDirection(composer);FitComposer();};
        timer.Tick+=(_,_)=>{TickVoiceRecording();TickVoicePlayback();Render();TickCallView();};Shown+=(_,_)=>{timer.Start();if(requestedOnline)SetConnection(true,false);else Render();};
        Microsoft.Win32.SystemEvents.UserPreferenceChanged+=SystemThemeChanged;
        FormClosed+=(_,_)=>{Microsoft.Win32.SystemEvents.UserPreferenceChanged-=SystemThemeChanged;ClearPendingAttachment();StopVoiceRecording();StopActivePlayer();callController?.Shutdown();timer.Stop();searchDelay.Stop();tray.Visible=false;tray.Dispose();engine.Dispose();};
        InitializeCalls(data);Render();
    }

    // Two panes: conversations on the left, the open conversation (or a welcome page) on the right.
    void BuildLayout()
    {
        TableLayoutPanel Table(Color back,params int[] columns)
        {
            var table=new TableLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=back,ColumnCount=columns.Length,RowCount=1};
            foreach(int width in columns)table.ColumnStyles.Add(width==0?new(SizeType.Percent,100):width<0?new(SizeType.AutoSize):new(SizeType.Absolute,S(width)));
            table.RowStyles.Add(new(SizeType.Percent,100));return table;
        }
        foreach(var button in new[]{members,callButton,searchButton,chatMore,moreButton,createGroup,attach,fastTransfer,recordVoice,stopRecording,send}){button.Size=new Size(S(40),S(40));tips.SetToolTip(button,button.AccessibleName);}
        stopRecording.Fill=()=>Theme.Danger;stopRecording.Visible=false;

        var split=new SplitContainer{Size=new Size(S(1000),S(600)),Dock=DockStyle.Fill,FixedPanel=FixedPanel.Panel1,SplitterWidth=S(4),TabStop=false,BackColor=Theme.Panel,Panel1MinSize=S(240),Panel2MinSize=S(420),SplitterDistance=S(320)};
        var side=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,BackColor=Theme.Surface,Margin=Padding.Empty};side.ColumnStyles.Add(new(SizeType.Percent,100));
        foreach(int height in new[]{68,50})side.RowStyles.Add(new(SizeType.Absolute,S(height)));side.RowStyles.Add(new(SizeType.Percent,100));side.RowStyles.Add(new(SizeType.Absolute,S(56)));
        var profile=Table(Theme.Surface,60,0,-1,-1);profile.Padding=new Padding(S(6),0,S(8),0);
        avatarBox.Size=new Size(S(42),S(42));avatarBox.Paint+=(_,e)=>{e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;DrawAvatar(e.Graphics,new Rectangle(0,0,avatarBox.Width-1,avatarBox.Height-1),engine.Id,engine.Name,false,avatarImage);};tips.SetToolTip(avatarBox,"Change your picture");
        ownName.Font=Theme.Font(13,FontStyle.Bold);tips.SetToolTip(ownName,"Change your name");
        profile.Controls.Add(avatarBox,0,0);profile.Controls.Add(ownName,1,0);profile.Controls.Add(createGroup,2,0);profile.Controls.Add(moreButton,3,0);
        var filter=new RoundField(contactFilter,"\uE721"){Margin=new Padding(S(12),S(4),S(12),S(8))};
        contacts.DrawMode=DrawMode.OwnerDrawFixed;contacts.ItemHeight=S(68);contacts.BackColor=Theme.Surface;contacts.ForeColor=Theme.Ink;contacts.DrawItem+=DrawContact;
        var footer=Table(Theme.Surface,0,-1);footer.Padding=new Padding(S(16),0,S(10),0);status.Font=Theme.Font(9);status.ForeColor=Theme.Muted;connection.Font=Theme.Font(9,FontStyle.Bold);
        footer.Controls.Add(status,0,0);footer.Controls.Add(connection,1,0);
        side.Controls.Add(profile,0,0);side.Controls.Add(filter,0,1);side.Controls.Add(contacts,0,2);side.Controls.Add(footer,0,3);split.Panel1.Controls.Add(side);

        chatPanel=new(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,BackColor=Theme.Surface,Visible=false,Margin=Padding.Empty};chatPanel.ColumnStyles.Add(new(SizeType.Percent,100));
        var header=Table(Theme.Surface,62,0,-1,-1,-1,-1,-1);header.Padding=new Padding(S(8),0,S(10),0);
        headerAvatar.Size=new Size(S(42),S(42));headerAvatar.Paint+=(_,e)=>{if(selected==null)return;e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;DrawAvatar(e.Graphics,new Rectangle(0,0,headerAvatar.Width-1,headerAvatar.Height-1),selected,engine.DisplayName(selected),members.Enabled);};
        var titles=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};titles.ColumnStyles.Add(new(SizeType.Percent,100));titles.RowStyles.Add(new(SizeType.Percent,54));titles.RowStyles.Add(new(SizeType.Percent,46));
        heading.Font=Theme.Font(13,FontStyle.Bold);subheading.Font=Theme.Font(9);subheading.ForeColor=Theme.Muted;titles.Controls.Add(heading,0,0);titles.Controls.Add(subheading,0,1);
        header.Controls.Add(headerAvatar,0,0);header.Controls.Add(titles,1,0);header.Controls.Add(verify,2,0);header.Controls.Add(callButton,3,0);header.Controls.Add(members,4,0);header.Controls.Add(searchButton,5,0);header.Controls.Add(chatMore,6,0);
        chatPanel.Controls.Add(header,0,0);

        feed.BackColor=feedHost.BackColor=Theme.ChatBg;feed.Padding=new Padding(S(12),0,S(4),0); // Vertical padding would be cut from the scroll range; the row spacer is the bottom gap.
        groupNotice.Font=Theme.Font(8.5f);groupNotice.ForeColor=Theme.Muted;groupNotice.BackColor=Theme.ChatBg;
        attachmentDraft.BackColor=Theme.Surface;attachmentDraft.Padding=new Padding(S(16),S(10),S(16),S(4));

        var input=Table(Theme.Surface,-1,-1,0,48,50);input.Padding=new Padding(S(8),0,S(8),0);
        foreach(Control c in new Control[]{attach,fastTransfer,recordVoice,stopRecording,send}){c.Anchor=AnchorStyles.Bottom;c.Margin=new Padding(S(2),0,S(2),S(11));}
        var voice=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};voice.Controls.Add(recordVoice);voice.Controls.Add(stopRecording);voice.Resize+=(_,_)=>recordVoice.Location=stopRecording.Location=new Point((voice.Width-recordVoice.Width)/2,voice.Height-recordVoice.Height-S(11));
        recordVoice.Anchor=stopRecording.Anchor=AnchorStyles.None;
        input.Controls.Add(attach,0,0);input.Controls.Add(fastTransfer,1,0);input.Controls.Add(new RoundField(composer){Margin=new Padding(S(6),S(10),S(4),S(10))},2,0);input.Controls.Add(voice,3,0);input.Controls.Add(send,4,0);
        chatPanel.Controls.Add(input,0,6);
        welcome=new(){Dock=DockStyle.Fill,BackColor=Theme.ChatBg};
        split.Panel2.Controls.Add(chatPanel);split.Panel2.Controls.Add(welcome);Controls.Add(split);
    }
    void BuildChatRows()
    {
        RowStyle Row(int height){var row=height<0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,S(height));chatPanel.RowStyles.Add(row);return row;}
        Row(66);groupNoticeRow=Row(0);searchRow=Row(0);Row(-1);replyRow=Row(0);pendingAttachmentRow=Row(0);inputRow=Row(62);
        searchBar.Dock=DockStyle.Fill;chatPanel.Controls.Add(groupNotice,0,1);chatPanel.Controls.Add(searchBar,0,2);chatPanel.Controls.Add(feedHost,0,3);chatPanel.Controls.Add(replyBar,0,4);chatPanel.Controls.Add(attachmentDraft,0,5);
    }
    // The composer starts at one line and grows with the text, up to six lines.
    void FitComposer()
    {
        if(inputRow==null||!composer.IsHandleCreated)return;
        int lines=Math.Clamp(composer.GetLineFromCharIndex(composer.TextLength)+1,1,6);
        int height=S(62)+(lines-1)*composer.Font.Height;if((int)inputRow.Height==height)return;
        inputRow.Height=height;
    }
    void OpenConversation(string? next)
    {
        if(selected!=null)drafts[selected]=composer.Text;
        if(pendingAttachmentTarget!=null&&pendingAttachmentTarget!=next)ClearPendingAttachment();
        if(recordingConversation!=null&&recordingConversation!=next)StopVoiceRecording();
        if(next!=selected){StopActivePlayer();CancelReply();if(searchBar.Visible)CloseSearch();}
        selected=next;composer.Text=selected!=null&&drafts.TryGetValue(selected,out var draft)?draft:"";composer.SelectionStart=composer.TextLength;lastFeed="";Render();
    }
    internal void ShowFromOutside(){if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(new Action(()=>RestoreWindow()));}catch(InvalidOperationException){}}

    string connectionProblem="";
    // The one click handler for both the connection button and tray item. While offline, the click
    // just goes online (and, since nothing chose "Messages only" this session, clears any leftover
    // restriction so returning to Online is always fully available). While online, it offers a
    // choice instead of immediately disconnecting, since "stop receiving calls" and "stop receiving
    // everything" are now two different, equally reachable actions from the same button.
    void ConnectionButtonClicked()
    {
        if(!requestedOnline||!engine.Running)
        {
            if(callSettings!=null)callSettings.AllowIncomingCalls=true;
            SetConnection(true);
            return;
        }
        var messagesOnly=callSettings!=null&&!callSettings.AllowIncomingCalls;
        switch(ConnectionModePrompt.Show(this,messagesOnly))
        {
            case ConnectionModePrompt.Choice.Offline: SetConnection(false); break;
            case ConnectionModePrompt.Choice.MessagesOnly: if(callSettings!=null)callSettings.AllowIncomingCalls=false; Render(); break;
            case ConnectionModePrompt.Choice.FullOnline: if(callSettings!=null)callSettings.AllowIncomingCalls=true; Render(); break;
        }
    }
    void SetConnection(bool online,bool persist=true)
    {
        requestedOnline=online;
        if(persist)try{Directory.CreateDirectory(Path.GetDirectoryName(preferencePath)!);var temp=preferencePath+".tmp";File.WriteAllText(temp,online?"Online":"Offline");File.Move(temp,preferencePath,true);}catch(Exception e){MessageBox.Show(this,e.Message,"Could not save connection preference");}
        connectionProblem="";
        try{if(online)engine.Start();else engine.GoOffline();}
        catch(Exception e){connectionProblem=e.Message;}
        Render();
    }
    async Task Send()
    {
        if(selected==null||!send.Enabled||(pendingAttachmentPath==null&&string.IsNullOrWhiteSpace(composer.Text)))return;
        var target=selected;var path=pendingAttachmentPath;var name=pendingAttachmentName;var fast=pendingFast;var folderArchive=pendingFolderArchive;using var folderLease=folderArchive?.KeepAlive();
        var caption=string.IsNullOrWhiteSpace(composer.Text)?composer.Text:MessageText.Reply(replyQuote,composer.Text);sendBusy=true;
        bool typing=composer.Focused;send.Enabled=attach.Enabled=fastTransfer.Enabled=composer.Enabled=false;
        try{
            if(path!=null){
                status.Text="Preparing file…";
                await Task.Run(async()=>{if(fast){if(folderArchive!=null)await engine.QueueFastFolderArchiveAsync(target,caption,path,name);else await engine.QueueFastFileAsync(target,caption,path,name);}else await engine.QueueFileFromPathAsync(target,caption,path,null,name);});
            }else engine.Queue(target,caption);
            if(selected==target&&pendingAttachmentPath==path){composer.Clear();drafts.Remove(target);CancelReply();ClearPendingAttachment();}
            else drafts.Remove(target);
        }
        catch(Exception e){MessageBox.Show(this,e.Message,"Message not saved");}
        finally{sendBusy=false;if(!IsDisposed){Render();if(typing&&composer.CanFocus)composer.Focus();if(selected==target&&feedConversation==target)ScrollToEnd();}}
    }
}
